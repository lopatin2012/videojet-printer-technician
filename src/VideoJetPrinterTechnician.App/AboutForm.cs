using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace VideoJetPrinterTechnician.App
{
    public sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = "О программе";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(620, 470);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            Icon = UiHelpers.AppIcon;

            var header = new Panel { Dock = DockStyle.Top, Height = 118, BackColor = UiHelpers.Navy };
            header.Paint += (s, e) =>
            {
                using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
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

            var iconBox = new PictureBox
            {
                Image = UiHelpers.AppIcon.ToBitmap(),
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(24, 24),
                Size = new Size(64, 64),
                BackColor = Color.Transparent
            };

            var title = new Label
            {
                Text = UiHelpers.AppTitle,
                Font = new Font("Segoe UI Semibold", 18F),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(104, 24),
                BackColor = Color.Transparent
            };

            var version = new Label
            {
                Text = "Версия " + (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0"),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(190, 214, 238),
                AutoSize = true,
                Location = new Point(108, 62),
                BackColor = Color.Transparent
            };

            var subtitle = new Label
            {
                Text = "Параметры, резервное копирование и восстановление принтеров VideoJet",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(210, 228, 245),
                AutoSize = true,
                Location = new Point(108, 84),
                BackColor = Color.Transparent
            };

            header.Controls.AddRange(new Control[] { iconBox, title, version, subtitle });

            var body = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28, 20, 28, 16),
                BackColor = Color.White
            };

            var description = new Label
            {
                Text = "Утилита для быстрой работы с параметрами принтеров VideoJet: просмотр, поиск, " +
                       "редактирование, сравнение конфигураций и резервное копирование.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = UiHelpers.Text,
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 54
            };

            var features = new Label
            {
                Text = "•  Снятие полного конфига по IP/порту (ZBC2)\r\n" +
                       "•  Резервные копии и история изменений\r\n" +
                       "•  Сравнение двух конфигураций\r\n" +
                       "•  Подготовка USB-архива для восстановления\r\n" +
                       "•  Встроенный HTTP-сервис для автоматизации",
                Font = new Font("Segoe UI", 9F),
                ForeColor = UiHelpers.Text,
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 130,
                Padding = new Padding(0, 8, 0, 0)
            };

            var note = new Label
            {
                Text = "Не является официальным продуктом VideoJet. Перед восстановлением параметров " +
                       "убедитесь, что выбран правильный архив.",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = UiHelpers.Muted,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 8, 0, 0)
            };

            body.Controls.Add(note);
            body.Controls.Add(features);
            body.Controls.Add(description);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 62, BackColor = Color.FromArgb(248, 250, 253) };
            var close = UiHelpers.PrimaryButton("Закрыть", (s, e) => Close());
            close.Location = new Point(ClientSize.Width - 130, 15);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            footer.Controls.Add(close);

            Controls.Add(body);
            Controls.Add(footer);
            Controls.Add(header);
            AcceptButton = close as Button;
            CancelButton = close as Button;
        }
    }
}

