using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Node = BlobStoreHolderExplorer.Nrbf.Node;

namespace BlobStoreHolderExplorer
{
    /// <summary>Предоставляет редактируемые строки и GUID из двоичного потока MS-NRBF без создания сериализованных объектов.</summary>
    internal sealed class BlobFields
    {
        /// <summary>Связывает редактируемое значение с его записью в исходном потоке.</summary>
        internal sealed class Field
        {
            /// <summary>Узел исходной записи с границами данных для замены.</summary>
            internal Node Record;
            /// <summary>Подпись поля или индекс элемента массива для отображения в редакторе.</summary>
            public string Name { get; set; }
            /// <summary>Исходное значение поля в текстовом виде.</summary>
            public string Original { get; set; }
            /// <summary>Текущее значение поля в редакторе.</summary>
            public string Value { get; set; }
            /// <summary>Показывает, отличается ли новое значение от исходного.</summary>
            internal bool Changed => Original != Value;
        }

        /// <summary>Исходные байты, из которых копируются участки без правок.</summary>
        private readonly byte[] original;
        /// <summary>Признак GridState, для которого после замены дополнительно проверяется структура грида.</summary>
        private readonly bool grid;
        /// <summary>Исходный идентификатор грида для GridState.</summary>
        internal readonly string GridId;
        /// <summary>Доступные поля, упорядоченные по смещению в исходном потоке.</summary>
        internal readonly Field[] Fields;

        /// <summary>Обходит граф записей и собирает строки и GUID, доступные для правки.</summary>
        internal BlobFields(byte[] data)
        {
            original = data;
            Node root = Nrbf.Parse(data);
            grid = root.ClassName == "EleWise.ELMA.Web.Mvc.Models.Grids.GridState";
            if (grid) GridId = root.Read<string>("GridId");
            var fields = new List<Field>();
            var seen = new HashSet<Node>();
            var queue = new Queue<KeyValuePair<string, Node>>();
            queue.Enqueue(new KeyValuePair<string, Node>("Значение", root));
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                Node node = current.Value.Target;
                if (!seen.Add(node)) continue; // Общее значение редактируется один раз.
                string value;
                if (node.Tag == Nrbf.String)
                    value = (string)node.Value;
                else if (node.ClassName == "System.Guid")
                {
                    if (node.End - node.BodyStart != 16 ||
                        !node.Type.Primitives.SequenceEqual(new[] { 8, 7, 7, 2, 2, 2, 2, 2, 2, 2, 2 }))
                        throw new InvalidDataException("Неизвестный формат System.Guid.");
                    var bytes = new byte[16];
                    Buffer.BlockCopy(data, node.BodyStart, bytes, 0, bytes.Length);
                    value = new Guid(bytes).ToString();
                }
                else
                {
                    if (node.Members == null) continue;
                    for (int i = 0; i < node.Members.Count; i++)
                    {
                        Node child = node.Members[i].Target;
                        if (child.Tag != Nrbf.String && child.Members == null) continue;
                        string name = node.Type == null ? "[" + i + "]" :
                            node.Type.TypeName.Substring(node.Type.TypeName.LastIndexOf('.') + 1) + "." + node.Type.Names[i];
                        queue.Enqueue(new KeyValuePair<string, Node>(name, child));
                    }
                    continue;
                }
                fields.Add(new Field { Record = node, Name = current.Key, Original = value, Value = value });
            }
            Fields = fields.OrderBy(f => f.Record.Start).ToArray();
            if (Fields.Length == 0) throw new InvalidDataException("В объекте нет доступных строк и GUID.");
        }

        /// <summary>Заменяет изменённые поля и повторно разбирает результат. Для грида также проверяет структуру GridState.</summary>
        internal byte[] Build()
        {
            byte[] result;
            using (var buffer = new MemoryStream(original.Length))
            using (var writer = new BinaryWriter(buffer, new UTF8Encoding(false, true)))
            {
                int position = 0;
                foreach (var field in Fields.Where(f => f.Changed))
                {
                    Node node = field.Record;
                    writer.Write(original, position, node.BodyStart - position);
                    if (node.Tag == Nrbf.String) writer.Write(field.Value ?? "");
                    else
                    {
                        if (!Guid.TryParse(field.Value, out Guid guid))
                            throw new InvalidDataException("Введите корректный GUID в поле " + field.Name + ".");
                        writer.Write(guid.ToByteArray());
                    }
                    if (buffer.Length > Nrbf.Limit) throw new InvalidDataException("Допустимый размер bigdata до 4 МБ.");
                    position = node.End;
                }
                writer.Write(original, position, original.Length - position);
                result = buffer.ToArray();
            }
            Nrbf.Parse(result);
            if (grid) new GridDocument(result);
            return result;
        }
    }
}
