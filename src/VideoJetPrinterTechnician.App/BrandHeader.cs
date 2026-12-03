using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VideoJetPrinterTechnician.App
{
    public sealed class BrandHeader : Panel
    {
        private readonly Label _serviceLabel;

        public BrandHeader(string title, string subtitle, Icon icon)
        {
            Height = 68;
            Dock = DockStyle.Top;
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint, true);

            var picture = new PictureBox
            {
                Image = icon?.ToBitmap(),
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(18, 14),
                Size = new Size(38, 38),
                BackColor = Color.Transparent
            };

            var titleLabel = new Label
            {
                Text = title,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 14F),
                AutoSize = true,
                Location = new Point(68, 10),
                BackColor = Color.Transparent
            };

            var subtitleLabel = new Label
            {
                Text = subtitle,
                ForeColor = Color.FromArgb(186, 211, 238),
                Font = new Font("Segoe UI", 8.5F),
                AutoSize = true,
                Location = new Point(70, 38),
                BackColor = Color.Transparent
            };

            _serviceLabel = new Label
            {
                Text = "● Сервис остановлен",
                ForeColor = Color.FromArgb(186, 201, 218),
                Font = new Font("Segoe UI Semibold", 9F),
                AutoSize = false,
                Width = 320,
                Height = 24,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            Controls.AddRange(new Control[] { picture, titleLabel, subtitleLabel, _serviceLabel });
            Resize += (s, e) => PositionServiceLabel();
            PositionServiceLabel();
        }

        public void SetServiceState(bool running, string url)
        {
            _serviceLabel.Text = running ? "● Сервис: " + url : "● Сервис остановлен";
            _serviceLabel.ForeColor = running
                ? Color.FromArgb(118, 226, 168)
                : Color.FromArgb(186, 201, 218);
            PositionServiceLabel();
        }

        private void PositionServiceLabel()
        {
            if (_serviceLabel == null) return;
            _serviceLabel.Location = new Point(
                Math.Max(320, Width - _serviceLabel.Width - 24),
                22);
            _serviceLabel.BringToFront();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var brush = new LinearGradientBrush(
                       new Point(0, 0),
                       new Point(Width, Height),
                       Color.FromArgb(9, 31, 55),
                       Color.FromArgb(10, 104, 166)))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            using (var accent = new SolidBrush(Color.FromArgb(0, 163, 224)))
            {
                e.Graphics.FillRectangle(accent, 0, Height - 3, Width, 3);
            }
        }
    }
}

