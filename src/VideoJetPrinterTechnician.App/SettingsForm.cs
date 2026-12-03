using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using VideoJetPrinterTechnician.Core.Settings;

namespace VideoJetPrinterTechnician.App
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly TextBox _archiveFolder;
        private readonly CheckBox _autoBackup;
        private readonly CheckBox _serviceEnabled;
        private readonly NumericUpDown _servicePort;
        private readonly ComboBox _serviceBind;
        private readonly TextBox _serviceKey;
        private readonly CheckBox _startMinimized;

        public SettingsForm(AppSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Text = "Настройки";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(700, 620);
            MinimumSize = new Size(700, 620);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = UiHelpers.Background;
            Font = new Font("Segoe UI", 9F);
            Icon = UiHelpers.AppIcon;

            var header = BuildHeader();
            var footer = new FlowLayoutPanel
            {
                Height = 66,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 15, 18, 0),
                BackColor = Color.White
            };
            var cancel = UiHelpers.Button("Отмена", (s, e) => { DialogResult = DialogResult.Cancel; Close(); });
            var save = UiHelpers.PrimaryButton("Сохранить", (s, e) => { ApplySettings(); DialogResult = DialogResult.OK; Close(); });
            cancel.AutoSize = false;
            save.AutoSize = false;
            cancel.Size = new Size(92, 32);
            save.Size = new Size(110, 34);
            footer.Controls.Add(save);
            footer.Controls.Add(cancel);

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 11,
                Padding = new Padding(24, 14, 24, 14),
                BackColor = UiHelpers.Background
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));

            AddSection(content, "Архивы", 0);
            AddLabel(content, "Папка архивов:", 1);
            _archiveFolder = new TextBox { Text = settings.ArchiveFolder, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 4) };
            content.Controls.Add(_archiveFolder, 1, 1);
            var browse = UiHelpers.Button("Обзор...", BrowseArchiveFolder);
            browse.AutoSize = false;
            browse.Dock = DockStyle.Fill;
            content.Controls.Add(browse, 2, 1);

            AddLabel(content, "Автосохранение:", 2);
            _autoBackup = new CheckBox
            {
                Text = "Создавать резервную копию перед сохранением архива",
                Checked = settings.AutoBackupBeforeSave,
                AutoSize = true,
                Padding = new Padding(0, 4, 0, 0)
            };
            content.Controls.Add(_autoBackup, 1, 2);
            content.SetColumnSpan(_autoBackup, 2);

            content.Controls.Add(new Panel { Height = 10, Dock = DockStyle.Fill }, 0, 3);
            content.SetColumnSpan(content.GetControlFromPosition(0, 3), 3);

            AddSection(content, "Локальный HTTP-сервис", 4);
            _serviceEnabled = new CheckBox
            {
                Text = "Запускать сервис при старте программы",
                Checked = settings.LocalServiceEnabled,
                AutoSize = true,
                Padding = new Padding(0, 4, 0, 0)
            };
            content.Controls.Add(_serviceEnabled, 1, 5);
            content.SetColumnSpan(_serviceEnabled, 2);

            AddLabel(content, "Порт API:", 6);
            var serviceFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
            _servicePort = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 65535,
                Value = Math.Max(1, Math.Min(65535, settings.LocalServicePort)),
                Width = 80,
                Margin = new Padding(0, 4, 12, 4)
            };
            serviceFlow.Controls.Add(_servicePort);
            serviceFlow.Controls.Add(new Label { Text = "Интерфейс:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _serviceBind = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 200,
                Margin = new Padding(4, 4, 0, 4)
            };
            _serviceBind.Items.AddRange(new object[] { "localhost", "any" });
            _serviceBind.SelectedItem = string.Equals(settings.LocalServiceBind, "any", StringComparison.OrdinalIgnoreCase) ? "any" : "localhost";
            serviceFlow.Controls.Add(_serviceBind);
            content.Controls.Add(serviceFlow, 1, 6);
            content.SetColumnSpan(serviceFlow, 2);

            AddLabel(content, "API-ключ:", 7);
            _serviceKey = new TextBox { Text = settings.LocalServiceApiKey, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 4) };
            content.Controls.Add(_serviceKey, 1, 7);
            content.SetColumnSpan(_serviceKey, 2);

            AddLabel(content, "Запуск:", 8);
            _startMinimized = new CheckBox
            {
                Text = "Запускать свёрнутым в трей — сервис продолжит работать",
                Checked = settings.StartMinimized,
                AutoSize = true,
                Padding = new Padding(0, 4, 0, 0)
            };
            content.Controls.Add(_startMinimized, 1, 8);
            content.SetColumnSpan(_startMinimized, 2);

            var note = new Label
            {
                Text = "Сервис работает внутри этого приложения и по умолчанию доступен только на этом компьютере:\r\n" +
                       "http://127.0.0.1:8099/health\r\n\r\n" +
                       "Для доступа с других ПК выберите интерфейс «any» и разрешите порт в Windows Firewall.",
                ForeColor = UiHelpers.Muted,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Height = 72,
                Padding = new Padding(0, 10, 0, 0)
            };
            content.Controls.Add(note, 0, 9);
            content.SetColumnSpan(note, 3);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            header.Dock = DockStyle.Fill;
            content.Dock = DockStyle.Fill;
            footer.Dock = DockStyle.Fill;
            root.Controls.Add(header, 0, 0);
            root.Controls.Add(content, 0, 1);
            root.Controls.Add(footer, 0, 2);
            Controls.Add(root);

            AcceptButton = save;
            CancelButton = cancel;
            _serviceEnabled.CheckedChanged += (s, e) => UpdateEnabledState();
            UpdateEnabledState();
        }

        public AppSettings Settings => _settings;

        private Panel BuildHeader()
        {
            var header = new Panel { Height = 82, BackColor = UiHelpers.Navy };
            header.Paint += (s, e) =>
            {
                using (var brush = new LinearGradientBrush(
                           new Point(0, 0), new Point(header.Width, header.Height),
                           UiHelpers.Navy, UiHelpers.Accent))
                {
                    e.Graphics.FillRectangle(brush, header.ClientRectangle);
                }
                using (var accent = new SolidBrush(UiHelpers.AccentLight))
                {
                    e.Graphics.FillRectangle(accent, 0, header.Height - 3, header.Width, 3);
                }
            };

            var icon = new PictureBox
            {
                Image = UiHelpers.AppIcon.ToBitmap(),
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(20, 17),
                Size = new Size(48, 48),
                BackColor = Color.Transparent
            };
            var title = new Label
            {
                Text = "Настройки",
                Font = new Font("Segoe UI Semibold", 16F),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(84, 16),
                BackColor = Color.Transparent
            };
            var subtitle = new Label
            {
                Text = "Архивы, локальный сервис и автозапуск",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(200, 222, 244),
                AutoSize = true,
                Location = new Point(86, 46),
                BackColor = Color.Transparent
            };
            header.Controls.AddRange(new Control[] { icon, title, subtitle });
            return header;
        }

        private static void AddSection(TableLayoutPanel form, string text, int row)
        {
            var label = new Label
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = UiHelpers.Accent,
                AutoSize = true,
                Padding = new Padding(0, 10, 0, 6)
            };
            form.Controls.Add(label, 0, row);
            form.SetColumnSpan(label, 3);
        }

        private static void AddLabel(TableLayoutPanel form, string text, int row)
        {
            form.Controls.Add(new Label
            {
                Text = text,
                AutoSize = true,
                Padding = new Padding(0, 8, 0, 0)
            }, 0, row);
        }

        private void BrowseArchiveFolder(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Выберите папку для хранения архивов";
                dialog.SelectedPath = _archiveFolder.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _archiveFolder.Text = dialog.SelectedPath;
                }
            }
        }

        private void UpdateEnabledState()
        {
            var service = _serviceEnabled.Checked;
            _servicePort.Enabled = service;
            _serviceBind.Enabled = service;
            _serviceKey.Enabled = service;
            _startMinimized.Enabled = service;
        }

        private void ApplySettings()
        {
            _settings.ArchiveFolder = _archiveFolder.Text.Trim();
            _settings.AutoBackupBeforeSave = _autoBackup.Checked;
            _settings.LocalServiceEnabled = _serviceEnabled.Checked;
            _settings.LocalServicePort = (int)_servicePort.Value;
            _settings.LocalServiceBind = _serviceBind.SelectedItem as string ?? "localhost";
            _settings.LocalServiceApiKey = _serviceKey.Text.Trim();
            _settings.StartMinimized = _startMinimized.Checked;
            SettingsStore.Save(_settings);
        }
    }
}

