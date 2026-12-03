using System;
using System.Drawing;
using System.Windows.Forms;

namespace VideoJetPrinterTechnician.App
{
    internal static class UiHelpers
    {
        public const string AppTitle = "VideoJet Printer Technician";

        public static readonly Color Navy = Color.FromArgb(9, 31, 55);
        public static readonly Color NavyLight = Color.FromArgb(11, 42, 74);
        public static readonly Color Accent = Color.FromArgb(10, 110, 180);
        public static readonly Color AccentDark = Color.FromArgb(8, 86, 145);
        public static readonly Color AccentLight = Color.FromArgb(0, 163, 224);
        public static readonly Color Background = Color.FromArgb(244, 247, 251);
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = Color.FromArgb(218, 228, 238);
        public static readonly Color Text = Color.FromArgb(31, 45, 61);
        public static readonly Color Muted = Color.FromArgb(107, 124, 147);
        public static readonly Color Success = Color.FromArgb(30, 158, 106);
        public static readonly Color Danger = Color.FromArgb(192, 57, 43);

        private static Icon _appIcon;

        public static Icon AppIcon
        {
            get
            {
                if (_appIcon != null) return _appIcon;
                try
                {
                    _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
                }
                catch
                {
                    _appIcon = SystemIcons.Application;
                }
                return _appIcon;
            }
        }

        public static Label Header(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = Accent,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 4)
            };
        }

        public static RoundedButton Button(string text, EventHandler onClick)
        {
            var button = new RoundedButton
            {
                Text = text,
                AutoSize = true,
                MinimumSize = new Size(82, 30),
                Padding = new Padding(10, 3, 10, 3),
                Margin = new Padding(0, 0, 6, 6),
                FillColor = Surface,
                HoverColor = Color.FromArgb(234, 242, 250),
                PressedColor = Color.FromArgb(220, 235, 250),
                BorderColor = Border,
                TextColor = Text
            };
            if (onClick != null) button.Click += onClick;
            return button;
        }

        public static RoundedButton PrimaryButton(string text, EventHandler onClick)
        {
            var button = new RoundedButton
            {
                Text = text,
                AutoSize = true,
                MinimumSize = new Size(96, 32),
                Padding = new Padding(12, 4, 12, 4),
                Margin = new Padding(0, 0, 6, 6),
                FillColor = Accent,
                HoverColor = AccentDark,
                PressedColor = Color.FromArgb(7, 70, 120),
                BorderColor = Accent,
                TextColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9F)
            };
            if (onClick != null) button.Click += onClick;
            return button;
        }

        public static ToolStripButton ToolButton(string text, EventHandler onClick)
        {
            var button = new ToolStripButton(text)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                AutoSize = true,
                Padding = new Padding(8, 3, 8, 3),
                Margin = new Padding(2, 0, 2, 0)
            };
            if (onClick != null) button.Click += onClick;
            return button;
        }

        public static void ApplyToolStripRenderer(ToolStrip strip)
        {
            if (strip == null) return;
            strip.Renderer = new ToolStripProfessionalRenderer(new AppColorTable());
            strip.BackColor = Color.White;
        }

        public static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Surface,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(230, 237, 245),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                RowTemplate = { Height = 26 }
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(234, 242, 250);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(45, 65, 85);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
            grid.ColumnHeadersHeight = 34;
            grid.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 238, 251);
            grid.DefaultCellStyle.SelectionForeColor = Text;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 253);
            grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
            return grid;
        }

        public static DataGridViewTextBoxColumn Column(string name, string header, int width = 100, bool fill = false)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (fill)
            {
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.MinimumWidth = 80;
            }
            return column;
        }

        public static void ShowError(IWin32Window owner, string message, Exception ex = null)
        {
            var text = message;
            if (ex != null) text += Environment.NewLine + Environment.NewLine + ex.Message;
            MessageBox.Show(owner, text, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void ShowInfo(IWin32Window owner, string message)
        {
            MessageBox.Show(owner, message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static bool Confirm(IWin32Window owner, string message)
        {
            return MessageBox.Show(owner, message, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private sealed class AppColorTable : ProfessionalColorTable
        {
            public override Color ToolStripGradientBegin => Color.White;
            public override Color ToolStripGradientMiddle => Color.White;
            public override Color ToolStripGradientEnd => Color.White;
            public override Color ToolStripBorder => Border;
            public override Color MenuStripGradientBegin => Color.White;
            public override Color MenuStripGradientEnd => Color.White;
            public override Color MenuItemSelected => Color.FromArgb(234, 242, 250);
            public override Color MenuItemSelectedGradientBegin => Color.FromArgb(234, 242, 250);
            public override Color MenuItemSelectedGradientEnd => Color.FromArgb(234, 242, 250);
            public override Color MenuItemBorder => Color.FromArgb(210, 228, 244);
            public override Color ButtonSelectedHighlight => Color.FromArgb(234, 242, 250);
            public override Color ButtonSelectedGradientBegin => Color.FromArgb(234, 242, 250);
            public override Color ButtonSelectedGradientMiddle => Color.FromArgb(234, 242, 250);
            public override Color ButtonSelectedGradientEnd => Color.FromArgb(234, 242, 250);
            public override Color ButtonPressedHighlight => Color.FromArgb(220, 235, 250);
            public override Color ButtonPressedGradientBegin => Color.FromArgb(220, 235, 250);
            public override Color ButtonPressedGradientMiddle => Color.FromArgb(220, 235, 250);
            public override Color ButtonPressedGradientEnd => Color.FromArgb(220, 235, 250);
            public override Color SeparatorDark => Border;
            public override Color SeparatorLight => Color.White;
        }
    }
}

