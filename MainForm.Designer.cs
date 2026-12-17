using System.Drawing;
using System.Windows.Forms;

namespace BlobStoreHolderExplorer
{
    partial class MainForm
    {
        /// <summary>Выбор владельца настройки или поиск записи по ключу либо ID.</summary>
        private ComboBox targetMode;
        /// <summary>Полный Key или числовой ID записи в blobstoreholder.</summary>
        private TextBox directTarget;
        /// <summary>Подпись поля GridId при выборе настройки по владельцу.</summary>
        private Label labelGrid;
        /// <summary>Точный GridId или маска с процентом для поиска нескольких портлетов.</summary>
        private ComboBox gridId;
        /// <summary>Копирует SQL для поиска записей в выбранной области.</summary>
        private Button listButton;
        /// <summary>Режим разбора и редактирования содержимого bigdata.</summary>
        private ComboBox format;
        /// <summary>GridId и признак общей настройки из загруженного объекта.</summary>
        private Label loadedGrid;
        /// <summary>Общее поле для правки текста UTF-8 и замены Base64.</summary>
        private TextBox editor;
        /// <summary>Поля объекта .NET с исходными и новыми значениями.</summary>
        private DataGridView fieldTable;
        /// <summary>Логин владельца без префикса u_.</summary>
        private TextBox login;
        /// <summary>Копирует запрос выгрузки Base64 по точному адресу или маске GridId.</summary>
        private Button selectButton;
        /// <summary>Подпись исходного значения в верхней части формы.</summary>
        private Label labelBase64;
        /// <summary>Открывает файл с выгрузкой Base64.</summary>
        private Button openButton;
        /// <summary>Очищает исходное значение и связанные с ним правки.</summary>
        private Button clearButton;
        /// <summary>Загружает исходные данные в выбранный редактор.</summary>
        private Button parseButton;
        /// <summary>Исходный Base64 из буфера обмена или файла.</summary>
        private TextBox input;
        /// <summary>Подпись поиска или поля для нового значения.</summary>
        private Label labelFind;
        /// <summary>Строка поиска по колонкам грида или полям .NET.</summary>
        private TextBox search;
        /// <summary>Отбор колонок по видимости и внесённым изменениям.</summary>
        private ComboBox filter;
        /// <summary>Делает выделенные колонки видимыми.</summary>
        private Button showButton;
        /// <summary>Скрывает выделенные колонки, сохраняя их в GridState.</summary>
        private Button hideButton;
        /// <summary>Отмечает выделенные колонки на удаление или возвращает их.</summary>
        private Button removeButton;
        /// <summary>Отменяет правки в текущем редакторе.</summary>
        private Button resetButton;
        /// <summary>Оставляет видимыми «Название», «Автор» и «Дата создания».</summary>
        private Button basicButton;
        /// <summary>Колонки грида с флажками видимости и состоянием правок.</summary>
        private DataGridView table;
        /// <summary>Количество загруженных и изменённых элементов.</summary>
        private Label counts;
        /// <summary>Собирает отредактированную запись и формирует результат.</summary>
        private Button generateButton;
        /// <summary>Переключатель между UPDATE, новым Base64 и запросом для отката.</summary>
        private ComboBox outputType;
        /// <summary>Копирует выбранный результат целиком.</summary>
        private Button copyButton;
        /// <summary>Сохраняет результат в файл.</summary>
        private Button saveButton;
        /// <summary>Адрес записи и размер результата в символах.</summary>
        private Label outputInfo;
        /// <summary>Текст SQL или новый Base64 для копирования и сохранения.</summary>
        private TextBox output;
        /// <summary>Подсказки по текущему действию и сообщения об ошибках.</summary>
        private Label status;

