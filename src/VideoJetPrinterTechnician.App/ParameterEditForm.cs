using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.App
{
    public sealed class ParameterEditForm : Form
    {
        private readonly ParameterNode _node;
        private Control _editor;
        private Label _validation;
        private string _originalValue;

        public string ResultValue { get; private set; }

        public ParameterEditForm(ParameterNode node)
        {
            _node = node ?? throw new ArgumentNullException(nameof(node));
            _originalValue = node.Value ?? string.Empty;
            ResultValue = _originalValue;

            Text = "Изменить параметр";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(620, 300);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            BuildUi();
        }

        private void BuildUi()
        {
            var pathLabel = new Label
            {
                Text = _node.Path,
                Font = new Font("Segoe UI Semibold", 9F),
                Location = new Point(16, 14),
                Size = new Size(588, 34),
                AutoEllipsis = true
            };

            var typeLabel = new Label
            {
                Text = _node.TypeLabel + (string.IsNullOrEmpty(_node.Description) ? string.Empty : "  •  " + _node.Description),
                ForeColor = UiHelpers.Muted,
                Location = new Point(16, 50),
                Size = new Size(588, 22),
                AutoEllipsis = true
            };

            var valueLabel = new Label
            {
                Text = "Значение:",
                Location = new Point(16, 88),
                Size = new Size(100, 22)
            };

            _editor = CreateEditor();
            _editor.Location = new Point(120, 86);
            _editor.Size = new Size(484, _editor is TextBox textBox && textBox.Multiline ? 90 : 28);
            _editor.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var hint = new Label
            {
                Text = BuildHint(),
                ForeColor = UiHelpers.Muted,
                Location = new Point(16, 126),
                Size = new Size(588, 44)
            };

            if (_node.Value != null && _node.Value.Length > 100)
            {
                hint.Text += Environment.NewLine + "Полное значение: " + _node.Value.Substring(0, Math.Min(_node.Value.Length, 400));
                hint.Height = 70;
            }

            _validation = new Label
            {
                ForeColor = Color.Firebrick,
                Location = new Point(16, 196),
                Size = new Size(588, 22)
            };

            var reset = UiHelpers.Button("По умолчанию", (s, e) => ResetToDefault());
            reset.Location = new Point(16, 232);
            reset.Enabled = !string.IsNullOrEmpty(_node.Default) && !_node.IsReadOnly;

            var ok = UiHelpers.PrimaryButton("Сохранить", (s, e) => ApplyAndClose());
            ok.AutoSize = false;
            ok.Size = new Size(104, 32);
            ok.Location = new Point(408, 230);
            ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            var cancel = UiHelpers.Button("Отмена", null);
            cancel.AutoSize = false;
            cancel.Size = new Size(86, 32);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Location = new Point(518, 230);
            cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            Controls.AddRange(new Control[] { pathLabel, typeLabel, valueLabel, _editor, hint, _validation, reset, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }

        private Control CreateEditor()
        {
            if (_node.IsReadOnly)
            {
                return new TextBox
                {
                    Text = _node.Kind == ParameterKind.State ? _node.DisplayValue : _node.Value,
                    ReadOnly = true,
                    BackColor = Color.FromArgb(248, 248, 248)
                };
            }

            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                {
                    var numeric = new NumericUpDown
                    {
                        DecimalPlaces = 0,
                        ThousandsSeparator = false,
                        Minimum = int.MinValue,
                        Maximum = int.MaxValue
                    };
                    if (int.TryParse(_node.Min, out var min)) numeric.Minimum = min;
                    if (int.TryParse(_node.Max, out var max)) numeric.Maximum = max;
                    if (numeric.Minimum > numeric.Maximum) numeric.Minimum = numeric.Maximum;
                    if (_node.Interval > 0) numeric.Increment = _node.Interval;
                    if (int.TryParse(_node.Value, out var value)) numeric.Value = Math.Min(numeric.Maximum, Math.Max(numeric.Minimum, value));
                    return numeric;
                }
                case ParameterKind.State:
                {
                    var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                    var maximum = 1;
                    int.TryParse(_node.Max, out maximum);
                    if (maximum < 0) maximum = 0;
                    for (var i = 0; i <= maximum; i++)
                    {
                        var label = ValueFormatter.GetStateLabel(_node.StateType, i.ToString(CultureInfo.InvariantCulture));
                        combo.Items.Add(new StateItem(i, label == null ? i.ToString(CultureInfo.InvariantCulture) : i + " — " + label));
                    }
                    var selected = 0;
                    int.TryParse(_node.Value, out selected);
                    if (selected < 0) selected = 0;
                    if (selected >= combo.Items.Count && combo.Items.Count > 0) selected = combo.Items.Count - 1;
                    if (combo.Items.Count > 0) combo.SelectedIndex = selected;
                    return combo;
                }
                case ParameterKind.DateTime:
                    return new TextBox { Text = _node.Value, MaxLength = 19 };
                case ParameterKind.String:
                    return new TextBox
                    {
                        Text = _node.Value,
                        Multiline = (_node.Value ?? string.Empty).Length > 100 || (_node.Value ?? string.Empty).Contains("\n"),
                        ScrollBars = ScrollBars.Vertical,
                        MaxLength = ParseMaxLength(_node.Max)
                    };
                default:
                    return new TextBox { Text = _node.Value, ReadOnly = true };
            }
        }

        private static int ParseMaxLength(string max)
        {
            if (int.TryParse(max, out var value) && value > 0 && value < 100000) return value;
            return 32767;
        }

        private string BuildHint()
        {
            if (_node.IsReadOnly) return "Это поле защищено от изменения: " + (_node.ReadOnlyReason ?? "служебные данные") + ".";
            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                    return "Введите целое число" + (string.IsNullOrEmpty(_node.Min) ? string.Empty : " от " + _node.Min) +
                           (string.IsNullOrEmpty(_node.Max) ? string.Empty : " до " + _node.Max) + ".";
                case ParameterKind.State:
                    return "Выберите значение из списка. В скобках показан числовой код.";
                case ParameterKind.DateTime:
                    return "Формат: dd/MM/yyyy HH:mm:ss. Например: 03/12/2026 08:46:54.";
                case ParameterKind.String:
                    var parts = new System.Collections.Generic.List<string>();
                    if (!string.IsNullOrEmpty(_node.Max)) parts.Add("максимум " + _node.Max + " символов");
                    if (!string.IsNullOrEmpty(_node.Mask)) parts.Add("маска: " + _node.Mask);
                    if (!string.IsNullOrEmpty(_node.StringType)) parts.Add("тип: " + _node.StringType);
                    return parts.Count == 0 ? "Строковое значение." : string.Join("; ", parts) + ".";
                default:
                    return string.Empty;
            }
        }

        private void ResetToDefault()
        {
            if (string.IsNullOrEmpty(_node.Default)) return;
            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                    if (_editor is NumericUpDown numeric && int.TryParse(_node.Default, out var value))
                        numeric.Value = Math.Min(numeric.Maximum, Math.Max(numeric.Minimum, value));
                    break;
                case ParameterKind.State:
                    if (_editor is ComboBox combo && int.TryParse(_node.Default, out var state) && state >= 0 && state < combo.Items.Count)
                        combo.SelectedIndex = state;
                    break;
                case ParameterKind.String:
                case ParameterKind.DateTime:
                    if (_editor is TextBox textBox) textBox.Text = _node.Default;
                    break;
            }
        }

        private void ApplyAndClose()
        {
            _validation.Text = string.Empty;
            string value;

            if (_node.IsReadOnly)
            {
                DialogResult = DialogResult.Cancel;
                return;
            }

            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                    if (!(_editor is NumericUpDown numeric))
                    {
                        _validation.Text = "Некорректный редактор значения.";
                        return;
                    }
                    value = ((int)numeric.Value).ToString(CultureInfo.InvariantCulture);
                    break;
                case ParameterKind.State:
                    if (!(_editor is ComboBox combo) || combo.SelectedItem == null)
                    {
                        _validation.Text = "Выберите значение.";
                        return;
                    }
                    value = ((StateItem)combo.SelectedItem).Value.ToString(CultureInfo.InvariantCulture);
                    break;
                case ParameterKind.DateTime:
                    if (!(_editor is TextBox dateBox) || !ValueFormatter.TryParseDateTime(dateBox.Text, out var date))
                    {
                        _validation.Text = "Введите дату в формате dd/MM/yyyy HH:mm:ss.";
                        return;
                    }
                    value = ValueFormatter.FormatDateTime(date);
                    break;
                case ParameterKind.String:
                    if (!(_editor is TextBox textBox))
                    {
                        _validation.Text = "Некорректный редактор значения.";
                        return;
                    }
                    value = textBox.Text ?? string.Empty;
                    if (textBox.MaxLength > 0 && value.Length > textBox.MaxLength)
                    {
                        _validation.Text = "Слишком длинное значение.";
                        return;
                    }
                    if (string.Equals(_node.StringType, "IPAddress", StringComparison.OrdinalIgnoreCase) &&
                        !IPAddress.TryParse(value, out _))
                    {
                        _validation.Text = "Введите корректный IP-адрес.";
                        return;
                    }
                    if (!string.IsNullOrEmpty(_node.Mask) && _node.Mask == "0-9" && value.Length > 0 &&
                        !Regex.IsMatch(value, @"^[0-9]+$"))
                    {
                        _validation.Text = "Допустимы только цифры.";
                        return;
                    }
                    break;
                default:
                    _validation.Text = "Этот тип параметра нельзя изменить.";
                    return;
            }

            ResultValue = value;
            DialogResult = DialogResult.OK;
        }

        private sealed class StateItem
        {
            public int Value { get; }
            public string Text { get; }
            public StateItem(int value, string text) { Value = value; Text = text; }
            public override string ToString() => Text;
        }
    }
}

