using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BlobStoreHolderExplorer
{
    /// <summary>Читает поддерживаемые записи MS-NRBF без загрузки типов и создания сериализованных объектов.</summary>
    internal sealed class Nrbf
    {
        /// <summary>Максимальный размер двоичного значения в байтах.</summary>
        internal const int Limit = 4 * 1024 * 1024;
        /// <summary>Коды поддерживаемых записей классов, строк, массивов, ссылок и пустых значений.</summary>
        internal const byte ClassRef = 1, Class = 5, String = 6, Array = 7, Reference = 9, Null = 10;
        /// <summary>Ограничивает число разобранных узлов, в том числе развёрнутых пустых элементов массива.</summary>
        private const int MaxNodes = 250000;

        /// <summary>Хранит описание класса, общее для записей, которые ссылаются на одну схему.</summary>
        internal sealed class Schema
        {
            /// <summary>Полное имя класса из потока.</summary>
            internal string TypeName;
            /// <summary>Имена полей в порядке записи без служебного обрамления имён автосвойств.</summary>
            internal string[] Names;
            /// <summary>Коды примитивных типов полей. Ноль указывает на отдельную запись в потоке.</summary>
            internal int[] Primitives;
            /// <summary>Идентификатор записи, в которой объявлена схема класса.</summary>
            internal int Id;
        }

        /// <summary>Хранит разобранное значение и его положение в исходном двоичном потоке.</summary>
        internal sealed class Node
        {
            /// <summary>Диапазон записи в байтах — <c>[Start, End)</c>.
            /// <c>Id</c> определяет объект или цель ссылки. <c>BodyStart</c> указывает на данные,
            /// а <c>LengthOffset</c> — на поле длины массива.</summary>
            internal int Start, End, Id, BodyStart, LengthOffset;
            /// <summary>Код записи MS-NRBF.</summary>
            internal byte Tag;
            /// <summary>Прочитанное значение строки или примитива.</summary>
            internal object Value;
            /// <summary>Схема класса для записи объекта.</summary>
            internal Schema Type;
            /// <summary>Поля объекта, индексированные по именам.</summary>
            internal Dictionary<string, Node> Fields;
            /// <summary>Поля объекта или элементы массива в порядке записи.</summary>
            internal List<Node> Members;
            /// <summary>Цель ссылки после разрешения идентификатора.</summary>
            internal Node Link;
            /// <summary>Возвращает цель разрешённой ссылки или текущий узел.</summary>
            internal Node Target => Link ?? this;
            /// <summary>Возвращает имя класса значения с учётом ссылки.</summary>
            internal string ClassName => Target.Type?.TypeName;

            /// <summary>Возвращает записанное поле объекта по имени. Сообщает об ошибке, если поля нет.</summary>
            internal Node Field(string name)
            {
                Node item;
                if (Target.Fields == null || !Target.Fields.TryGetValue(name, out item))
                    throw new InvalidDataException("В GridState отсутствует поле " + name + ".");
                return item;
            }

            /// <summary>Читает поле заданного типа, разрешая ссылку и допуская пустое строковое значение.</summary>
            internal T Read<T>(string name)
            {
                Node field = Field(name).Target;
                if (field.Tag == Null && typeof(T) == typeof(string)) return default(T);
                if (field.Value is T value) return value;
                throw new InvalidDataException("Неожиданный тип поля " + name + ".");
            }
        }

        /// <summary>Читает значения и отслеживает смещения в потоке.</summary>
        private readonly BinaryReader input;
        /// <summary>Хранит определения объектов по идентификаторам для разрешения ссылок и поиска схем.</summary>
        private readonly Dictionary<int, Node> objects = new Dictionary<int, Node>();
        /// <summary>Собирает ссылки для разрешения после чтения всех определений.</summary>
        private readonly List<Node> links = new List<Node>();
        /// <summary>Декодирует строки UTF-8 и отклоняет недопустимые последовательности байтов.</summary>
        private readonly UTF8Encoding utf8 = new UTF8Encoding(false, true);
        /// <summary>Число уже разобранных узлов.</summary>
        private int nodes;
        /// <summary>Текущее байтовое смещение в потоке.</summary>
        private int Position => (int)input.BaseStream.Position;
        /// <summary>Создаёт разборщик для переданного потока.</summary>
        private Nrbf(BinaryReader reader) { input = reader; }

        /// <summary>Проверяет размер входных данных и возвращает корневой узел полного потока MS-NRBF.</summary>
        internal static Node Parse(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > Limit)
                throw new InvalidDataException("Ожидается непустая настройка размером до 4 МБ.");
            using (var stream = new MemoryStream(bytes, false))
            using (var reader = new BinaryReader(stream))
            {
                try { return new Nrbf(reader).ReadStream(); }
                catch (EndOfStreamException ex)
                { throw new InvalidDataException("Данные обрываются. Выгрузите Base64 целиком, без ограничения длины ячейки.", ex); }
            }
        }

        /// <summary>Читает заголовок и все записи, проверяет конец потока и разрешает ссылки перед возвратом корня.</summary>
        private Node ReadStream()
        {
            Require(input.ReadByte() == 0);
            int root = input.ReadInt32();
            input.ReadInt32(); // Идентификатор заголовка не используется.
            Require(input.ReadInt32() == 1 && input.ReadInt32() == 0);
            for (;;)
            {
                byte tag = input.ReadByte();
                if (tag == 11) break; // Конец потока
                if (tag == 12) { input.ReadInt32(); Text(); } // Описание библиотеки пропускается.
                else ReadNode(tag, 0);
            }
            Require(Position == input.BaseStream.Length);
            foreach (Node link in links)
            {
                Node value;
                if (!objects.TryGetValue(link.Id, out value)) throw Invalid();
                link.Link = value;
            }
            Node result;
            if (!objects.TryGetValue(root, out result)) throw Invalid();
            return result;
        }

        /// <summary>Создаёт ошибку для неподдерживаемой или некорректной структуры потока.</summary>
        private static InvalidDataException Invalid() =>
            new InvalidDataException("Неизвестный или неполный объект .NET. Проверьте выгрузку или выберите режим Base64.");

        /// <summary>Прерывает разбор, если нарушено условие формата.</summary>
        private static void Require(bool ok) { if (!ok) throw Invalid(); }

        /// <summary>Читает заданное число байтов и сообщает, если данных в потоке не хватает.</summary>
        private byte[] Bytes(int count)
        {
            if (count < 0 || count > input.BaseStream.Length - Position) throw new EndOfStreamException();
            return input.ReadBytes(count);
        }

        /// <summary>Читает строку UTF-8 с длиной, закодированной группами по семь бит.</summary>
        private string Text()
        {
            int length = 0;
            for (int shift = 0; shift <= 21; shift += 7)
            {
                byte part = input.ReadByte();
                length |= (part & 127) << shift;
                if (part < 128) return utf8.GetString(Bytes(length));
            }
            throw Invalid();
        }

        /// <summary>Читает и регистрирует уникальный ненулевой идентификатор объекта.</summary>
        private void Register(Node item)
        {
            item.Id = input.ReadInt32();
            Require(item.Id != 0 && !objects.ContainsKey(item.Id));
            objects.Add(item.Id, item);
        }

        /// <summary>Возвращает код примитивного типа или ноль, если у поля своя запись.</summary>
        private int ReadType(byte kind)
        {
            switch (kind)
            {
                case 0: return input.ReadByte(); // Код примитивного типа
                case 1: case 2: case 5: case 6: break;
                case 3: Text(); break; // Имя системного класса
                case 4: Text(); input.ReadInt32(); break;
                case 7: input.ReadByte(); break;
                default: throw Invalid();
            }
            return 0;
        }

        /// <summary>Читает схему класса и заменяет служебные имена полей автосвойств именами свойств.</summary>
        private Schema ReadSchema(Node item)
        {
            string type = Text();
            int count = input.ReadInt32();
            Require(count >= 0 && count <= 256);
            var fields = new string[count];
            for (int i = 0; i < count; ++i)
            {
                string name = Text();
                int stop = name.IndexOf(">k__BackingField", StringComparison.Ordinal);
                fields[i] = name.StartsWith("<", StringComparison.Ordinal) && stop > 1
                    ? name.Substring(1, stop - 1) : name;
            }
            byte[] kinds = Bytes(count);
            var primitives = new int[count];
            for (int i = 0; i < count; ++i) primitives[i] = ReadType(kinds[i]);
            if (item.Tag == Class) input.ReadInt32();
            return new Schema { Names = fields, TypeName = type, Id = item.Id, Primitives = primitives };
        }

        /// <summary>Читает данные поддерживаемого примитива и сохраняет границы его записи.</summary>
        private Node Primitive(int kind)
        {
            Require(++nodes <= MaxNodes);
            var item = new Node { Start = Position };
            switch (kind)
            {
                case 1:
                    byte flag = input.ReadByte();
                    Require(flag <= 1);
                    item.Value = flag == 1;
                    break;
                case 2: case 10: item.Value = input.ReadByte(); break;
                case 7: case 14: item.Value = input.ReadInt16(); break;
                case 8: item.Value = input.ReadInt32(); break;
                case 11: case 15: input.ReadInt32(); break;
                case 6: case 9: case 12: case 13: case 16: input.ReadInt64(); break;
                case 5: case 18: item.Value = Text(); break;
                default: throw Invalid();
            }
            item.End = Position;
            return item;
        }

        /// <summary>Читает запись указанного типа, рекурсивно разбирает вложенные значения и сохраняет их смещения.</summary>
        private Node ReadNode(byte tag, int depth)
        {
            Require(depth < 48 && ++nodes <= MaxNodes);
            var item = new Node { Start = Position - 1, Tag = tag };
            switch (tag)
            {
                case ClassRef: case 4: case Class:
                    Register(item);
                    if (tag == ClassRef)
                    {
                        Node definition;
                        if (!objects.TryGetValue(input.ReadInt32(), out definition) ||
                            definition.Type == null || definition.Type.Id != definition.Id) throw Invalid();
                        item.Type = definition.Type;
                    }
                    else item.Type = ReadSchema(item);
                    item.BodyStart = Position;
                    item.Fields = new Dictionary<string, Node>(StringComparer.Ordinal);
                    item.Members = new List<Node>();
                    for (int i = 0; i < item.Type.Names.Length; ++i)
                    {
                        int kind = item.Type.Primitives[i];
                        Node value = kind == 0 ? ReadNode(input.ReadByte(), depth + 1) : Primitive(kind);
                        string name = item.Type.Names[i];
                        Require(!item.Fields.ContainsKey(name));
                        item.Fields.Add(name, value);
                        item.Members.Add(value);
                    }
                    break;
                case String:
                    Register(item);
                    item.BodyStart = Position;
                    item.Value = Text();
                    break;
                case Reference:
                    item.Id = input.ReadInt32();
                    links.Add(item);
                    break;
                case Array: case 15: case 16: case 17:
                    Register(item);
                    if (tag == Array) Require(input.ReadByte() == 0 && input.ReadInt32() == 1);
                    item.LengthOffset = Position;
                    int count = input.ReadInt32();
                    Require(count >= 0 && count <= 50000);
                    int primitive = tag == Array ? ReadType(input.ReadByte()) : tag == 15 ? input.ReadByte() : 0;
                    item.BodyStart = Position;
                    item.Members = new List<Node>();
                    while (item.Members.Count < count)
                    {
                        if (primitive != 0) { item.Members.Add(Primitive(primitive)); continue; }
                        byte code = input.ReadByte();
                        if (code != 13 && code != 14) { item.Members.Add(ReadNode(code, depth + 1)); continue; }
                        int run = code == 13 ? input.ReadByte() : input.ReadInt32();
                        Require(run > 0 && run <= count - item.Members.Count && (nodes += run) <= MaxNodes);
                        for (int i = 0; i < run; i++) item.Members.Add(new Node { Tag = Null });
                    }
                    break;
                case 8: item.Value = Primitive(input.ReadByte()).Value; break;
                case Null: break;
                default: throw Invalid();
            }
            item.End = Position;
            return item;
        }
    }
}
