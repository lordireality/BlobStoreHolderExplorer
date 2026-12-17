using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Node = BlobStoreHolderExplorer.Nrbf.Node;

namespace BlobStoreHolderExplorer
{
    /// <summary>Хранит исходные настройки колонки ELMA и правки пользователя.</summary>
    internal sealed class GridColumn
    {
        /// <summary>Исходная запись ColumnState в двоичном потоке.</summary>
        internal readonly Node Record;
        /// <summary>Положение и исходное значение флага <c>Hidden</c> в потоке.</summary>
        internal readonly Node Hidden;
        /// <summary>Сохранённые признаки обязательности, принудительного скрытия и включения в представление.</summary>
        internal readonly bool Required, ForceHidden, OnView;
        /// <summary>Имя поля в сохранённых настройках.</summary>
        public string Name { get; }
        /// <summary>Заголовок колонки с подстановкой имени поля, если заголовок отсутствует.</summary>
        public string DisplayName { get; }
        /// <summary>Название объекта, которому принадлежит поле.</summary>
        public string Container { get; }
        /// <summary>Уникальное имя колонки в пределах набора.</summary>
        public string UniqueName { get; }
        /// <summary>Сохранённая позиция колонки в порядке отображения.</summary>
        public int Order { get; }
        /// <summary>Показывает, разрешено ли редактировать колонку.</summary>
        public bool Editable => !Required && !ForceHidden;
        /// <summary>Показывает, можно ли изменить видимость с учётом пометки на удаление.</summary>
        public bool CanToggle => Editable && !Deleted;
        /// <summary>Определяет исходную видимость по сохранённым признакам скрытия.</summary>
        public bool WasVisible => !(bool)Hidden.Value && !ForceHidden;
        /// <summary>Показывает, изменилась ли видимость колонки или отмечена ли она на удаление.</summary>
        public bool Changed => Deleted || Visible != WasVisible;
        /// <summary>Возвращает подпись текущего состояния колонки для интерфейса.</summary>
        public string State => Deleted ? "Удалить" : Required ? "Обязательная" : ForceHidden ? "Запрещена" :
                               Visible ? "Видна" : "Скрыта";
        /// <summary>Хранит выбранную видимость и отметку на удаление.</summary>
        private bool visible, deleted;

        /// <summary>Проверяет идентификатор колонки и убеждается, что флаг <c>Hidden</c> занимает один байт.</summary>
        internal GridColumn(Node node)
        {
            Record = node;
            Name = node.Read<string>("Name");
            DisplayName = node.Read<string>("DisplayName") ?? Name;
            Container = node.Read<string>("ContainerName") ?? "";
            UniqueName = node.Read<string>("UniqueName");
            Order = node.Read<int>("Order");
            Hidden = node.Field("Hidden");
            if (!(Hidden.Value is bool) || Hidden.End - Hidden.Start != 1 || string.IsNullOrEmpty(UniqueName))
                throw new InvalidDataException("Не удалось прочитать параметры колонки.");
            Required = node.Read<bool>("required");
            ForceHidden = node.Read<bool>("ForceHidden");
            OnView = node.Read<bool>("IsOnView");
            visible = WasVisible;
        }

        /// <summary>Определяет видимость колонки. Колонки, отмеченные на удаление, считаются скрытыми.</summary>
        public bool Visible
        {
            get => !deleted && visible;
            set { if (CanToggle) visible = value; }
        }

        /// <summary>Возвращает или меняет отметку на удаление редактируемой колонки.</summary>
        public bool Deleted
        {
            get => deleted;
            set { if (Editable) deleted = value; }
        }

        /// <summary>Сбрасывает правки колонки до исходного состояния.</summary>
        internal void Reset() { deleted = false; visible = WasVisible; }
    }

    /// <summary>Читает настройки таблицы ELMA из двоичного потока NRBF и собирает их изменённую копию.</summary>
    internal sealed class GridDocument
    {
        /// <summary>Префикс имён типов ELMA, ожидаемых в потоке.</summary>
        private const string Namespace = "EleWise.ELMA.Web.Mvc.Models.Grids.";
        /// <summary>Название общего объекта документооборота для поиска базовых колонок.</summary>
        private const string BaseType = "Объект документооборота";
        /// <summary>Имена трёх колонок, которые остаются видимыми при выборе базового набора.</summary>
        private static readonly string[] BaseNames = { "Название", "Автор", "Дата создания" };
        /// <summary>Узлы состояния таблицы, набора колонок и его массива элементов.</summary>
        private readonly Node root, set, array;
        /// <summary>Исходные байты, от которых строится каждая новая редакция настроек.</summary>
        internal readonly byte[] Original;
        /// <summary>Колонки в порядке записей исходного потока.</summary>
        internal readonly GridColumn[] Columns;
        /// <summary>Число видимых колонок до редактирования.</summary>
        internal readonly int VisibleBefore;

