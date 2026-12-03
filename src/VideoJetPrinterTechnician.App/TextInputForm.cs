using System.Drawing;
using System.Windows.Forms;

namespace VideoJetPrinterTechnician.App
{
    public sealed class TextInputForm : Form
    {
        private readonly TextBox _textBox;

        public string Value => _textBox.Text.Trim();

        public TextInputForm(string title, string prompt, string initialValue = "")
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(460, 150);
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9F);

            var label = new Label
            {
                Text = prompt,
                AutoSize = false,
                Location = new Point(16, 16),
                Size = new Size(428, 22)
            };

            _textBox = new TextBox
            {
                Text = initialValue ?? string.Empty,
                Location = new Point(16, 44),
                Width = 428,
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right
            };

            var ok = UiHelpers.PrimaryButton("OK", null);
            ok.AutoSize = false;
            ok.Size = new Size(80, 30);
            ok.Location = new Point(268, 92);
            ok.DialogResult = DialogResult.OK;
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            var cancel = UiHelpers.Button("Отмена", null);
            cancel.AutoSize = false;
            cancel.Size = new Size(84, 30);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Location = new Point(360, 92);
            cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            Controls.AddRange(new Control[] { label, _textBox, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
            Shown += (s, e) => { _textBox.Focus(); _textBox.SelectAll(); };
        }
    }
}

