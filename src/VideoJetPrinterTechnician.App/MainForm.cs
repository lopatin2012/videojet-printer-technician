using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Forms;
using VideoJetPrinterTechnician.Core.Comparison;
using VideoJetPrinterTechnician.Core.Export;
using VideoJetPrinterTechnician.Core.Model;
using VideoJetPrinterTechnician.Core.Parsing;
using VideoJetPrinterTechnician.Core.Settings;
using VideoJetPrinterTechnician.Core.Storage;
using VideoJetPrinterTechnician.Protocol;
using VideoJetPrinterTechnician.ServiceHost;

namespace VideoJetPrinterTechnician.App
{
    public sealed class MainForm : Form
    {
        private readonly AppSettings _settings;
        private readonly ArchiveStore _store;

        private ArchiveDocument _document;
        private ComparisonResult _comparison;
        private bool _suppressEvents;
        private bool _silent;

        private MenuStrip _menuStrip;
        private ToolStrip _toolStrip;
        private StatusStrip _statusStrip;
        private TableLayoutPanel _topPanel;
        private ToolStripStatusLabel _statusLabel;
        private ToolStripStatusLabel _fileStatusLabel;
        private ToolStripStatusLabel _countStatusLabel;
        private ToolStripMenuItem _recentMenu;

        private SplitContainer _mainSplit;
        private SplitContainer _parameterSplit;
        private TabControl _leftTabs;
        private TreeView _archiveTree;
        private TreeView _parameterTree;
        private DataGridView _parameterGrid;
        private TextBox _searchBox;
        private Label _searchInfo;
        private Label _parameterDetails;

        private TabControl _rightTabs;
        private TabPage _parametersTab;
        private TabPage _compareTab;
        private TabPage _logTab;

        private DataGridView _compareGrid;
        private ComboBox _compareLeft;
        private ComboBox _compareRight;
        private Label _compareSummary;

        private TextBox _logBox;
        private TextBox _printerHost;
        private NumericUpDown _printerPort;
        private ComboBox _connectionType;
        private TextBox _comPort;
        private NumericUpDown _baudRate;
        private Label _printerStatus;
        private Button _connectButton;
        private Button _loadButton;
        private Button _writeButton;
        private Button _findButton;
        private bool _networkBusy;
        private ToolStripButton _saveButton;
        private ToolStripButton _backupButton;
        private ToolStripButton _compareButton;
        private LocalApiServer _apiServer;
        private NotifyIcon _notifyIcon;
        private BrandHeader _brandHeader;
        private Label _emptyState;
        private Label _serviceStatusLabel;
        private TextBox _serviceUrlBox;
        private Button _serviceStartButton;
        private Button _serviceStopButton;

        private readonly Font _folderFont;
        private readonly Font _leafFont;
        private readonly Font _monoFont;

        public MainForm()
        {
            _settings = SettingsStore.Load();
            ArchiveStore.MigrateLegacyArchives();
            if (string.IsNullOrWhiteSpace(_settings.ArchiveFolder) ||
                string.Equals(_settings.ArchiveFolder, ArchiveStore.LegacyDefaultFolder, StringComparison.OrdinalIgnoreCase))
            {
                _settings.ArchiveFolder = ArchiveStore.DefaultFolder;
            }
            _store = new ArchiveStore(_settings.ArchiveFolder);
            _folderFont = new Font("Segoe UI Semibold", 9F);
            _leafFont = new Font("Segoe UI", 9F);
            _monoFont = new Font("Consolas", 9F);

            Icon = UiHelpers.AppIcon;
            Text = "VideoJet Printer Technician";
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(1100, 720);
            Width = Math.Max(MinimumSize.Width, _settings.WindowWidth);
            Height = Math.Max(MinimumSize.Height, _settings.WindowHeight);
            var workArea = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(
                workArea.Left + Math.Max(0, (workArea.Width - Width) / 2),
                workArea.Top + Math.Max(0, (workArea.Height - Height) / 2));
            Font = new Font("Segoe UI", 9F);
            BackColor = UiHelpers.Background;
            AllowDrop = true;

            BuildUi();
            BuildTrayIcon();
            ApplySettingsToUi();
            RefreshArchiveTree();
            RefreshCompareSources();
            AppendLog("VideoJet Printer Technician запущен.");
            AppendLog("Папка архивов: " + _store.ArchiveFolder);

            Shown += OnShown;
            FormClosing += OnFormClosing;
            Resize += OnResize;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
        }

        private void BuildUi()
        {
            BuildMenu();
            BuildToolbar();
            BuildStatusBar();
            BuildMainLayout();
            BuildLeftPanel();
            BuildRightPanel();

            UiHelpers.ApplyToolStripRenderer(_menuStrip);
            UiHelpers.ApplyToolStripRenderer(_toolStrip);
            _brandHeader = new BrandHeader(
                UiHelpers.AppTitle,
                "Параметры, резервное копирование и восстановление принтеров VideoJet",
                Icon);

            _topPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0, 0, 0, 2)
            };
            _topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _menuStrip.Dock = DockStyle.Fill;
            _toolStrip.Dock = DockStyle.Fill;
            _topPanel.Controls.Add(_menuStrip, 0, 0);
            _topPanel.Controls.Add(_toolStrip, 0, 1);

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _brandHeader.Dock = DockStyle.Fill;
            _topPanel.Dock = DockStyle.Fill;
            _mainSplit.Dock = DockStyle.Fill;
            _statusStrip.Dock = DockStyle.Fill;
            rootLayout.Controls.Add(_brandHeader, 0, 0);
            rootLayout.Controls.Add(_topPanel, 0, 1);
            rootLayout.Controls.Add(_mainSplit, 0, 2);
            rootLayout.Controls.Add(_statusStrip, 0, 3);

