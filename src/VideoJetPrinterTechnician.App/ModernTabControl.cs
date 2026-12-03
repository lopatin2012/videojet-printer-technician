using System;
using System.Drawing;
using System.Windows.Forms;

namespace VideoJetPrinterTechnician.App
{
    public sealed class ModernTabControl : TabControl
    {
        private static readonly Font SelectedFont = new Font("Segoe UI Semibold", 9F);
        private static readonly Font NormalFont = new Font("Segoe UI", 9F);

        public int TabWidth { get; set; } = 110;

        public ModernTabControl()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DrawMode = TabDrawMode.OwnerDrawFixed;
            SizeMode = TabSizeMode.Fixed;
            Appearance = TabAppearance.FlatButtons;
            ItemSize = new Size(TabWidth, 36);
            Font = NormalFont;
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            ApplyTabWidth();
        }

        public void ApplyTabWidth()
        {
            ItemSize = new Size(TabWidth, 36);
            Update();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= TabPages.Count) return;
            var page = TabPages[e.Index];
            var rect = GetTabRect(e.Index);
            var selected = SelectedIndex == e.Index;

            using (var back = new SolidBrush(selected ? Color.White : UiHelpers.Background))
            {
                e.Graphics.FillRectangle(back, rect);
            }

            if (selected)
            {
                using (var accent = new SolidBrush(UiHelpers.Accent))
                {
                    e.Graphics.FillRectangle(accent, rect.Left + 8, rect.Bottom - 3, rect.Width - 16, 3);
                }
            }

            var textRect = new Rectangle(rect.Left + 10, rect.Top + 5, rect.Width - 20, rect.Height - 8);
            TextRenderer.DrawText(
                e.Graphics,
                page.Text,
                selected ? SelectedFont : NormalFont,
                textRect,
                selected ? UiHelpers.Accent : UiHelpers.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }
    }
}

