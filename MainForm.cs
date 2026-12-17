using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace BlobStoreHolderExplorer
{
    /// <summary>Управляет загрузкой настройки ELMA, редактированием и выгрузкой результата.</summary>
    public partial class MainForm : Form
    {
        /// <summary>Настройки грида, загруженные в режиме редактирования колонок.</summary>
        private GridDocument document;
        /// <summary>Строки и GUID, доступные для правки внутри объекта .NET.</summary>
        private BlobFields fields;
        /// <summary>Все колонки в порядке показа до применения фильтров.</summary>
        private GridColumn[] columns;
        /// <summary>Исходные байты для отката и последняя собранная версия для обновления.</summary>
        private byte[] original, result;
        /// <summary>Текст или Base64, к которому возвращает кнопка «Сбросить».</summary>
        private string editorOriginal;
        /// <summary>Во время заполнения таблицы обработчики пропускают программные изменения.</summary>
        private bool updating;
        /// <summary>Пользователь выбрал шаблон, в который можно вставить один GUID без префикса.</summary>
        private bool enteringPortletId;

        /// <summary>Настраивает обе таблицы, подключает обработчики событий и открывает редактор колонок.</summary>
        public MainForm()
        {
            InitializeComponent();
            targetMode.SelectedIndex = format.SelectedIndex = filter.SelectedIndex = outputType.SelectedIndex = 0;
            table.Columns.Add(new DataGridViewCheckBoxColumn {
                HeaderText = "Видно", Name = "Visible", Width = 55,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
            AddColumn("Field", "Поле", 125);
            AddColumn("Container", "Тип объекта", 100);
            AddColumn("Order", "Порядок", 73, false);
            AddColumn("State", "Состояние", 98, false);
            AddColumn("Guid", "UniqueName / GUID", 222, false);

            AddFieldColumn("Name", "Поле .NET", 65);
            AddFieldColumn("Original", "Исходное значение", 100);
            AddFieldColumn("Value", "Новое значение", 120, true);
            fieldTable.CellBeginEdit += (s, e) => { InvalidateOutput(); generateButton.Enabled = true; };
            fieldTable.CellEndEdit += (s, e) => UpdateFields();
            input.TextChanged += (s, e) => ClearDocument();
            targetMode.SelectedIndexChanged += (s, e) => ChangeTarget();
            login.TextChanged += (s, e) => InvalidateOutput();
            gridId.TextChanged += (s, e) => GridIdChanged();
            gridId.DropDownClosed += (s, e) => SelectPortletGuid();
            directTarget.TextChanged += (s, e) => InvalidateOutput();
            format.SelectedIndexChanged += (s, e) => ChangeFormat();
            editor.TextChanged += (s, e) => {
                if (updating || GridMode) return;
                InvalidateOutput();
                generateButton.Enabled = original != null && editor.Text != editorOriginal;
            };
            listButton.Click += (s, e) => Run(() => {
                Copy(GridSql.ListKeys(Mode, login.Text, gridId.Text));
                status.Text = "Запрос скопирован. Выполните его и выберите нужную запись по ID или полному Key.";
            });
            selectButton.Click += (s, e) => Run(() => {
                var target = Target();
                Copy(target.Select());
                status.Text = target.IsMask
                    ? "SELECT скопирован. Выберите «ID записи», укажите один id и вставьте его строки base64 по порядку pos."
                    : "SELECT скопирован. Выполните его и вставьте все строки столбца base64 в исходном порядке.";
            });
            openButton.Click += (s, e) => Run(OpenInput);
            clearButton.Click += (s, e) => { input.Clear(); input.Focus(); };
            parseButton.Click += (s, e) => Run(Parse);
            search.TextChanged += (s, e) => { if (FieldsMode) ListFields(); else ListColumns(); };
            filter.SelectedIndexChanged += (s, e) => ListColumns();
            table.CurrentCellDirtyStateChanged += (s, e) => {
                if (!updating && table.IsCurrentCellDirty) table.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            table.CellValueChanged += CheckChanged;
            table.SelectionChanged += (s, e) => { if (!updating) UpdateButtons(); };
            table.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Delete && removeButton.Enabled)
                {
                    e.SuppressKeyPress = true;
                    ChangeSelection(null);
                }
            };
            showButton.Click += (s, e) => ChangeSelection(true);
            hideButton.Click += (s, e) => ChangeSelection(false);
            removeButton.Click += (s, e) => ChangeSelection(null);
            basicButton.Click += (s, e) => Run(() => { document.KeepBasic(); ResetView(); });
            resetButton.Click += (s, e) => {
                if (FieldsMode)
                {
                    foreach (var field in fields.Fields) field.Value = field.Original;
                    ListFields();
                    UpdateFields();
                    return;
                }
                if (!GridMode) { editor.Text = editorOriginal; return; }
                foreach (var column in columns) column.Reset();
                ResetView();
            };
            generateButton.Click += (s, e) => Run(Generate);
            outputType.SelectedIndexChanged += (s, e) => Run(ShowOutput);
            copyButton.Click += (s, e) => Run(() => Copy(output.Text));
            saveButton.Click += (s, e) => Run(SaveOutput);
            input.KeyDown += SelectAllText;
            editor.KeyDown += SelectAllText;
            output.KeyDown += SelectAllText;
            ChangeTarget();
            ChangeFormat();
            ActiveControl = input;
        }

        /// <summary>Способ выбора записи в blobstoreholder.</summary>
        private TargetMode Mode => (TargetMode)targetMode.SelectedIndex;
        /// <summary>Запись выбрана по полному ключу или ID.</summary>
        private bool Direct => Mode == TargetMode.Key || Mode == TargetMode.Id;
        /// <summary>Открыт редактор колонок GridState.</summary>
        private bool GridMode => format.SelectedIndex == 0;
        /// <summary>Содержимое bigdata редактируется как текст UTF-8.</summary>
        private bool TextMode => format.SelectedIndex == 1;
        /// <summary>Открыта таблица строк и GUID объекта .NET.</summary>
        private bool FieldsMode => format.SelectedIndex == 3;
        /// <summary>Готовит параметры SQL по текущему ключу, ID или паре GridId и владельца.</summary>
        private GridSql Target() => new GridSql(Mode, Direct ? directTarget.Text : gridId.Text, login.Text);

        /// <summary>При вставке GUID поверх всего шаблона восстанавливает префикс в поле GridId.</summary>
        private void GridIdChanged()
        {
            InvalidateOutput();
            if (enteringPortletId && Guid.TryParse(gridId.Text, out Guid instanceId))
            {
                gridId.Text = GridSql.PortletPrefix + instanceId;
                gridId.Select(gridId.Text.Length, 0);
                return;
            }
            enteringPortletId = gridId.Text == GridSql.PortletTemplate;
            if (enteringPortletId && !gridId.DroppedDown)
                SelectPortletGuid();
        }

        /// <summary>Выделяет GUID для замены после того, как WinForms завершит выбор пункта.</summary>
        private void SelectPortletGuid()
        {
            if (!gridId.IsHandleCreated || gridId.Text != GridSql.PortletTemplate) return;
            gridId.BeginInvoke(new Action(() => {
                if (gridId.Text != GridSql.PortletTemplate) return;
                gridId.Select(GridSql.PortletPrefix.Length, "GUID".Length);
                status.Text = "Вместо GUID вставьте instanceid портлета. В ELMA откройте F12 → Elements и найдите div с атрибутом instanceid.";
            }));
        }

        /// <summary>Показывает поля для выбранного способа поиска записи и сбрасывает предыдущий результат.</summary>
        private void ChangeTarget()
        {
            directTarget.Clear();
            directTarget.Visible = Direct;
            gridId.Visible = labelGrid.Visible = login.Visible = !Direct;
            login.Enabled = Mode == TargetMode.User;
            InvalidateOutput();
            if (Direct)
                status.Text = "Введите точный " + (Mode == TargetMode.Id ? "ID" : "Key") + " строки blobstoreholder.";
            else if (Mode != TargetMode.User)
                status.Text = "Выбрана общая настройка /" + targetMode.Text + ". Используйте выгрузку этой записи.";
        }

        /// <summary>Выбирает таблицу или текстовое поле и очищает правки предыдущего режима.</summary>
        private void ChangeFormat()
        {
            table.Visible = filter.Visible = showButton.Visible = hideButton.Visible =
                removeButton.Visible = basicButton.Visible = GridMode;
            fieldTable.Visible = FieldsMode;
            // До показа формы Visible у дочерних элементов возвращает false. Берём состояние из режима.
            bool showTable = GridMode || FieldsMode;
            search.Visible = showTable;
            editor.Visible = !showTable;
            labelFind.Text = showTable ? "Поиск" : TextMode ? "Новый текст UTF-8" : "Новый Base64";
            ClearDocument();
        }

        /// <summary>Связывает столбец таблицы полей .NET со свойством редактируемого значения.</summary>
        private void AddFieldColumn(string property, string title, int weight, bool editable = false)
        {
            fieldTable.Columns.Add(new DataGridViewTextBoxColumn {
                HeaderText = title, Name = property, DataPropertyName = property, ReadOnly = !editable,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, FillWeight = weight,
                MaxInputLength = editor.MaxLength, SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        /// <summary>Ищет поля .NET по имени, исходному и новому значениям.</summary>
        private void ListFields()
        {
            if (fields == null) return;
            string query = search.Text.Trim();
            fieldTable.DataSource = fields.Fields.Where(f => Contains(f.Name, query) ||
                Contains(f.Original, query) || Contains(f.Value, query)).ToArray();
        }

        /// <summary>Пересчитывает правки полей .NET и разрешает сборку, если значения изменились.</summary>
        private void UpdateFields()
        {
            if (fields == null) return;
            InvalidateOutput();
            int edited = fields.Fields.Count(f => f.Changed);
            generateButton.Enabled = edited > 0;
            counts.Text = $"Значений {fields.Fields.Length}     Изменено {edited}";
        }

        /// <summary>Добавляет столбец описания колонки грида с фиксированной или относительной шириной.</summary>
        private void AddColumn(string key, string title, int size, bool fill = true)
        {
            var col = new DataGridViewTextBoxColumn { Name = key, HeaderText = title, ReadOnly = true };
            if (fill)
            {
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                col.FillWeight = size;
            }
            else col.Width = size;
            table.Columns.Add(col);
        }

        /// <summary>Выделяет всё содержимое многострочного поля по Ctrl+A.</summary>
        private static void SelectAllText(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.A)
            {
                ((TextBox)sender).SelectAll();
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>Выполняет действие и выводит ошибки ввода, файлов и буфера обмена в строку состояния.</summary>
        private void Run(Action operation)
        {
            status.Text = "";
            try { operation(); }
            catch (ExternalException) { status.Text = "Буфер обмена занят. Повторите копирование или сохраните файл."; }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                                       ex is UnauthorizedAccessException || ex is ArgumentException)
            { status.Text = ex.Message; }
        }

        /// <summary>Копирует текст целиком и показывает число скопированных символов.</summary>
        private void Copy(string text)
        {
            Clipboard.SetText(text);
            status.Text = $"Скопировано в буфер обмена ({text.Length:N0} знаков).";
        }

        /// <summary>Читает Base64 из файла в верхнее поле формы.</summary>
        private void OpenInput()
        {
            using (var dialog = new OpenFileDialog { Filter = "Текст или CSV|*.txt;*.csv;*.b64|Все файлы|*.*" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (new FileInfo(dialog.FileName).Length > 2L * input.MaxLength)
                    throw new InvalidDataException("Файл слишком большой. Выберите выгрузку одной настройки.");
                input.Text = File.ReadAllText(dialog.FileName, new UTF8Encoding(false, true)).Trim();
            }
        }

        /// <summary>Убирает устаревший результат, чтобы его нельзя было скопировать или сохранить.</summary>
        private void InvalidateOutput()
        {
            result = null;
            output.Clear();
            outputInfo.Text = "";
            saveButton.Enabled = copyButton.Enabled = false;
            status.Text = "";
        }

        /// <summary>Очищает редакторы и результат, сохраняя исходный текст для повторного разбора.</summary>
        private void ClearDocument()
        {
            InvalidateOutput();
            document = null;
            fields = null;
            fieldTable.DataSource = null;
            original = null;
            editorOriginal = null;
            editor.Clear();
            editor.Enabled = false;
            loadedGrid.Text = "";
            columns = null;
            table.Rows.Clear();
            counts.Text = "";
            search.Enabled = filter.Enabled = basicButton.Enabled = resetButton.Enabled = generateButton.Enabled = false;
            UpdateButtons();
            parseButton.Enabled = input.TextLength > 0;
            status.Text = parseButton.Enabled ? $"Исходный текст ({input.TextLength:N0} знаков)." :
                "Вставьте все строки столбца base64 и нажмите «Разобрать».";
        }

        /// <summary>Подставляет точный GridId из записи и снимает прежний выбор маски в списке.</summary>
        private void SetLoadedGridId(string value)
        {
            enteringPortletId = false;
            gridId.SelectedIndex = -1;
            gridId.Text = value;
        }

        /// <summary>Декодирует Base64, заполняет выбранный редактор и запоминает исходные данные для отката.</summary>
        private void Parse()
        {
            if (FieldsMode)
            {
                var bytes = BlobValue.FromText(input.Text);
                fields = new BlobFields(bytes);
                original = bytes;
                if (fields.GridId != null)
                {
                    loadedGrid.Text = fields.GridId;
                    SetLoadedGridId(fields.GridId);
                }
                parseButton.Enabled = false;
                search.Enabled = resetButton.Enabled = true;
                search.Clear();
                ListFields();
                UpdateFields();
                status.Text = "Дважды щёлкните в «Новое значение». Общая строка изменится для всех ссылок внутри объекта. Key в БД сохранится.";
                return;
            }
            if (!GridMode)
            {
                byte[] bytes = BlobValue.FromText(input.Text);
                editorOriginal = TextMode ? BlobValue.ReadUtf8(bytes) : Convert.ToBase64String(bytes);
                editor.Text = editorOriginal;
                original = bytes;
                editor.Enabled = resetButton.Enabled = true;
                parseButton.Enabled = false;
                counts.Text = $"Исходная запись — {bytes.Length:N0} байт";
                status.Text = "Измените значение в среднем поле. В этом режиме структура объекта ELMA не проверяется.";
                return;
            }

            document = GridDocument.FromText(input.Text);
            original = document.Original;
            loadedGrid.Text = (document.UseForAllUsers ? "UseForAllUsers = true   " : "") + document.GridId;
            SetLoadedGridId(document.GridId);
            columns = document.Columns.OrderByDescending(c => c.OnView)
                .ThenByDescending(c => c.WasVisible).ThenBy(c => c.Container)
                .ThenBy(c => c.Order).ThenBy(c => c.DisplayName).ToArray();
            search.Enabled = filter.Enabled = resetButton.Enabled = true;
            basicButton.Enabled = document.CanKeepBasic;
            parseButton.Enabled = false;
            ResetView();
        }

        /// <summary>Снимает фильтры и заново показывает все колонки с текущими правками.</summary>
        private void ResetView()
        {
            InvalidateOutput();
            updating = true;
            search.Clear();
            filter.SelectedIndex = 0;
            updating = false;
            ListColumns();
            status.Text = document.UseForAllUsers
                ? "В записи установлен UseForAllUsers. Проверьте владельца вверху, этот флаг не определяет ключ записи."
                : "Галочка управляет видимостью. «Удалить» убирает запись из настройки. ELMA может добавить её заново.";
        }

        /// <summary>Проверяет вхождение подстроки без учёта регистра.</summary>
        private static bool Contains(string text, string query) =>
            text != null && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Проверяет, подходит ли колонка под строку поиска и фильтр состояния.</summary>
        private bool Matches(GridColumn c, string query, int mode)
        {
            if (query.Length != 0 && !Contains(c.DisplayName, query) && !Contains(c.Name, query) &&
                !Contains(c.Container, query) && !Contains(c.UniqueName, query)) return false;
            switch (mode)
            {
                case 1: return c.Visible;
                case 2: return !c.Visible && !c.Deleted;
                case 3: return c.Changed;
                case 4: return c.Deleted;
                default: return true;
            }
        }

        /// <summary>Заполняет таблицу по фильтру и связывает каждую строку с её колонкой GridState.</summary>
        private void ListColumns()
        {
            if (updating || columns == null) return;
            updating = true;
            try
            {
                table.Rows.Clear();
                var rows = new List<DataGridViewRow>();
                string query = search.Text.Trim();
                int mode = filter.SelectedIndex;
                foreach (GridColumn c in columns.Where(c => Matches(c, query, mode)))
                {
                    var row = new DataGridViewRow { Tag = c };
                    row.CreateCells(table, c.Visible, c.DisplayName, c.Container, c.Order, c.State, c.UniqueName);
                    row.Cells[0].ReadOnly = !c.CanToggle;
                    rows.Add(row);
                }
                if (rows.Count > 0) table.Rows.AddRange(rows.ToArray());
                table.ClearSelection();
            }
            finally { updating = false; }
            UpdateCounts();
        }

        /// <summary>Обновляет счётчики видимых и удаляемых колонок и доступность команд.</summary>
        private void UpdateCounts()
        {
            counts.Text = $"Всего {columns.Length}     В списке {table.Rows.Count}     " +
                          $"Видно {document.VisibleBefore} → {columns.Count(c => c.Visible)}     " +
                          $"К удалению {columns.Count(c => c.Deleted)}";
            generateButton.Enabled = columns.Any(c => c.Changed);
            UpdateButtons();
        }

        /// <summary>Возвращает только те выделенные колонки, которые можно изменить.</summary>
        private GridColumn[] Selected() => table.SelectedRows.Cast<DataGridViewRow>()
            .Select(row => row.Tag as GridColumn).Where(c => c != null && c.Editable).ToArray();

        /// <summary>Включает команды для выделенных строк и выбирает между удалением и возвратом колонок.</summary>
        private void UpdateButtons()
        {
            var selected = Selected();
            showButton.Enabled = selected.Any(c => !c.Deleted && !c.Visible);
            hideButton.Enabled = selected.Any(c => c.Visible);
            removeButton.Enabled = selected.Length > 0;
            removeButton.Text = selected.Length > 0 && selected.All(c => c.Deleted) ? "Вернуть" : "Удалить";
        }

        /// <summary>Меняет видимость выделенных колонок. При <c>null</c> ставит или снимает отметку на удаление.</summary>
        private void ChangeSelection(bool? show)
        {
            var selected = Selected();
            if (selected.Length == 0) return;
            bool remove = selected.Any(c => !c.Deleted);
            foreach (var c in selected)
            {
                if (show.HasValue) c.Visible = show.Value;
                else c.Deleted = remove;
            }
            InvalidateOutput();
            ListColumns();
            if (!show.HasValue && remove)
                status.Text = "Чтобы вернуть запись, выберите её в списке «К удалению» и нажмите «Вернуть». ELMA может заново создать удалённые колонки.";
        }

        /// <summary>Применяет флажок видимости к колонке и обновляет список после завершения редактирования.</summary>
        private void CheckChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (updating || e.RowIndex < 0 || e.ColumnIndex != 0 || columns == null) return;
            DataGridViewRow row = table.Rows[e.RowIndex];
            var col = (GridColumn)row.Tag;
            col.Visible = (bool)row.Cells[0].Value;
            row.Cells["State"].Value = col.State;
            InvalidateOutput();
            UpdateCounts();
            // Пока редактируется флажок, DataGridView не даёт убрать текущую строку из списка.
            if (filter.SelectedIndex > 0) BeginInvoke(new Action(ListColumns));
        }

        /// <summary>Завершает ввод, проверяет адрес записи и собирает новое значение bigdata.</summary>
        private void Generate()
        {
            InvalidateOutput();
            if (GridMode) table.EndEdit();
            if (FieldsMode) fieldTable.EndEdit();
            Target();
            if (GridMode) result = document.Build();
            else if (FieldsMode) result = fields.Build();
            else result = TextMode ? BlobValue.WriteUtf8(editor.Text) : BlobValue.FromText(editor.Text);
            ShowOutput();
        }

        /// <summary>Выводит UPDATE, новый Base64 или запрос для восстановления исходных данных.</summary>
        private void ShowOutput()
        {
            if (result == null) return;
            GridSql target = Target();
            bool raw = outputType.SelectedIndex == 1;
            bool rollback = outputType.SelectedIndex == 2;
            output.Text = raw ? Convert.ToBase64String(result) : target.Update(rollback ? original : result);
            // Прокручиваем длинный запрос к условию WHERE.
            output.Select(raw ? 0 : output.TextLength, 0);
            output.ScrollToCaret();
            status.Text = raw ? "Новый Base64 для bigdata. При копировании получится одна строка."
                : (target.Shared ? "Общая настройка. " : "") + (rollback
                    ? "Запрос для отката готов. Он вернёт исходное значение bigdata."
                    : "UPDATE готов. Запрос можно скопировать или сохранить в файл.");
            outputInfo.Text = target.Description + "   /   " + output.TextLength.ToString("N0") + " знаков";
            copyButton.Enabled = saveButton.Enabled = true;
        }

        /// <summary>Сохраняет выбранный результат в файл SQL или TXT в кодировке UTF-8 без BOM.</summary>
        private void SaveOutput()
        {
            bool raw = outputType.SelectedIndex == 1;
            string operation = raw ? "base64" : outputType.SelectedIndex == 2 ? "rollback" : "update";
            string name = new string(Target().Description.Select(ch =>
                char.IsLetterOrDigit(ch) || ch == '-' || ch == '.' ? ch : '_').Take(120).ToArray());
            using (var dialog = new SaveFileDialog {
                FileName = name + "_" + operation + (raw ? ".txt" : ".sql"),
                Filter = raw ? "Текст (*.txt)|*.txt" : "SQL (*.sql)|*.sql"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(dialog.FileName, output.Text, new UTF8Encoding(false));
                status.Text = "Сохранено в " + Path.GetFileName(dialog.FileName);
            }
        }
    }
}