        /// <summary>Идентификатор таблицы внутри записи GridState.</summary>
        internal readonly string GridId;
        /// <summary>Флаг использования настроек для всех пользователей из записи GridState.</summary>
        internal readonly bool UseForAllUsers;
        /// <summary>Проверяет, что каждая базовая колонка присутствует ровно один раз и допускается к отображению.</summary>
        internal bool CanKeepBasic => BaseNames.All(name =>
            Columns.Count(c => c.Container == BaseType && c.Name == name && !c.ForceHidden) == 1);

        /// <summary>Читает GridState из Base64 и уточняет ошибку для обрезанной выгрузки.</summary>
        internal static GridDocument FromText(string text)
        {
            byte[] data = BlobValue.FromText(text);
            try { return new GridDocument(data); }
            catch (InvalidDataException ex) when (ex.InnerException is EndOfStreamException)
            { throw BlobValue.Truncated((data.Length + 2) / 3 * 4); }
        }

        /// <summary>Читает GridState и проверяет структуру набора и уникальность идентификаторов колонок.</summary>
        internal GridDocument(byte[] bytes)
        {
            Original = bytes;
            root = Nrbf.Parse(bytes);
            if (root.ClassName != Namespace + "GridState")
                throw new InvalidDataException("В этой записи нет GridState. Выберите режим Base64 или текст UTF-8.");
            GridId = root.Read<string>("GridId") ?? "";
            UseForAllUsers = root.Read<bool>("UseForAllUsers");
            set = root.Field("columnStates").Target;
            if (set.ClassName != Namespace + "GridStateSet")
                throw new InvalidDataException("В записи нет набора GridStateSet.");
            array = set.Field("Items").Target;
            if (array.Tag != Nrbf.Array || array.Members.Count != set.Read<int>("Count") ||
                array.Members.Count == 0 || array.Members.Any(n => n.ClassName != Namespace + "ColumnState"))
                throw new InvalidDataException("Не удалось проверить состав колонок.");
            Columns = array.Members.Select(n => new GridColumn(n.Target)).ToArray();
            if (Columns.Select(c => c.Record.Id).Distinct().Count() != Columns.Length ||
                Columns.Select(c => c.UniqueName).Distinct(StringComparer.Ordinal).Count() != Columns.Length)
                throw new InvalidDataException("В наборе повторяется идентификатор колонки.");
            VisibleBefore = Columns.Count(c => c.Visible);
        }

        /// <summary>Показывает базовые колонки, скрывает остальные редактируемые и сбрасывает отметки на удаление.</summary>
        internal void KeepBasic()
        {
            var keep = new HashSet<GridColumn>();
            foreach (string name in BaseNames)
            {
                var match = Columns.Where(c => c.Container == BaseType && c.Name == name && !c.ForceHidden).ToList();
                if (match.Count != 1)
                    throw new InvalidDataException("Нужна одна доступная колонка «" + BaseType + " / " + name + "».");
                keep.Add(match[0]);
            }
            if (Columns.Any(c => c.Required && c.Visible && !keep.Contains(c)))
                throw new InvalidDataException("В этой настройке есть другие обязательные колонки.");
            foreach (GridColumn c in Columns)
            {
                c.Deleted = false;
                c.Visible = keep.Contains(c);
            }
        }

        /// <summary>Собирает двоичную копию настроек с выбранной видимостью и удалением колонок.</summary>
        internal byte[] Build()
        {
            var kept = Columns.Where(c => !c.Deleted).ToArray();
            if (!kept.Any(c => c.Visible))
                throw new InvalidDataException("Оставьте хотя бы одну видимую колонку.");
            var bytes = (byte[])Original.Clone();
            foreach (var column in kept.Where(c => c.Editable))
                bytes[column.Hidden.Start] = column.Visible ? (byte)0 : (byte)1;
            if (kept.Length < Columns.Length) bytes = RemoveRecords(bytes, kept);

            // Повторный разбор проверяет целостность потока и параметры оставшихся колонок.
            var result = new GridDocument(bytes);
            if (result.GridId != GridId || result.UseForAllUsers != UseForAllUsers ||
                result.Columns.Length != kept.Length || !kept.Zip(result.Columns, Same).All(ok => ok))
                throw new InvalidDataException("Результат не прошёл проверку. Верните удалённые колонки и скройте их.");
            return bytes;
        }