            Controls.Add(rootLayout);
        }

        private void BuildMenu()
        {
            _menuStrip = new MenuStrip { Padding = new Padding(4, 2, 4, 2) };

            var file = new ToolStripMenuItem("Файл");
            file.DropDownItems.Add(new ToolStripMenuItem("Открыть...", null, (s, e) => OpenArchiveDialog()) { ShortcutKeys = Keys.Control | Keys.O });
            file.DropDownItems.Add(new ToolStripMenuItem("Импортировать в архив...", null, (s, e) => ImportArchiveDialog()));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(new ToolStripMenuItem("Сохранить", null, (s, e) => SaveArchive(false)) { ShortcutKeys = Keys.Control | Keys.S });
            file.DropDownItems.Add(new ToolStripMenuItem("Сохранить как...", null, (s, e) => SaveArchive(true)) { ShortcutKeys = Keys.Control | Keys.Shift | Keys.S });
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(new ToolStripMenuItem("Экспорт в CSV...", null, (s, e) => ExportCurrentCsv()));
            file.DropDownItems.Add(new ToolStripMenuItem("Экспорт в JSON...", null, (s, e) => ExportCurrentJson()));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(new ToolStripMenuItem("Выход", null, (s, e) => Close()) { ShortcutKeys = Keys.Alt | Keys.F4 });

            var archive = new ToolStripMenuItem("Архив");
            archive.DropDownItems.Add(new ToolStripMenuItem("Создать резервную копию...", null, (s, e) => CreateBackup()));
            archive.DropDownItems.Add(new ToolStripMenuItem("Скопировать на USB...", null, (s, e) => PrepareUsb()));
            archive.DropDownItems.Add(new ToolStripMenuItem("Открыть папку архивов", null, (s, e) => OpenArchiveFolder()));
            archive.DropDownItems.Add(new ToolStripMenuItem("Обновить список", null, (s, e) => RefreshArchiveTree()) { ShortcutKeys = Keys.F5 });
            archive.DropDownItems.Add(new ToolStripSeparator());
            _recentMenu = new ToolStripMenuItem("Последние файлы");
            archive.DropDownItems.Add(_recentMenu);

            var printer = new ToolStripMenuItem("Принтер");
            printer.DropDownItems.Add(new ToolStripMenuItem("Проверить связь", null, (s, e) => ConnectTest()));
            printer.DropDownItems.Add(new ToolStripSeparator());
            printer.DropDownItems.Add(new ToolStripMenuItem("Загрузить из принтера", null, (s, e) => DownloadFromPrinter()));
            printer.DropDownItems.Add(new ToolStripMenuItem("Записать в принтер", null, (s, e) => WriteToPrinter()));
            printer.DropDownItems.Add(new ToolStripSeparator());
            printer.DropDownItems.Add(new ToolStripMenuItem("Настройки...", null, (s, e) => OpenSettings()));

            var service = new ToolStripMenuItem("Сервис");
            service.DropDownItems.Add(new ToolStripMenuItem("Запустить локальный сервис", null, (s, e) => StartLocalService()));
            service.DropDownItems.Add(new ToolStripMenuItem("Остановить локальный сервис", null, (s, e) => StopLocalService()));
            service.DropDownItems.Add(new ToolStripMenuItem("Открыть /health", null, (s, e) => OpenServiceHealth()));
            service.DropDownItems.Add(new ToolStripSeparator());
            service.DropDownItems.Add(new ToolStripMenuItem("Настройки сервиса...", null, (s, e) => OpenSettings()));

            var help = new ToolStripMenuItem("Справка");
            help.DropDownItems.Add(new ToolStripMenuItem("О программе", null, (s, e) => new AboutForm().ShowDialog(this)));

            _menuStrip.Items.AddRange(new ToolStripItem[] { file, archive, printer, service, help });
            MainMenuStrip = _menuStrip;
        }

        private void BuildToolbar()
        {
            _toolStrip = new ToolStrip
            {
                GripStyle = ToolStripGripStyle.Hidden,
                Padding = new Padding(4, 3, 4, 3),
                ImageScalingSize = new Size(16, 16)
            };

            _toolStrip.Items.Add(UiHelpers.ToolButton("Открыть", (s, e) => OpenArchiveDialog()));
            _saveButton = UiHelpers.ToolButton("Сохранить", (s, e) => SaveArchive(false));
            _saveButton.Enabled = false;
            _toolStrip.Items.Add(_saveButton);
            _backupButton = UiHelpers.ToolButton("Резервная копия", (s, e) => CreateBackup());
            _backupButton.Enabled = false;
            _toolStrip.Items.Add(_backupButton);
            _compareButton = UiHelpers.ToolButton("Сравнить", (s, e) => RunCompare());
            _compareButton.Enabled = false;
            _toolStrip.Items.Add(_compareButton);
            _toolStrip.Items.Add(new ToolStripSeparator());
            _toolStrip.Items.Add(UiHelpers.ToolButton("Обновить", (s, e) => RefreshArchiveTree()));
            _toolStrip.Items.Add(UiHelpers.ToolButton("Настройки", (s, e) => OpenSettings()));
        }

        private void BuildStatusBar()
        {
            var status = new StatusStrip
            {
                SizingGrip = false,
                Padding = new Padding(8, 3, 8, 3),
                BackColor = UiHelpers.Navy,
                ForeColor = Color.White
            };
            _statusLabel = new ToolStripStatusLabel("Готово")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.White
            };
            _fileStatusLabel = new ToolStripStatusLabel("Файл не выбран")
            {
                BorderSides = ToolStripStatusLabelBorderSides.Left,
                Padding = new Padding(8, 0, 8, 0),
                ForeColor = Color.FromArgb(200, 216, 232)
            };
            _countStatusLabel = new ToolStripStatusLabel("")
            {
                BorderSides = ToolStripStatusLabelBorderSides.Left,
                Padding = new Padding(8, 0, 8, 0),
                ForeColor = Color.FromArgb(200, 216, 232)
            };
            status.Items.AddRange(new ToolStripItem[] { _statusLabel, _fileStatusLabel, _countStatusLabel });
            _statusStrip = status;
        }

        private void BuildMainLayout()
        {
            _mainSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1
            };
        }

        private void BuildLeftPanel()
        {
            _leftTabs = new ModernTabControl { Dock = DockStyle.Fill, TabWidth = 105, BackColor = Color.White };
            var archivesTab = new TabPage("Архивы") { Padding = new Padding(4), BackColor = Color.White };
            var printerTab = new TabPage("Принтер") { Padding = new Padding(8), BackColor = Color.White };

            var archivePanel = new Panel { Dock = DockStyle.Fill };
            var archiveTools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(2) };
            archiveTools.Items.Add(UiHelpers.ToolButton("Открыть", (s, e) => OpenSelectedArchive()));
            archiveTools.Items.Add(UiHelpers.ToolButton("Обновить", (s, e) => RefreshArchiveTree()));
            archiveTools.Items.Add(UiHelpers.ToolButton("Импорт", (s, e) => ImportArchiveDialog()));

            _archiveTree = new TreeView
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = false,
                ItemHeight = 22,
                Font = new Font("Segoe UI", 9F)
            };
            _archiveTree.NodeMouseDoubleClick += (s, e) => OpenArchiveNode(e.Node);
            _archiveTree.MouseDown += ArchiveTree_MouseDown;
            _archiveTree.AfterSelect += ArchiveTree_AfterSelect;

            archivePanel.Controls.Add(_archiveTree);
            archivePanel.Controls.Add(archiveTools);
            archiveTools.Dock = DockStyle.Top;

            archivesTab.Controls.Add(archivePanel);
            _leftTabs.TabPages.Add(archivesTab);
            _leftTabs.TabPages.Add(printerTab);
            var serviceTab = new TabPage("Сервис") { Padding = new Padding(8), BackColor = Color.White };
            _leftTabs.TabPages.Add(serviceTab);
            _mainSplit.Panel1.Controls.Add(_leftTabs);

            BuildPrinterTab(printerTab);
            BuildServiceTab(serviceTab);
        }

        private void BuildPrinterTab(TabPage page)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(4)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _connectionType = new ComboBox { Dock = DockStyle.Left, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _connectionType.Items.AddRange(new object[] { "TCP/IP", "COM" });
            _connectionType.SelectedIndexChanged += (s, e) => UpdateConnectionFields();

            _printerHost = new TextBox { Dock = DockStyle.Fill };
            _printerPort = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = 3001, Dock = DockStyle.Left, Width = 100 };
            _comPort = new TextBox { Dock = DockStyle.Left, Width = 120 };
            _baudRate = new NumericUpDown { Minimum = 1200, Maximum = 921600, Value = 115200, Dock = DockStyle.Left, Width = 120 };

            AddPrinterRow(layout, "Тип подключения", _connectionType, 0);
            AddPrinterRow(layout, "IP-адрес", _printerHost, 1);
            AddPrinterRow(layout, "Порт", _printerPort, 2);
            AddPrinterRow(layout, "COM-порт", _comPort, 3);
            AddPrinterRow(layout, "Скорость", _baudRate, 4);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 6, 0, 0) };
            _connectButton = UiHelpers.Button("Проверить связь", (s, e) => ConnectTest());
            _findButton = UiHelpers.Button("Найти принтер", async (s, e) => await FindPrintersAsync(false));
            _loadButton = UiHelpers.PrimaryButton("Загрузить", (s, e) => DownloadFromPrinter());
            _writeButton = UiHelpers.Button("Записать в принтер", (s, e) => WriteToPrinter());
            buttons.Controls.Add(_connectButton);
            buttons.Controls.Add(_findButton);
            buttons.Controls.Add(_loadButton);
            buttons.Controls.Add(_writeButton);
            buttons.Controls.Add(UiHelpers.Button("Восстановить (USB)", (s, e) => PrepareUsb()));
            layout.Controls.Add(buttons, 0, 5);
            layout.SetColumnSpan(buttons, 2);

            _printerStatus = new Label
            {
                Text = "Связь не проверялась.",
                ForeColor = UiHelpers.Muted,
                AutoSize = false,
                Height = 44,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 8, 0, 0)
            };
            layout.Controls.Add(_printerStatus, 0, 6);
            layout.SetColumnSpan(_printerStatus, 2);

            var note = new Label
            {
                Text = "Прямой обмен параметрами использует протокол ZBC2: «Загрузить» снимает параметры с принтера, " +
                       "«Записать в принтер» передаёт открытый архив по сети (перед записью автоматически создаётся резервная копия). " +
                       "Если IP-адрес неизвестен, нажмите «Найти принтер». Если принтер не отвечает по сети, используйте USB-архив.",
                ForeColor = UiHelpers.Muted,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = 92,
                Padding = new Padding(0, 10, 0, 0)
            };
            layout.Controls.Add(note, 0, 7);
            layout.SetColumnSpan(note, 2);

            page.Controls.Add(layout);
        }

        private static void AddPrinterRow(TableLayoutPanel layout, string label, Control control, int row)
        {
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
            layout.Controls.Add(control, 1, row);
        }

        private void BuildServiceTab(TabPage page)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                Padding = new Padding(4)
            };

            _serviceStatusLabel = new Label
            {
                Text = "Сервис остановлен.",
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = UiHelpers.Muted,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 6)
            };
            layout.Controls.Add(_serviceStatusLabel);
            _serviceUrlBox = new TextBox
            {
                ReadOnly = true,
                Dock = DockStyle.Top,
                Text = "http://127.0.0.1:8099/",
                Font = _monoFont
            };
            layout.Controls.Add(_serviceUrlBox);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(0, 6, 0, 6) };
            _serviceStartButton = UiHelpers.PrimaryButton("Запустить", (s, e) => StartLocalService());
            _serviceStopButton = UiHelpers.Button("Остановить", (s, e) => StopLocalService());
            _serviceStopButton.Enabled = false;
            buttons.Controls.Add(_serviceStartButton);
            buttons.Controls.Add(_serviceStopButton);
            buttons.Controls.Add(UiHelpers.Button("Открыть /health", (s, e) => OpenServiceHealth()));
            buttons.Controls.Add(UiHelpers.Button("Копировать URL", (s, e) => CopyServiceUrl()));
            layout.Controls.Add(buttons);

            var examples = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = _monoFont,
                Height = 250,
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(250, 250, 250),
                Text = "Примеры запросов:\r\n\r\n" +
                       "GET  /health\r\n\r\n" +
                       "GET  /backup?host=10.0.0.10&port=3001&name=Line1\r\n\r\n" +
                       "POST /backup\r\n" +
                       "{\r\n" +
                       "  \"host\": \"10.0.0.10\",\r\n" +
                       "  \"port\": 3001,\r\n" +
                       "  \"name\": \"Line1\"\r\n" +
                       "}\r\n\r\n" +
                       "GET  /list\r\n\r\n" +
                       "POST /write\r\n" +
                       "{\r\n" +
                       "  \"host\": \"10.0.0.10\",\r\n" +
                       "  \"port\": 3001,\r\n" +
                       "  \"archive\": \"C:\\\\Backups\\\\archive\",\r\n" +
                       "  \"backup\": true\r\n" +
                       "}\r\n\r\n" +
                       "POST /restore-usb\r\n" +
                       "{\r\n" +
                       "  \"archive\": \"C:\\\\Backups\\\\archive\",\r\n" +
                       "  \"drive\": \"E:\\\\\"\r\n" +
                       "}\r\n"
            };
            layout.Controls.Add(examples);

            var note = new Label
            {
                Text = "Сервис работает внутри этого приложения. Можно свернуть программу в трей — сервис продолжит работать. " +
                       "Для headless-режима используйте VideoJetPrinterTechnician.Service.exe serve.",
                ForeColor = UiHelpers.Muted,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0)
            };
            layout.Controls.Add(note);

            page.Controls.Add(layout);
        }

        private void BuildRightPanel()
        {
            _rightTabs = new ModernTabControl { Dock = DockStyle.Fill, TabWidth = 115, BackColor = Color.White };
            _parametersTab = new TabPage("Параметры") { Padding = new Padding(4), BackColor = Color.White };
            _compareTab = new TabPage("Сравнение") { Padding = new Padding(4), BackColor = Color.White };
            _logTab = new TabPage("Журнал") { Padding = new Padding(4), BackColor = Color.White };

            BuildParametersTab(_parametersTab);
            BuildCompareTab(_compareTab);
            BuildLogTab(_logTab);

            _rightTabs.TabPages.Add(_parametersTab);
            _rightTabs.TabPages.Add(_compareTab);
            _rightTabs.TabPages.Add(_logTab);
            _mainSplit.Panel2.Controls.Add(_rightTabs);
        }

        private void BuildParametersTab(TabPage page)
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(4) };
            var searchLabel = new Label { Text = "Поиск:", AutoSize = true, Location = new Point(6, 11) };
            _searchBox = new TextBox { Location = new Point(54, 7), Width = 320, Anchor = AnchorStyles.Left | AnchorStyles.Top };
            _searchBox.TextChanged += (s, e) => { if (!_suppressEvents) RefreshParameterGrid(); };
            var clear = UiHelpers.Button("Очистить", (s, e) => { _searchBox.Text = string.Empty; _searchBox.Focus(); });
            clear.Location = new Point(382, 5);
            clear.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            _searchInfo = new Label
            {
                Text = "Параметров: 0",
                AutoSize = true,
                ForeColor = UiHelpers.Muted,
                Location = new Point(480, 11),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };
            top.Controls.AddRange(new Control[] { searchLabel, _searchBox, clear, _searchInfo });

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1
            };
            _parameterSplit = split;

            _parameterTree = new TreeView
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = false,
                ItemHeight = 22
            };
            _parameterTree.AfterSelect += (s, e) => { if (!_suppressEvents) RefreshParameterGrid(); };
            split.Panel1.Controls.Add(_parameterTree);

            var gridPanel = new Panel { Dock = DockStyle.Fill };
            _parameterGrid = UiHelpers.CreateGrid();
            _parameterGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _parameterGrid.ShowCellToolTips = true;
            _parameterGrid.CellMouseEnter += ParameterGrid_CellMouseEnter;
            var nameColumn = UiHelpers.Column("name", "Параметр", 180);
            nameColumn.FillWeight = 26;
            nameColumn.MinimumWidth = 120;
            var valueColumn = UiHelpers.Column("value", "Значение", 260);
            valueColumn.FillWeight = 44;
            valueColumn.MinimumWidth = 200;
            var minColumn = UiHelpers.Column("min", "Мин", 60);
            minColumn.FillWeight = 10;
            minColumn.MinimumWidth = 60;
            var maxColumn = UiHelpers.Column("max", "Макс", 60);
            maxColumn.FillWeight = 10;
            maxColumn.MinimumWidth = 60;
            _parameterGrid.Columns.AddRange(nameColumn, valueColumn, minColumn, maxColumn);
            _parameterGrid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditParameterFromGrid(e.RowIndex); };
            _parameterGrid.SelectionChanged += (s, e) => UpdateParameterDetails();
            _parameterGrid.CellFormatting += ParameterGrid_CellFormatting;

            _emptyState = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 12F),
                ForeColor = UiHelpers.Muted,
                BackColor = Color.White,
                Text = "Откройте архив параметров\r\nили снимите их с принтера"
            };

            _parameterDetails = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                AutoEllipsis = true,
                Padding = new Padding(10, 8, 10, 4),
                ForeColor = UiHelpers.Muted,
                BackColor = Color.FromArgb(248, 250, 253),
                Text = "Выберите параметр."
            };

            gridPanel.Controls.Add(_parameterGrid);
            gridPanel.Controls.Add(_emptyState);
            gridPanel.Controls.Add(_parameterDetails);
            split.Panel2.Controls.Add(gridPanel);

            page.Controls.Add(split);
            page.Controls.Add(top);
        }

        private void BuildCompareTab(TabPage page)
        {
            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                ColumnCount = 4,
                RowCount = 3,
                Padding = new Padding(4)
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            top.Controls.Add(new Label { Text = "Архив A:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
            _compareLeft = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(_compareLeft, 1, 0);
            top.Controls.Add(new Label { Text = "Архив B:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 2, 0);
            _compareRight = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(_compareRight, 3, 0);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
            buttons.Controls.Add(UiHelpers.Button("Сравнить", (s, e) => RunCompare()));
            buttons.Controls.Add(UiHelpers.Button("Поменять местами", (s, e) => SwapCompare()));
            buttons.Controls.Add(UiHelpers.Button("Экспорт CSV", (s, e) => ExportComparisonCsv()));
            buttons.Controls.Add(UiHelpers.Button("Обновить список", (s, e) => RefreshCompareSources()));
            top.Controls.Add(buttons, 0, 1);
            top.SetColumnSpan(buttons, 4);

            _compareSummary = new Label
            {
                Text = "Выберите два архива и нажмите «Сравнить».",
                AutoSize = true,
                ForeColor = UiHelpers.Muted,
                Padding = new Padding(0, 8, 0, 0)
            };
            top.Controls.Add(_compareSummary, 0, 2);
            top.SetColumnSpan(_compareSummary, 4);

            _compareGrid = UiHelpers.CreateGrid();
            _compareGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            var statusColumn = UiHelpers.Column("status", "Статус", 100);
            statusColumn.FillWeight = 12;
            statusColumn.MinimumWidth = 80;
            var pathColumn = UiHelpers.Column("path", "Параметр", 250);
            pathColumn.FillWeight = 30;
            pathColumn.MinimumWidth = 150;
            var oldColumn = UiHelpers.Column("old", "Было", 220);
            oldColumn.FillWeight = 29;
            oldColumn.MinimumWidth = 130;
            var newColumn = UiHelpers.Column("new", "Стало", 220);
            newColumn.FillWeight = 29;
            newColumn.MinimumWidth = 130;
            _compareGrid.Columns.AddRange(statusColumn, pathColumn, oldColumn, newColumn);
            _compareGrid.CellFormatting += CompareGrid_CellFormatting;

            page.Controls.Add(_compareGrid);
            page.Controls.Add(top);
        }

        private void BuildLogTab(TabPage page)
        {
            _logBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = _monoFont,
                BackColor = Color.FromArgb(250, 250, 250)
            };
            page.Controls.Add(_logBox);
        }

        private void ApplySettingsToUi()
        {
            _printerHost.Text = _settings.LastPrinterHost;
            _printerPort.Value = Math.Max(_printerPort.Minimum, Math.Min(_printerPort.Maximum, _settings.LastPrinterPort));
            _connectionType.SelectedItem = string.Equals(_settings.ConnectionType, "COM", StringComparison.OrdinalIgnoreCase) ? "COM" : "TCP/IP";
            _comPort.Text = _settings.ComPort;
            _baudRate.Value = Math.Max(_baudRate.Minimum, Math.Min(_baudRate.Maximum, _settings.BaudRate));
            UpdateConnectionFields();
            BuildRecentMenu();
        }

        private void UpdateConnectionFields()
        {
            var tcp = string.Equals(_connectionType.SelectedItem as string, "TCP/IP", StringComparison.OrdinalIgnoreCase);
            if (_printerHost != null) _printerHost.Enabled = tcp;
            if (_printerPort != null) _printerPort.Enabled = tcp;
            if (_comPort != null) _comPort.Enabled = !tcp;
            if (_baudRate != null) _baudRate.Enabled = !tcp;
        }

        private void OnShown(object sender, EventArgs e)
        {
            try
            {
                _mainSplit.Panel1MinSize = 260;
                _mainSplit.Panel2MinSize = 500;
                _mainSplit.SplitterDistance = Math.Max(_mainSplit.Panel1MinSize,
                    Math.Min(380, _mainSplit.Width - _mainSplit.Panel2MinSize));

                if (_parameterSplit != null)
                {
                    _parameterSplit.Panel1MinSize = 180;
                    _parameterSplit.Panel2MinSize = 400;
                    _parameterSplit.SplitterDistance = Math.Max(_parameterSplit.Panel1MinSize,
                        Math.Min(240, _parameterSplit.Width - _parameterSplit.Panel2MinSize));
                }
            }
            catch
            {
                // размеры подстроятся автоматически
            }

            var args = Environment.GetCommandLineArgs();
            _silent = args.Any(a => string.Equals(a, "--quiet", StringComparison.OrdinalIgnoreCase));
            var archiveArg = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--") && File.Exists(a));
            if (archiveArg != null)
            {
                OpenArchive(archiveArg);
            }
            _searchBox?.Focus();

            if (_settings.LocalServiceEnabled)
            {
                StartLocalService();
            }

            var backupArg = args.Any(a => string.Equals(a, "--backup", StringComparison.OrdinalIgnoreCase));
            if (backupArg)
            {
                var host = GetArgument(args, "--host");
                var portText = GetArgument(args, "--port");
                if (!string.IsNullOrWhiteSpace(host)) _printerHost.Text = host;
                if (int.TryParse(portText, out var port)) _printerPort.Value = Math.Max(_printerPort.Minimum, Math.Min(_printerPort.Maximum, port));
                DownloadFromPrinter();
                if (args.Any(a => string.Equals(a, "--exit", StringComparison.OrdinalIgnoreCase)))
                {
                    Close();
                    return;
                }
            }

            var minimizedArg = args.Any(a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));
            if (minimizedArg || _settings.StartMinimized)
            {
                MinimizeToTray();
            }
            else if (!backupArg && string.IsNullOrWhiteSpace(_printerHost.Text))
            {
                // При первом запуске без сохранённого адреса сразу ищем принтер в локальной сети.
                _ = FindPrintersAsync(true);
            }
        }

        private static string GetArgument(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmDiscardChanges())
            {
                e.Cancel = true;
                return;
            }
            StopLocalService();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }
            SavePrinterSettings();
            _settings.WindowWidth = Width;
            _settings.WindowHeight = Height;
            SettingsStore.Save(_settings);
        }

        private void SavePrinterSettings()
        {
            _settings.LastPrinterHost = _printerHost.Text.Trim();
            _settings.LastPrinterPort = (int)_printerPort.Value;
            _settings.ConnectionType = _connectionType.SelectedItem as string ?? "TCP/IP";
            _settings.ComPort = _comPort.Text.Trim();
            _settings.BaudRate = (int)_baudRate.Value;
            _settings.ArchiveFolder = _store.ArchiveFolder;
        }

        private void BuildTrayIcon()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = Icon ?? UiHelpers.AppIcon,
                Text = UiHelpers.AppTitle,
                Visible = true
            };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Открыть", null, (s, e) => RestoreFromTray());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Запустить сервис", null, (s, e) => StartLocalService());
            menu.Items.Add("Остановить сервис", null, (s, e) => StopLocalService());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, (s, e) => Close());
            _notifyIcon.ContextMenuStrip = menu;
            _notifyIcon.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void OnResize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized && _notifyIcon != null)
            {
                Hide();
                _notifyIcon.Visible = true;
                _notifyIcon.ShowBalloonTip(1200, UiHelpers.AppTitle,
                    "Программа свёрнута в трей. Локальный сервис продолжает работать.", ToolTipIcon.Info);
            }
        }

        private void MinimizeToTray()
        {
            WindowState = FormWindowState.Minimized;
            Hide();
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = true;
            }
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void StartLocalService()
        {
            if (_apiServer != null && _apiServer.IsRunning)
            {
                UpdateServiceUi();
                return;
            }

            try
            {
                _apiServer = new LocalApiServer(
                    _settings.LocalServicePort,
                    _settings.LocalServiceBind,
                    _store.ArchiveFolder,
                    _settings.LocalServiceApiKey,
                    message => AppendLog("[API] " + message));
                _apiServer.Start();
                AppendLog("Локальный сервис запущен: " + _apiServer.BaseUrl);
            }
            catch (Exception ex)
            {
                _apiServer = null;
                AppendLog("Не удалось запустить локальный сервис: " + ex.Message);
            }
            UpdateServiceUi();
        }

        private void StopLocalService()
        {
            if (_apiServer == null)
            {
                UpdateServiceUi();
                return;
            }
            try
            {
                _apiServer.Stop();
                _apiServer.Dispose();
                AppendLog("Локальный сервис остановлен.");
            }
            catch (Exception ex)
            {
                AppendLog("Ошибка остановки локального сервиса: " + ex.Message);
            }
            _apiServer = null;
            UpdateServiceUi();
        }

        private void UpdateServiceUi()
        {
            if (_serviceStatusLabel == null || _serviceUrlBox == null) return;
            var running = _apiServer != null && _apiServer.IsRunning;
            _serviceStatusLabel.Text = running ? "Сервис запущен" : "Сервис остановлен";
            _serviceStatusLabel.ForeColor = running ? UiHelpers.Success : UiHelpers.Muted;
            _serviceUrlBox.Text = running
                ? _apiServer.BaseUrl
                : "http://127.0.0.1:" + _settings.LocalServicePort + "/";
            if (_serviceStartButton != null) _serviceStartButton.Enabled = !running;
            if (_serviceStopButton != null) _serviceStopButton.Enabled = running;
            if (_brandHeader != null)
            {
                _brandHeader.SetServiceState(running, running ? _apiServer.BaseUrl : null);
            }
        }

        private void OpenServiceHealth()
        {
            if (_apiServer == null || !_apiServer.IsRunning)
            {
                UiHelpers.ShowInfo(this, "Локальный сервис не запущен. Нажмите «Запустить» на вкладке «Сервис».");
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(_apiServer.BaseUrl + "health") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось открыть /health.", ex);
            }
        }

        private void CopyServiceUrl()
        {
            if (_serviceUrlBox == null) return;
            try
            {
                Clipboard.SetText(_serviceUrlBox.Text);
                _statusLabel.Text = "URL сервиса скопирован.";
            }
            catch
            {
                // ignored
            }
        }

        private void OpenArchiveDialog()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "Открыть архив параметров VideoJet",
                Filter = "Архивы параметров|*.*|Все файлы|*.*",
                CheckFileExists = true,
                Multiselect = false
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    OpenArchive(dialog.FileName);
                }
            }
        }

        private void OpenArchive(string path)
        {
            if (!ConfirmDiscardChanges()) return;
            try
            {
                var document = ArchiveParser.Load(path);
                SetDocument(document);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось открыть архив параметров.", ex);
            }
        }

        private void SetDocument(ArchiveDocument document)
        {
            _document = document;
            _comparison = null;
            PopulateParameterTree();
            RefreshParameterGrid();
            UpdateTitle();
            UpdateFileStatus();
            _saveButton.Enabled = true;
            _backupButton.Enabled = true;
            _compareButton.Enabled = true;
            RefreshCompareSources();
            AddRecentFile(document.FilePath);
            AppendLog($"Открыт архив: {document.FilePath} ({document.AllNodes.Count} узлов)");
            _statusLabel.Text = "Архив загружен.";
        }

        private void PopulateParameterTree()
        {
            _suppressEvents = true;
            try
            {
                _parameterTree.BeginUpdate();
                _parameterTree.Nodes.Clear();
                if (_document == null) return;

                var root = new TreeNode("Все параметры")
                {
                    Tag = _document.Root,
                    NodeFont = _folderFont
                };
                _parameterTree.Nodes.Add(root);
                AddParameterNodes(root, _document.Root);
                root.Expand();
                _parameterTree.SelectedNode = root;
            }
            finally
            {
                _parameterTree.EndUpdate();
                _suppressEvents = false;
            }
        }

        private void AddParameterNodes(TreeNode parent, ParameterNode node)
        {
            foreach (var child in node.Children)
            {
                var treeNode = new TreeNode(child.Name)
                {
                    Tag = child,
                    NodeFont = child.IsFolder ? _folderFont : _leafFont,
                    ForeColor = child.IsReadOnly ? Color.Gray : Color.Black
                };
                parent.Nodes.Add(treeNode);
                if (child.IsFolder)
                {
                    AddParameterNodes(treeNode, child);
                }
                else if (ValueFormatter.IsEncryptedPassword(child))
                {
                    treeNode.ForeColor = Color.Firebrick;
                }
            }
        }

        private void RefreshParameterGrid()
        {
            if (_document == null || _parameterGrid == null) return;

            var selected = _parameterTree.SelectedNode?.Tag as ParameterNode ?? _document.Root;
            var query = (_searchBox.Text ?? string.Empty).Trim();
            IEnumerable<ParameterNode> nodes;

            if (!string.IsNullOrEmpty(query))
            {
                nodes = _document.Leaves().Where(n =>
                    Contains(n.Path, query) ||
                    Contains(n.Name, query) ||
                    Contains(n.DisplayValue, query) ||
                    Contains(n.TypeLabel, query));
            }
            else if (selected == null)
            {
                nodes = Enumerable.Empty<ParameterNode>();
            }
            else if (selected.IsFolder)
            {
                nodes = selected.Descendants().Where(n => !n.IsFolder);
            }
            else
            {
                nodes = new[] { selected };
            }

            var list = nodes.Where(n => !n.IsFolder).OrderBy(n => n.Path, StringComparer.Ordinal).ToList();

            _parameterGrid.SuspendLayout();
            try
            {
                _parameterGrid.Rows.Clear();
                foreach (var node in list)
                {
                    var index = _parameterGrid.Rows.Add(
                        node.Name,
                        node.DisplayValue,
                        node.Min,
                        node.Max);
                    var row = _parameterGrid.Rows[index];
                    row.Tag = node;
                }
                if (_parameterGrid.Rows.Count > 0)
                {
                    _parameterGrid.Rows[0].Selected = true;
                    _parameterGrid.CurrentCell = _parameterGrid.Rows[0].Cells[0];
                }
            }
            finally
            {
                _parameterGrid.ResumeLayout();
            }

            _searchInfo.Text = string.IsNullOrEmpty(query)
                ? $"Параметров: {list.Count}"
                : $"Найдено: {list.Count}";
            _countStatusLabel.Text = $"Показано: {list.Count}";
            if (_emptyState != null)
            {
                _emptyState.Visible = list.Count == 0;
                if (_emptyState.Visible)
                {
                    _emptyState.Text = _document == null
                        ? "Откройте архив параметров\r\nили снимите их с принтера"
                        : (string.IsNullOrEmpty(query) ? "В этой папке нет параметров" : "Ничего не найдено");
                }
            }
            UpdateParameterDetails();
        }

        private static bool Contains(string text, string query)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void UpdateParameterDetails()
        {
            if (_parameterDetails == null) return;
            var node = GetSelectedParameter();
            if (node == null)
            {
                _parameterDetails.Text = "Выберите параметр.";
                return;
            }
            var selection = ParameterHints.BuildSelection(node);
            if (node.IsReadOnly)
            {
                selection += "  •  только чтение: " + (node.ReadOnlyReason ?? "служебное поле");
            }
            _parameterDetails.Text = selection;
        }

        private ParameterNode GetSelectedParameter()
        {
            if (_parameterGrid?.SelectedRows.Count > 0)
            {
                return _parameterGrid.SelectedRows[0].Tag as ParameterNode;
            }
            return null;
        }

        private void EditParameterFromGrid(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _parameterGrid.Rows.Count) return;
            var node = _parameterGrid.Rows[rowIndex].Tag as ParameterNode;
            EditParameter(node);
        }

        private void EditParameter(ParameterNode node)
        {
            if (node == null || node.IsFolder) return;
            if (node.IsReadOnly)
            {
                UiHelpers.ShowInfo(this, "Это поле нельзя изменить: " + (node.ReadOnlyReason ?? "служебные данные"));
                return;
            }

            using (var dialog = new ParameterEditForm(node))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var oldValue = node.Value;
                node.SetValue(dialog.ResultValue);
                _document.IsDirty = true;
                UpdateTitle();
                RefreshParameterGrid();
                AppendLog($"Изменён параметр {node.Path}: '{oldValue}' → '{node.Value}'");
                _statusLabel.Text = "Параметр изменён. Не забудьте сохранить архив.";
            }
        }

        private void ParameterGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var node = _parameterGrid.Rows[e.RowIndex].Tag as ParameterNode;
            if (node != null && node.IsReadOnly)
            {
                e.CellStyle.ForeColor = Color.Gray;
            }
        }

        private void ParameterGrid_CellMouseEnter(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex >= _parameterGrid.Rows.Count) return;
            var row = _parameterGrid.Rows[e.RowIndex];
            var node = row.Tag as ParameterNode;
            if (node == null) return;
            var cell = row.Cells[e.ColumnIndex];
            if (string.IsNullOrEmpty(cell.ToolTipText))
            {
                cell.ToolTipText = ParameterHints.Build(node);
            }
        }

        private void CompareGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var diff = _compareGrid.Rows[e.RowIndex].Tag as ParameterDifference;
            if (diff == null) return;

            switch (diff.Status)
            {
                case DifferenceStatus.Added:
                    e.CellStyle.BackColor = Color.FromArgb(232, 248, 232);
                    break;
                case DifferenceStatus.Removed:
                    e.CellStyle.BackColor = Color.FromArgb(253, 235, 235);
                    break;
                case DifferenceStatus.Changed:
                    e.CellStyle.BackColor = Color.FromArgb(255, 249, 220);
                    break;
            }
        }

        private bool ConfirmDiscardChanges()
        {
            if (_document == null || !_document.IsDirty) return true;

            var result = MessageBox.Show(
                this,
                "В текущем архиве есть несохранённые изменения. Сохранить их?",
                UiHelpers.AppTitle,
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel) return false;
            if (result == DialogResult.No) return true;
            return SaveArchive(false);
        }

        private bool SaveArchive(bool saveAs)
        {
            if (_document == null)
            {
                UiHelpers.ShowInfo(this, "Сначала откройте архив параметров.");
                return false;
            }

            var path = _document.FilePath;
            if (saveAs || string.IsNullOrEmpty(path))
            {
                using (var dialog = new SaveFileDialog
                {
                    Title = "Сохранить архив параметров",
                    Filter = "Архивы параметров|*.*|Все файлы|*.*",
                    FileName = string.IsNullOrEmpty(_document.FileName) ? "VideoJet archive" : _document.FileName,
                    OverwritePrompt = true
                })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                    path = dialog.FileName;
                }
            }

            try
            {
                if (_settings.AutoBackupBeforeSave && File.Exists(path))
                {
                    var backupPath = path + ".bak " + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    File.Copy(path, backupPath, false);
                    AppendLog("Создана локальная копия перед сохранением: " + backupPath);
                }

                ArchiveParser.Save(_document, path);
                UpdateTitle();
                UpdateFileStatus();
                RefreshArchiveTree();
                RefreshCompareSources();
                AddRecentFile(path);
                AppendLog("Сохранён архив: " + path);
                _statusLabel.Text = "Архив сохранён.";
                return true;
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось сохранить архив.", ex);
                return false;
            }
        }

        private void CreateBackup()
        {
            if (_document == null)
            {
                UiHelpers.ShowInfo(this, "Сначала откройте архив параметров.");
                return;
            }

            var defaultName = "Backup " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
            using (var dialog = new TextInputForm("Новая резервная копия", "Имя архива:", defaultName))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var entry = _store.SaveBackup(_document, dialog.Value);
                    RefreshArchiveTree();
                    RefreshCompareSources();
                    AppendLog("Создана резервная копия: " + entry.FilePath);
                    UiHelpers.ShowInfo(this, "Резервная копия создана:\n" + entry.FilePath);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось создать резервную копию.", ex);
                }
            }
        }

        private void ImportArchiveDialog()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "Импортировать архив в папку программы",
                Filter = "Архивы параметров|*.*|Все файлы|*.*",
                CheckFileExists = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var entry = _store.Import(dialog.FileName);
                    RefreshArchiveTree();
                    RefreshCompareSources();
                    AppendLog("Импортирован архив: " + entry.FilePath);
                    _statusLabel.Text = "Архив импортирован.";
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось импортировать архив.", ex);
                }
            }
        }

        private void RefreshArchiveTree()
        {
            if (_archiveTree == null) return;
            _archiveTree.BeginUpdate();
            try
            {
                _archiveTree.Nodes.Clear();
                var local = new TreeNode("Локальные архивы")
                {
                    NodeFont = _folderFont,
                    ToolTipText = _store.ArchiveFolder
                };
                _archiveTree.Nodes.Add(local);
                AddArchiveNodes(local, _store.ListArchives());

                var usbFolders = ArchiveStore.FindUsbArchiveFolders().ToList();
                var usbRoot = new TreeNode("USB-накопители") { NodeFont = _folderFont };
                _archiveTree.Nodes.Add(usbRoot);
                if (usbFolders.Count == 0)
                {
                    usbRoot.Nodes.Add(new TreeNode("USB с папкой Archives не найден") { ForeColor = Color.Gray });
                }
                else
                {
                    foreach (var folder in usbFolders)
                    {
                        var folderNode = new TreeNode(folder) { Tag = folder, NodeFont = _folderFont, ToolTipText = folder };
                        usbRoot.Nodes.Add(folderNode);
                        AddArchiveNodes(folderNode, _store.ListArchivesIn(folder, "USB"));
                    }
                }

                local.Expand();
                usbRoot.Expand();
                _archiveTree.SelectedNode = local;
            }
            finally
            {
                _archiveTree.EndUpdate();
            }
        }

        private void AddArchiveNodes(TreeNode parent, IReadOnlyList<ArchiveEntry> entries)
        {
            if (entries.Count == 0)
            {
                parent.Nodes.Add(new TreeNode("Нет архивов") { ForeColor = Color.Gray });
                return;
            }
            foreach (var entry in entries)
            {
                var node = new TreeNode(entry.DisplayName)
                {
                    Tag = entry,
                    ToolTipText = entry.FilePath + Environment.NewLine + entry.Details,
                    ForeColor = Color.FromArgb(40, 40, 40)
                };
                parent.Nodes.Add(node);
            }
        }

        private void ArchiveTree_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node?.Tag is ArchiveEntry entry)
            {
                _statusLabel.Text = entry.FilePath + "  •  " + entry.Details;
            }
        }

        private void ArchiveTree_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            var node = _archiveTree.GetNodeAt(e.X, e.Y);
            if (node == null) return;
            _archiveTree.SelectedNode = node;
            var entry = node.Tag as ArchiveEntry;
            var menu = new ContextMenuStrip();
            if (entry != null)
            {
                menu.Items.Add("Открыть", null, (s, ev) => OpenArchive(entry.FilePath));
                if (!string.Equals(entry.Source, "Локальные", StringComparison.OrdinalIgnoreCase))
                {
                    menu.Items.Add("Импортировать в локальные", null, (s, ev) => ImportEntry(entry));
                }
                menu.Items.Add("Копировать в папку...", null, (s, ev) => CopyEntryToFolder(entry));
                menu.Items.Add("Переименовать...", null, (s, ev) => RenameEntry(entry));
                menu.Items.Add("Удалить", null, (s, ev) => DeleteEntry(entry));
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Показать в проводнике", null, (s, ev) => ShowInExplorer(entry.FilePath));
            }
            else if (node.Tag is string folder)
            {
                menu.Items.Add("Обновить", null, (s, ev) => RefreshArchiveTree());
                menu.Items.Add("Открыть папку", null, (s, ev) => Process.Start("explorer.exe", folder));
            }
            else
            {
                menu.Items.Add("Обновить", null, (s, ev) => RefreshArchiveTree());
            }
            menu.Show(_archiveTree, e.Location);
        }

        private void OpenArchiveNode(TreeNode node)
        {
            if (node?.Tag is ArchiveEntry entry)
            {
                OpenArchive(entry.FilePath);
            }
        }

        private void OpenSelectedArchive()
        {
            if (_archiveTree.SelectedNode?.Tag is ArchiveEntry entry)
            {
                OpenArchive(entry.FilePath);
            }
            else
            {
                OpenArchiveDialog();
            }
        }

        private void ImportEntry(ArchiveEntry entry)
        {
            try
            {
                var imported = _store.Import(entry.FilePath);
                RefreshArchiveTree();
                AppendLog("Импортирован архив: " + imported.FilePath);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось импортировать архив.", ex);
            }
        }

        private void CopyEntryToFolder(ArchiveEntry entry)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Куда скопировать архив?";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _store.CopyTo(entry, dialog.SelectedPath);
                    AppendLog($"Архив скопирован в {dialog.SelectedPath}");
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось скопировать архив.", ex);
                }
            }
        }

        private void RenameEntry(ArchiveEntry entry)
        {
            using (var dialog = new TextInputForm("Переименовать архив", "Новое имя:", entry.FileName))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _store.Rename(entry, dialog.Value);
                    RefreshArchiveTree();
                    RefreshCompareSources();
                    AppendLog("Архив переименован: " + dialog.Value);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось переименовать архив.", ex);
                }
            }
        }

        private void DeleteEntry(ArchiveEntry entry)
        {
            if (!UiHelpers.Confirm(this, "Удалить архив?\n\n" + entry.FilePath)) return;
            try
            {
                _store.Delete(entry);
                RefreshArchiveTree();
                RefreshCompareSources();
                AppendLog("Архив удалён: " + entry.FilePath);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось удалить архив.", ex);
            }
        }

        private void ShowInExplorer(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            Process.Start("explorer.exe", "/select,\"" + path + "\"");
        }

        private void OpenArchiveFolder()
        {
            _store.EnsureFolder();
            Process.Start("explorer.exe", _store.ArchiveFolder);
        }

        private void PrepareUsb()
        {
            if (!ConfirmDiscardChanges()) return;

            string sourcePath = null;
            var entry = _archiveTree.SelectedNode?.Tag as ArchiveEntry;
            if (entry != null)
            {
                sourcePath = entry.FilePath;
            }
            else if (_document != null)
            {
                if (string.IsNullOrEmpty(_document.FilePath) && !SaveArchive(true)) return;
                sourcePath = _document.FilePath;
            }

            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                UiHelpers.ShowInfo(this, "Выберите архив в списке слева или откройте его.");
                return;
            }

            var usbFolders = ArchiveStore.FindUsbArchiveFolders().ToList();
            string destinationFolder;
            if (usbFolders.Count == 1)
            {
                destinationFolder = usbFolders[0];
            }
            else
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = usbFolders.Count == 0
                        ? "USB-накопитель с папкой Archives не найден. Выберите папку, куда скопировать архив."
                        : "Выберите папку Archives на нужном USB-накопителе.";
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    destinationFolder = dialog.SelectedPath;
                }
                Directory.CreateDirectory(destinationFolder);
            }

            try
            {
                var destination = Path.Combine(destinationFolder, Path.GetFileName(sourcePath));
                destination = ArchiveStore.MakeUniquePath(destination);
                File.Copy(sourcePath, destination, false);
                AppendLog("Архив скопирован на USB: " + destination);
                UiHelpers.ShowInfo(this,
                    "Архив скопирован:\n" + destination + "\n\n" +
                    "На принтере: Tools → Setup → Control → Parameter Archives → Restore Archive.\n" +
                    "Выберите этот архив и подтвердите восстановление.");
                _statusLabel.Text = "Архив подготовлен для восстановления через USB.";
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось скопировать архив на USB.", ex);
            }
        }

        private void RefreshCompareSources()
        {
            if (_compareLeft == null) return;
            var currentLeft = _compareLeft.SelectedItem;
            var currentRight = _compareRight.SelectedItem;

            var entries = _store.ListArchives().ToList();
            foreach (var usb in ArchiveStore.FindUsbArchiveFolders())
            {
                entries.AddRange(_store.ListArchivesIn(usb, "USB"));
            }

            var sources = new List<CompareSource>();
            if (_document != null)
            {
                sources.Add(new CompareSource
                {
                    Path = _document.FilePath,
                    Document = _document,
                    Display = "Текущий: " + _document.FileName
                });
            }
            foreach (var entry in entries.OrderByDescending(e => e.LastWriteTime))
            {
                sources.Add(new CompareSource
                {
                    Path = entry.FilePath,
                    Display = entry.DisplayName + " [" + entry.Source + "]"
                });
            }

            _suppressEvents = true;
            try
            {
                _compareLeft.Items.Clear();
                _compareRight.Items.Clear();
                foreach (var source in sources)
                {
                    _compareLeft.Items.Add(source);
                    _compareRight.Items.Add(source);
                }
                if (sources.Count > 0) _compareLeft.SelectedIndex = 0;
                if (sources.Count > 1) _compareRight.SelectedIndex = 1;
                else if (sources.Count > 0) _compareRight.SelectedIndex = 0;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void RunCompare()
        {
            var leftSource = _compareLeft?.SelectedItem as CompareSource;
            var rightSource = _compareRight?.SelectedItem as CompareSource;
            if (leftSource == null || rightSource == null)
            {
                UiHelpers.ShowInfo(this, "Выберите два архива для сравнения.");
                return;
            }

            try
            {
                var left = leftSource.Document ?? ArchiveParser.Load(leftSource.Path);
                var right = rightSource.Document ?? ArchiveParser.Load(rightSource.Path);
                _comparison = ArchiveComparer.Compare(left, right);
                _compareGrid.Rows.Clear();
                foreach (var difference in _comparison.Differences)
                {
                    var index = _compareGrid.Rows.Add(
                        difference.StatusText,
                        difference.Path,
                        difference.OldDisplay,
                        difference.NewDisplay);
                    _compareGrid.Rows[index].Tag = difference;
                }
                _compareSummary.Text = _comparison.Summary;
                _rightTabs.SelectedTab = _compareTab;
                AppendLog("Сравнение архивов: " + _comparison.Summary);
                _statusLabel.Text = _comparison.Summary;
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось сравнить архивы.", ex);
            }
        }

        private void SwapCompare()
        {
            if (_compareLeft == null || _compareRight == null) return;
            var left = _compareLeft.SelectedIndex;
            _compareLeft.SelectedIndex = _compareRight.SelectedIndex;
            _compareRight.SelectedIndex = left;
        }

        private void ExportCurrentCsv()
        {
            if (_document == null) { UiHelpers.ShowInfo(this, "Сначала откройте архив."); return; }
            using (var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "parameters.csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ArchiveExporter.ExportCsv(_document, dialog.FileName);
                    AppendLog("Экспорт CSV: " + dialog.FileName);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось экспортировать CSV.", ex);
                }
            }
        }

        private void ExportCurrentJson()
        {
            if (_document == null) { UiHelpers.ShowInfo(this, "Сначала откройте архив."); return; }
            using (var dialog = new SaveFileDialog { Filter = "JSON|*.json", FileName = "parameters.json" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ArchiveExporter.ExportJson(_document, dialog.FileName);
                    AppendLog("Экспорт JSON: " + dialog.FileName);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось экспортировать JSON.", ex);
                }
            }
        }

        private void ExportComparisonCsv()
        {
            if (_comparison == null) { UiHelpers.ShowInfo(this, "Сначала выполните сравнение."); return; }
            using (var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "differences.csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ArchiveExporter.ExportDifferencesCsv(_comparison, dialog.FileName);
                    AppendLog("Экспорт различий: " + dialog.FileName);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось экспортировать различия.", ex);
                }
            }
        }

        private void SetNetworkBusy(bool busy)
        {
            _networkBusy = busy;
            if (_connectButton != null) _connectButton.Enabled = !busy;
            if (_loadButton != null) _loadButton.Enabled = !busy;
            if (_writeButton != null) _writeButton.Enabled = !busy;
            if (_findButton != null) _findButton.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private async void ConnectTest()
        {
            if (_networkBusy) return;
            var host = _printerHost.Text.Trim();
            if (!int.TryParse(_printerPort.Value.ToString(), out var port))
            {
                UiHelpers.ShowInfo(this, "Укажите корректный порт.");
                return;
            }
            if (string.IsNullOrEmpty(host))
            {
                UiHelpers.ShowInfo(this, "Укажите IP-адрес принтера.");
                return;
            }

            SetNetworkBusy(true);
            _printerStatus.ForeColor = UiHelpers.Muted;
            _printerStatus.Text = $"Проверка {host}:{port}...";
            _statusLabel.Text = "Проверка связи...";
            AppendLog($"Проверка связи с {host}:{port}...");
            try
            {
                var result = await Zbc2EndpointProbe.ProbeAsync(host, port, 2500);
                if (result.IsPrinter)
                {
                    _printerStatus.ForeColor = Color.ForestGreen;
                    _printerStatus.Text = result.Message;
                    _statusLabel.Text = "Принтер отвечает.";
                    AppendLog(result.Message);
                    SavePrinterSettings();
                    SettingsStore.Save(_settings);
                }
                else
                {
                    _printerStatus.ForeColor = Color.Firebrick;
                    _printerStatus.Text = result.Message;
                    _statusLabel.Text = "Принтер не отвечает.";
                    AppendLog($"Проверка {host}:{port}: {result.Message}");
                }
            }
            catch (Exception ex)
            {
                _printerStatus.ForeColor = Color.Firebrick;
                _printerStatus.Text = "Ошибка связи: " + ex.Message;
                _statusLabel.Text = "Ошибка проверки связи.";
                AppendLog($"Ошибка проверки {host}:{port}: {ex.Message}");
            }
            finally
            {
                SetNetworkBusy(false);
            }
        }

        private async Task FindPrintersAsync(bool silent)
        {
            if (_networkBusy) return;
            var port = (int)_printerPort.Value;
            SetNetworkBusy(true);
            _printerStatus.ForeColor = UiHelpers.Muted;
            _printerStatus.Text = "Поиск принтеров VideoJet в локальной сети...";
            _statusLabel.Text = "Поиск принтеров...";
            AppendLog($"Поиск принтеров VideoJet в локальной сети (порт {port})...");
            try
            {
                var found = await Zbc2EndpointProbe.DiscoverAsync(port);
                if (found.Count == 0)
                {
                    _printerStatus.ForeColor = silent ? UiHelpers.Muted : Color.Firebrick;
                    _printerStatus.Text = "Принтер в локальной сети не найден. Укажите IP-адрес вручную или проверьте сеть.";
                    _statusLabel.Text = "Принтер не найден.";
                    AppendLog("Поиск принтеров: найдено 0.");
                    if (!silent)
                    {
                        UiHelpers.ShowInfo(this,
                            "Принтеры VideoJet в локальной сети не найдены.\n\n" +
                            "Проверьте сетевое подключение, порт " + port + " и укажите IP-адрес принтера вручную.");
                    }
                    return;
                }

                foreach (var ip in found)
                {
                    AppendLog("Найден принтер VideoJet: " + ip + ":" + port);
                }
                _printerHost.Text = found[0];
                SavePrinterSettings();
                SettingsStore.Save(_settings);
                _printerStatus.ForeColor = Color.ForestGreen;
                _printerStatus.Text = "Найден принтер VideoJet: " + string.Join(", ", found) + ".";
                _statusLabel.Text = "Принтер найден: " + found[0];
                if (!silent)
                {
                    UiHelpers.ShowInfo(this,
                        "Найдены принтеры VideoJet:\n" + string.Join("\n", found) +
                        "\n\nIP-адрес " + found[0] + " подставлен в поле «IP-адрес».");
                }
            }
            catch (Exception ex)
            {
                _printerStatus.ForeColor = Color.Firebrick;
                _printerStatus.Text = "Ошибка поиска принтеров: " + ex.Message;
                _statusLabel.Text = "Ошибка поиска принтеров.";
                AppendLog("Ошибка поиска принтеров: " + ex.Message);
                if (!silent) UiHelpers.ShowError(this, "Не удалось выполнить поиск принтеров.", ex);
            }
            finally
            {
                SetNetworkBusy(false);
            }
        }

        private void DownloadFromPrinter()
        {
            if (_networkBusy) return;
            var host = _printerHost.Text.Trim();
            var port = (int)_printerPort.Value;
            if (string.IsNullOrWhiteSpace(host))
            {
                UiHelpers.ShowInfo(this, "Укажите IP-адрес принтера.");
                return;
            }
            if (!File.Exists(Zbc2NativeClient.DllPath))
            {
                UiHelpers.ShowError(this,
                    "Не найден ZBC2.dll.\n\n" +
                    "Положите ZBC2.dll рядом с программой (папка " + AppDomain.CurrentDomain.BaseDirectory + ").");
                return;
            }
            if (!ConfirmDiscardChanges()) return;

            SetNetworkBusy(true);
            _printerStatus.ForeColor = UiHelpers.Muted;
            _printerStatus.Text = $"Загрузка параметров с {host}:{port}...";
            _statusLabel.Text = "Загрузка параметров с принтера...";
            AppendLog($"Загрузка параметров с {host}:{port}...");
            try
            {
                var client = new Zbc2NativeClient();
                var xml = client.DownloadParameters(new PrinterConnection(host, port, 30000));
                AppendLog("Получен XML параметров, символов: " + xml.Length);
                var document = ArchiveParser.Parse(xml, null);
                var name = "Backup " + SanitizeHost(host) + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
                var entry = _store.SaveBackup(document, name);
                SetDocument(ArchiveParser.Load(entry.FilePath));
                SavePrinterSettings();
                SettingsStore.Save(_settings);
                _printerStatus.ForeColor = Color.ForestGreen;
                _printerStatus.Text = "Параметры получены и сохранены в архив.";
                _statusLabel.Text = "Параметры принтера получены.";
                if (!_silent) UiHelpers.ShowInfo(this, "Параметры принтера получены и сохранены:\n" + entry.FilePath);
            }
            catch (Exception ex)
            {
                _printerStatus.ForeColor = Color.Firebrick;
                _printerStatus.Text = "Ошибка загрузки: " + ex.Message;
                _statusLabel.Text = "Ошибка загрузки параметров.";
                AppendLog("Ошибка загрузки параметров: " + ex.Message);
                if (!_silent) UiHelpers.ShowError(this, "Не удалось получить параметры с принтера.", ex);
            }
            finally
            {
                SetNetworkBusy(false);
            }
        }

        private static string SanitizeHost(string host)
        {
            return (host ?? string.Empty).Replace('.', '-').Replace(':', '-').Replace(' ', '_');
        }

        private void WriteToPrinter()
        {
            if (_networkBusy) return;
            var host = _printerHost.Text.Trim();
            var port = (int)_printerPort.Value;
            if (string.IsNullOrWhiteSpace(host))
            {
                UiHelpers.ShowInfo(this, "Укажите IP-адрес принтера.");
                return;
            }
            if (!File.Exists(Zbc2NativeClient.DllPath))
            {
                UiHelpers.ShowError(this,
                    "Не найден ZBC2.dll.\n\n" +
                    "Положите ZBC2.dll рядом с программой (папка " + AppDomain.CurrentDomain.BaseDirectory + ").");
                return;
            }

            ArchiveDocument targetDocument;
            string sourceLabel;
            string sourcePath = null;
            if (_document != null)
            {
                targetDocument = _document;
                sourceLabel = _document.FileName + (_document.IsDirty ? " (несохранённые изменения)" : string.Empty);
                sourcePath = _document.FilePath;
            }
            else
            {
                var entry = _archiveTree.SelectedNode?.Tag as ArchiveEntry;
                if (entry == null)
                {
                    UiHelpers.ShowInfo(this, "Откройте архив или выберите его в списке слева.");
                    return;
                }
                try
                {
                    targetDocument = ArchiveParser.Load(entry.FilePath);
                }
                catch (Exception ex)
                {
                    UiHelpers.ShowError(this, "Не удалось открыть архив.", ex);
                    return;
                }
                sourceLabel = entry.FileName;
                sourcePath = entry.FilePath;
            }

            string writeXml;
            try
            {
                writeXml = ArchiveWriter.ToXml(targetDocument);
            }
            catch (Exception ex)
            {
                UiHelpers.ShowError(this, "Не удалось подготовить архив к записи.", ex);
                return;
            }

            if (!UiHelpers.Confirm(this,
                "Записать настройки в принтер " + host + ":" + port + "?\n\n" +
                "Архив: " + sourceLabel + "\n" +
                (string.IsNullOrEmpty(sourcePath) ? string.Empty : sourcePath + "\n") + "\n" +
                "Перед записью программа автоматически снимет резервную копию текущих параметров принтера."))
            {
                return;
            }

            SetNetworkBusy(true);
            _printerStatus.ForeColor = UiHelpers.Muted;
            _printerStatus.Text = $"Запись параметров в {host}:{port}...";
            _statusLabel.Text = "Запись параметров в принтер...";
            AppendLog($"Запись архива «{sourceLabel}» в {host}:{port}...");
            try
            {
                var client = new Zbc2NativeClient();
                var connection = new PrinterConnection(host, port, 30000);

                AppendLog("Снятие резервной копии текущих параметров принтера...");
                var currentXml = client.DownloadParameters(connection);
                var currentDocument = ArchiveParser.Parse(currentXml, null);
                var backupName = "Before write " + SanitizeHost(host) + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
                var backupEntry = _store.SaveBackup(currentDocument, backupName);
                AppendLog("Резервная копия перед записью: " + backupEntry.FilePath);

                client.WriteParameters(connection, writeXml);
                SavePrinterSettings();
                SettingsStore.Save(_settings);
                RefreshArchiveTree();
                RefreshCompareSources();
                _printerStatus.ForeColor = Color.ForestGreen;
                _printerStatus.Text = "Параметры записаны в принтер.";
                _statusLabel.Text = "Параметры записаны в принтер.";
                AppendLog("Параметры записаны в принтер " + host + ":" + port + ".");
                if (!_silent)
                {
                    UiHelpers.ShowInfo(this,
                        "Параметры записаны в принтер " + host + ":" + port + ".\n\n" +
                        "Резервная копия состояния до записи:\n" + backupEntry.FilePath);
                }
            }
            catch (Exception ex)
            {
                _printerStatus.ForeColor = Color.Firebrick;
                _printerStatus.Text = "Ошибка записи: " + ex.Message;
                _statusLabel.Text = "Ошибка записи параметров.";
                AppendLog("Ошибка записи параметров: " + ex.Message);
                if (!_silent) UiHelpers.ShowError(this, "Не удалось записать параметры в принтер.", ex);
            }
            finally
            {
                SetNetworkBusy(false);
            }
        }

        private void OpenSettings()
        {
            SavePrinterSettings();
            using (var dialog = new SettingsForm(_settings))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _store.ArchiveFolder = _settings.ArchiveFolder;
                _store.EnsureFolder();
                ApplySettingsToUi();
                RefreshArchiveTree();
                RefreshCompareSources();
                StopLocalService();
                if (_settings.LocalServiceEnabled)
                {
                    StartLocalService();
                }
                AppendLog("Настройки сохранены.");
            }
        }

        private void AddRecentFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            _settings.RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
            _settings.RecentFiles.Insert(0, path);
            while (_settings.RecentFiles.Count > 10) _settings.RecentFiles.RemoveAt(_settings.RecentFiles.Count - 1);
            SettingsStore.Save(_settings);
            BuildRecentMenu();
        }

        private void BuildRecentMenu()
        {
            if (_recentMenu == null) return;
            _recentMenu.DropDownItems.Clear();
            var files = _settings.RecentFiles.Where(File.Exists).Take(10).ToList();
            if (files.Count == 0)
            {
                _recentMenu.DropDownItems.Add(new ToolStripMenuItem("Нет недавних файлов") { Enabled = false });
                return;
            }
            foreach (var file in files)
            {
                var item = new ToolStripMenuItem(file);
                item.Click += (s, e) => OpenArchive(file);
                _recentMenu.DropDownItems.Add(item);
            }
        }

        private void UpdateTitle()
        {
            var name = _document?.FileName ?? "нет файла";
            Text = UiHelpers.AppTitle + " — " + name + (_document?.IsDirty == true ? " *" : string.Empty);
        }

        private void UpdateFileStatus()
        {
            if (_fileStatusLabel == null) return;
            _fileStatusLabel.Text = _document?.FilePath ?? "Файл не выбран";
        }

        private void AppendLog(string message)
        {
            if (_logBox == null || IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLog), message); } catch { }
                return;
            }
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
            _logBox.AppendText(line);
            if (_logBox.TextLength > 200000)
            {
                _logBox.Text = _logBox.Text.Substring(_logBox.TextLength - 150000);
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            if (File.Exists(files[0]))
            {
                OpenArchive(files[0]);
            }
        }

        private sealed class CompareSource
        {
            public string Path { get; set; }
            public ArchiveDocument Document { get; set; }
            public string Display { get; set; }
            public override string ToString() => Display;
        }
    }
}