        /// <summary>Создаёт стандартные элементы WinForms, задаёт их расположение и порядок перехода по Tab.</summary>
        private void InitializeComponent()
        {
            this.targetMode = new ComboBox();
            this.directTarget = new TextBox();
            this.labelGrid = new Label();
            this.gridId = new ComboBox();
            this.listButton = new Button();
            this.format = new ComboBox();
            this.loadedGrid = new Label();
            this.editor = new TextBox();
            this.fieldTable = new DataGridView();
            this.login = new TextBox();
            this.selectButton = new Button();
            this.labelBase64 = new Label();
            this.openButton = new Button();
            this.clearButton = new Button();
            this.parseButton = new Button();
            this.input = new TextBox();
            this.labelFind = new Label();
            this.search = new TextBox();
            this.filter = new ComboBox();
            this.showButton = new Button();
            this.hideButton = new Button();
            this.removeButton = new Button();
            this.resetButton = new Button();
            this.basicButton = new Button();
            this.table = new DataGridView();
            this.counts = new Label();
            this.generateButton = new Button();
            this.outputType = new ComboBox();
            this.copyButton = new Button();
            this.saveButton = new Button();
            this.outputInfo = new Label();
            this.output = new TextBox();
            this.status = new Label();
            ((System.ComponentModel.ISupportInitialize)(this.table)).BeginInit();
            this.SuspendLayout();
            // targetMode
            this.targetMode.Name = "targetMode";
            this.targetMode.DropDownStyle = ComboBoxStyle.DropDownList;
            this.targetMode.Items.AddRange(new object[] { "Пользователь", "elma", "elma_all", "Полный Key", "ID записи" });
            this.targetMode.Location = new Point(10, 10);
            this.targetMode.Size = new Size(122, 21);
            this.targetMode.TabIndex = 0;
            // login
            this.login.Name = "login";
            this.login.MaxLength = 180;
            this.login.Location = new Point(138, 10);
            this.login.Size = new Size(148, 21);
            this.login.TabIndex = 1;
            this.login.Text = "admin";
            // labelGrid
            this.labelGrid.Name = "labelGrid";
            this.labelGrid.Location = new Point(293, 13);
            this.labelGrid.Size = new Size(39, 16);
            this.labelGrid.Text = "GridId";
            // gridId
            this.gridId.Name = "gridId";
            this.gridId.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            this.gridId.Location = new Point(334, 10);
            this.gridId.Size = new Size(334, 21);
            this.gridId.Items.AddRange(new object[] {
                "documents_grid", GridSql.PortletPrefix + "%", GridSql.PortletTemplate,
                "documents_portlet_grid_", "documents_grid_"
            });
            this.gridId.Text = "documents_grid";
            this.gridId.TabIndex = 2;
            // directTarget
            this.directTarget.Name = "directTarget";
            this.directTarget.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            this.directTarget.Location = new Point(138, 10);
            this.directTarget.Size = new Size(530, 21);
            this.directTarget.Visible = false;
            this.directTarget.TabIndex = 1;
            // listButton
            this.listButton.Name = "listButton";
            this.listButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.listButton.UseVisualStyleBackColor = true;
            this.listButton.Location = new Point(674, 8);
            this.listButton.Size = new Size(113, 25);
            this.listButton.Text = "Ключи (SQL)";
            this.listButton.TabIndex = 3;
            // selectButton
            this.selectButton.Name = "selectButton";
            this.selectButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.selectButton.UseVisualStyleBackColor = true;
            this.selectButton.Location = new Point(793, 8);
            this.selectButton.Size = new Size(138, 25);
            this.selectButton.TabIndex = 4;
            this.selectButton.Text = "Копировать SELECT";
            // labelBase64
            this.labelBase64.Name = "labelBase64";
            this.labelBase64.Location = new Point(9, 43);
            this.labelBase64.Size = new Size(106, 16);
            this.labelBase64.Text = "Исходный Base64";
            // format
            this.format.Name = "format";
            this.format.DropDownStyle = ComboBoxStyle.DropDownList;
            this.format.Items.AddRange(new object[] { "Колонки грида", "Текст UTF-8", "Замена Base64", "Строки и GUID .NET" });
            this.format.Location = new Point(119, 40);
            this.format.Size = new Size(132, 21);
            this.format.TabIndex = 5;
            // loadedGrid
            this.loadedGrid.Name = "loadedGrid";
            this.loadedGrid.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            this.loadedGrid.AutoEllipsis = true;
            this.loadedGrid.Location = new Point(257, 43);
            this.loadedGrid.Size = new Size(331, 17);
            // openButton
            this.openButton.Name = "openButton";
            this.openButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.openButton.UseVisualStyleBackColor = true;
            this.openButton.Location = new Point(593, 38);
            this.openButton.Size = new Size(124, 25);
            this.openButton.TabIndex = 6;
            this.openButton.Text = "Открыть файл...";
            // clearButton
            this.clearButton.Name = "clearButton";
            this.clearButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.clearButton.UseVisualStyleBackColor = true;
            this.clearButton.Location = new Point(723, 38);
            this.clearButton.Size = new Size(94, 25);
            this.clearButton.TabIndex = 7;
            this.clearButton.Text = "Очистить";
            // parseButton
            this.parseButton.Name = "parseButton";
            this.parseButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.parseButton.UseVisualStyleBackColor = true;
            this.parseButton.Location = new Point(823, 38);
            this.parseButton.Size = new Size(108, 25);
            this.parseButton.TabIndex = 8;
            this.parseButton.Text = "Разобрать";
            // input
            this.input.Name = "input";
            this.input.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            this.input.Multiline = true;
            this.input.MaxLength = 8388608;
            this.input.ScrollBars = ScrollBars.Vertical;
            this.input.AcceptsReturn = true;
            this.input.Location = new Point(10, 69);
            this.input.Size = new Size(921, 70);
            this.input.TabIndex = 9;
            // labelFind
            this.labelFind.Name = "labelFind";
            this.labelFind.Location = new Point(9, 152);
            this.labelFind.AutoSize = true;
            this.labelFind.TabIndex = 10;
            this.labelFind.Text = "Поиск";
            // search
            this.search.Name = "search";
            this.search.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            this.search.Location = new Point(53, 149);
            this.search.Size = new Size(252, 21);
            this.search.TabIndex = 11;
            // filter
            this.filter.Name = "filter";
            this.filter.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.filter.DropDownStyle = ComboBoxStyle.DropDownList;
            this.filter.Items.AddRange(new object[] { "Все колонки", "Видимые", "Скрытые", "Изменённые", "К удалению" });
            this.filter.Location = new Point(313, 149);
            this.filter.Size = new Size(145, 21);
            this.filter.TabIndex = 12;
            // showButton
            this.showButton.Name = "showButton";
            this.showButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.showButton.UseVisualStyleBackColor = true;
            this.showButton.Location = new Point(467, 146);
            this.showButton.Size = new Size(84, 25);
            this.showButton.TabIndex = 13;
            this.showButton.Text = "Показать";
            // hideButton
            this.hideButton.Name = "hideButton";
            this.hideButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.hideButton.UseVisualStyleBackColor = true;
            this.hideButton.Location = new Point(557, 146);
            this.hideButton.Size = new Size(84, 25);
            this.hideButton.TabIndex = 14;
            this.hideButton.Text = "Скрыть";
            // removeButton
            this.removeButton.Name = "removeButton";
            this.removeButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.removeButton.UseVisualStyleBackColor = true;
            this.removeButton.Location = new Point(647, 146);
            this.removeButton.Size = new Size(84, 25);
            this.removeButton.TabIndex = 15;
            this.removeButton.Text = "Удалить";
            // resetButton
            this.resetButton.Name = "resetButton";
            this.resetButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.resetButton.UseVisualStyleBackColor = true;
            this.resetButton.Location = new Point(737, 146);
            this.resetButton.Size = new Size(84, 25);
            this.resetButton.TabIndex = 16;
            this.resetButton.Text = "Сбросить";
            // basicButton
            this.basicButton.Name = "basicButton";
            this.basicButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            this.basicButton.UseVisualStyleBackColor = true;
            this.basicButton.Location = new Point(827, 146);
            this.basicButton.Size = new Size(104, 25);
            this.basicButton.TabIndex = 17;
            this.basicButton.Text = "Оставить 3 поля";
            // table
            this.table.Name = "table";
            this.table.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            this.table.AllowUserToAddRows = false;
            this.table.AllowUserToDeleteRows = false;
            this.table.AllowUserToResizeRows = false;
            this.table.RowHeadersVisible = false;
            this.table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.table.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.table.EditMode = DataGridViewEditMode.EditOnEnter;
            this.table.Location = new Point(10, 178);
            this.table.Size = new Size(921, 298);
            this.table.TabIndex = 18;
            // fieldTable
            this.fieldTable.Name = "fieldTable";
            this.fieldTable.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            this.fieldTable.AllowUserToAddRows = false;
            this.fieldTable.AllowUserToDeleteRows = false;
            this.fieldTable.AutoGenerateColumns = false;
            this.fieldTable.RowHeadersVisible = false;
            this.fieldTable.Location = new Point(10, 178);
            this.fieldTable.Size = new Size(921, 298);
            this.fieldTable.TabIndex = 18;
            this.fieldTable.Visible = false;
            // editor
            this.editor.Name = "editor";
            this.editor.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            this.editor.Multiline = true;
            this.editor.MaxLength = 8388608;
            this.editor.ScrollBars = ScrollBars.Both;
            this.editor.AcceptsReturn = true;
            this.editor.AcceptsTab = true;
            this.editor.Location = new Point(10, 178);
            this.editor.Size = new Size(921, 298);
            this.editor.TabIndex = 18;
            this.editor.Visible = false;
            // counts
            this.counts.Name = "counts";
            this.counts.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            this.counts.AutoEllipsis = true;
            this.counts.Location = new Point(9, 483);
            this.counts.Size = new Size(921, 18);
            this.counts.TabIndex = 19;
            // generateButton
            this.generateButton.Name = "generateButton";
            this.generateButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            this.generateButton.UseVisualStyleBackColor = true;
            this.generateButton.Location = new Point(10, 509);
            this.generateButton.Size = new Size(115, 25);
            this.generateButton.TabIndex = 20;
            this.generateButton.Text = "Сформировать";
            // outputType
            this.outputType.Name = "outputType";
            this.outputType.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            this.outputType.DropDownStyle = ComboBoxStyle.DropDownList;
            this.outputType.Items.AddRange(new object[] { "UPDATE", "Новый Base64", "Откат SQL" });
            this.outputType.Location = new Point(132, 511);
            this.outputType.Size = new Size(146, 21);
            this.outputType.TabIndex = 21;
            // copyButton
            this.copyButton.Name = "copyButton";
            this.copyButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            this.copyButton.UseVisualStyleBackColor = true;
            this.copyButton.Location = new Point(286, 509);
            this.copyButton.Size = new Size(108, 25);
            this.copyButton.TabIndex = 22;
            this.copyButton.Text = "Копировать";
            // saveButton
            this.saveButton.Name = "saveButton";
            this.saveButton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            this.saveButton.UseVisualStyleBackColor = true;
            this.saveButton.Location = new Point(400, 509);
            this.saveButton.Size = new Size(108, 25);
            this.saveButton.TabIndex = 23;
            this.saveButton.Text = "Сохранить...";
            // outputInfo
            this.outputInfo.Name = "outputInfo";
            this.outputInfo.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            this.outputInfo.AutoEllipsis = true;
            this.outputInfo.Location = new Point(518, 515);
            this.outputInfo.Size = new Size(412, 17);
            this.outputInfo.TabIndex = 24;
            // output
            this.output.Name = "output";
            this.output.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            this.output.Multiline = true;
            this.output.ReadOnly = true;
            this.output.MaxLength = 0;
            this.output.ScrollBars = ScrollBars.Vertical;
            this.output.Location = new Point(10, 541);
            this.output.Size = new Size(921, 110);
            this.output.TabIndex = 25;
            // status
            this.status.Name = "status";
            this.status.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            this.status.AutoEllipsis = true;
            this.status.Location = new Point(9, 658);
            this.status.Size = new Size(921, 28);
            this.status.TabIndex = 26;
            this.status.Text = "Вставьте все строки столбца base64 и нажмите «Разобрать».";
            // MainForm
            this.AutoScaleDimensions = new SizeF(6F, 13F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(941, 688);
            this.MinimumSize = new Size(876, 585);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Name = "MainForm";
            this.Text = "BlobStoreHolderExplorer";
            this.Controls.Add(this.targetMode);
            this.Controls.Add(this.directTarget);
            this.Controls.Add(this.labelGrid);
            this.Controls.Add(this.gridId);
            this.Controls.Add(this.listButton);
            this.Controls.Add(this.format);
            this.Controls.Add(this.loadedGrid);
            this.Controls.Add(this.editor);
            this.Controls.Add(this.fieldTable);
            this.Controls.Add(this.login);
            this.Controls.Add(this.selectButton);
            this.Controls.Add(this.labelBase64);
            this.Controls.Add(this.openButton);
            this.Controls.Add(this.clearButton);
            this.Controls.Add(this.parseButton);
            this.Controls.Add(this.input);
            this.Controls.Add(this.labelFind);
            this.Controls.Add(this.search);
            this.Controls.Add(this.filter);
            this.Controls.Add(this.showButton);
            this.Controls.Add(this.hideButton);
            this.Controls.Add(this.removeButton);
            this.Controls.Add(this.resetButton);
            this.Controls.Add(this.basicButton);
            this.Controls.Add(this.table);
            this.Controls.Add(this.counts);
            this.Controls.Add(this.generateButton);
            this.Controls.Add(this.outputType);
            this.Controls.Add(this.copyButton);
            this.Controls.Add(this.saveButton);
            this.Controls.Add(this.outputInfo);
            this.Controls.Add(this.output);
            this.Controls.Add(this.status);
            ((System.ComponentModel.ISupportInitialize)(this.table)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