        /// <summary>Сравнивает имя, видимость и остальные сохранённые параметры колонки после сборки.</summary>
        private static bool Same(GridColumn a, GridColumn b) =>
            a.UniqueName == b.UniqueName && a.Visible == b.Visible && a.Name == b.Name &&
            a.DisplayName == b.DisplayName && a.Container == b.Container && a.Order == b.Order &&
            a.Required == b.Required && a.ForceHidden == b.ForceHidden && a.OnView == b.OnView;

        /// <summary>Пересобирает массив ссылок и записи колонок, сохраняя идентификаторы оставшихся объектов.</summary>
        private byte[] RemoveRecords(byte[] source, GridColumn[] kept)
        {
            if (root.Field("GroupDescriptors").Target.Tag != Nrbf.Null ||
                root.Field("ColumnUids").Target.Tag != Nrbf.Null ||
                !string.IsNullOrEmpty(root.Read<string>("sortExpression")) ||
                root.Field("customColumns").Target.Tag != Nrbf.Null && root.Field("customColumns").Read<int>("_size") != 0 ||
                Columns.Any(c => c.Deleted && c.UniqueName == root.Read<string>("SortColumnUniqueName")))
                throw new InvalidDataException("Есть связанные настройки сортировки, группировки или свои поля. Используйте скрытие.");

            // В поддерживаемом формате после массива идут записи ColumnState и маркер конца потока.
            Node first = Columns[0].Record;
            int next = array.End;
            foreach (var c in Columns)
            {
                if (c.Record.Start != next || c.Record.Type != first.Type) throw CannotRemove();
                next = c.Record.End;
            }
            if (first.Tag != Nrbf.Class || next != source.Length - 1 ||
                array.Members.Any(m => m.Tag != Nrbf.Reference)) throw CannotRemove();

            var defined = new HashSet<int>();
            using (var buffer = new MemoryStream(source.Length))
            using (var writer = new BinaryWriter(buffer, Encoding.UTF8, true))
            {
                writer.Write(source, 0, array.BodyStart);
                PatchInt(writer, set.Field("Count"), kept.Length);
                PatchInt(writer, set.Field("Version"), unchecked(set.Read<int>("Version") + Columns.Length - kept.Length));
                buffer.Position = array.LengthOffset;
                writer.Write(kept.Length);
                buffer.Position = array.BodyStart;
                foreach (var c in kept) { writer.Write(Nrbf.Reference); writer.Write(c.Record.Id); }

                foreach (var c in kept)
                {
                    Node record = c.Record;
                    // Первая оставшаяся колонка несёт определение типа для остальных записей.
                    if (c == kept[0])
                    {
                        writer.Write(Nrbf.Class);
                        writer.Write(record.Id);
                        int definition = first.Start + 1 + sizeof(int);
                        writer.Write(source, definition, first.BodyStart - definition);
                    }
                    else
                    {
                        writer.Write(Nrbf.ClassRef);
                        writer.Write(record.Id);
                        writer.Write(kept[0].Record.Id);
                    }
                    foreach (var member in record.Members)
                    {
                        Node part = member;
                        if (part.Tag == Nrbf.String) defined.Add(part.Id);
                        if (part.Tag == Nrbf.Reference && part.Target.Start >= first.Start)
                        {
                            if (part.Target.Tag != Nrbf.String) throw CannotRemove();
                            // Переносим строку ContainerName к первой сохранившейся ссылке на неё.
                            if (defined.Add(part.Id)) part = part.Target;
                        }
                        writer.Write(source, part.Start, part.End - part.Start);
                    }
                }
                writer.Write(source[source.Length - 1]);
                return buffer.ToArray();
            }
        }

        /// <summary>Проверяет границы целочисленного поля и записывает новое значение по его смещению.</summary>
        private static void PatchInt(BinaryWriter writer, Node member, int value)
        {
            if (!(member.Value is int) || member.End - member.Start != sizeof(int) ||
                member.End > writer.BaseStream.Length) throw CannotRemove();
            writer.BaseStream.Position = member.Start;
            writer.Write(value);
        }

        /// <summary>Создаёт сообщение о формате, допускающем только скрытие колонок.</summary>
        private static InvalidDataException CannotRemove() =>
            new InvalidDataException("Для этого формата доступно только скрытие. Верните помеченные строки и снимите галочки.");
    }
}
