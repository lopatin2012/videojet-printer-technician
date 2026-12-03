using System;
using System.Collections.Generic;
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
        private Label _preview;
        private ComboBox _stateCombo;
        private IParameterValueEditor _customEditor;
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
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            BuildUi();
        }

        private void BuildUi()
        {
            const int formWidth = 680;
            const int margin = 16;
            const int editorLeft = 120;
            const int editorWidth = 524;

            var pathLabel = new Label
            {
                Text = _node.Path,
                Font = new Font("Segoe UI Semibold", 9F),
                Location = new Point(margin, 14),
                Size = new Size(formWidth - margin * 2, 34),
                AutoEllipsis = true
            };

            var typeLabel = new Label
            {
                Text = _node.TypeLabel + (string.IsNullOrEmpty(_node.Description) ? string.Empty : "  •  " + _node.Description),
                ForeColor = UiHelpers.Muted,
                Location = new Point(margin, 50),
                Size = new Size(formWidth - margin * 2, 22),
                AutoEllipsis = true
            };

            var valueLabel = new Label
            {
                Text = "Значение:",
                Location = new Point(margin, 88),
                Size = new Size(100, 22)
            };

            _editor = CreateEditor();
            _customEditor = _editor as IParameterValueEditor;
            var editorHeight = _editor is IParameterValueEditor custom ? custom.PreferredHeight : _editor.Height;
            _editor.Location = new Point(editorLeft, 86);
            _editor.Size = new Size(editorWidth, editorHeight);
            _editor.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var previewTop = 86 + editorHeight + 6;
            _preview = new Label
            {
                ForeColor = UiHelpers.Muted,
                Location = new Point(editorLeft, previewTop),
                Size = new Size(editorWidth, 22),
                AutoEllipsis = true,
                Visible = _customEditor == null
            };

            var hintTop = previewTop + (_preview.Visible ? 26 : 0);
            var hint = new Label
            {
                Text = BuildHint(),
                ForeColor = UiHelpers.Muted,
                Location = new Point(margin, hintTop),
                Size = new Size(formWidth - margin * 2, 54)
            };

            if (_node.Value != null && _node.Value.Length > 100)
            {
                hint.Text += Environment.NewLine + "Полное значение: " + _node.Value.Substring(0, Math.Min(_node.Value.Length, 300));
                hint.Height = 78;
            }

            _validation = new Label
            {
                ForeColor = Color.Firebrick,
                Location = new Point(margin, hintTop + hint.Height + 6),
                Size = new Size(formWidth - margin * 2, 22)
            };

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(margin, 12, margin, 10),
                BackColor = Color.White
            };

            var reset = UiHelpers.Button("По умолчанию", (s, e) => ResetToDefault());
            reset.AutoSize = true;
            reset.Enabled = !string.IsNullOrEmpty(_node.Default) && !_node.IsReadOnly;

            var ok = UiHelpers.PrimaryButton("Сохранить", (s, e) => ApplyAndClose());
            ok.AutoSize = false;
            ok.Size = new Size(104, 34);

            var cancel = UiHelpers.Button("Отмена", null);
            cancel.AutoSize = false;
            cancel.Size = new Size(86, 34);
            cancel.DialogResult = DialogResult.Cancel;

            footer.Controls.Add(cancel);
            footer.Controls.Add(ok);
            footer.Controls.Add(reset);

            ClientSize = new Size(formWidth, _validation.Top + _validation.Height + 12 + footer.Height);
            Controls.AddRange(new Control[] { pathLabel, typeLabel, valueLabel, _editor, _preview, hint, _validation, footer });
            AcceptButton = ok;
            CancelButton = cancel;

            UpdatePreview();
        }

        private Control CreateEditor()
        {
            if (_node.IsReadOnly)
            {
                return new TextBox
                {
                    Text = _node.Kind == ParameterKind.State ? _node.DisplayValue : _node.Value,
                    ReadOnly = true,
                    BackColor = Color.FromArgb(248, 248, 248),
                    Height = 28
                };
            }

            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                {
                    var numericStateType = ParameterValueCodec.GetStateType(_node);
                    if (!string.IsNullOrEmpty(numericStateType))
                    {
                        if (ParameterValueCodec.IsOutputConfigType(numericStateType))
                        {
                            return new OutputConfigEditor(_node);
                        }
                        if (ParameterValueCodec.IsInputConfigType(numericStateType))
                        {
                            return new InputConfigEditor(_node);
                        }
                        if (ParameterValueCodec.LooksLikeBitMask(_node, out _))
                        {
                            return new BitMaskEditor(_node);
                        }
                        return CreateStateCombo(numericStateType, true);
                    }

                    var numeric = new NumericUpDown
                    {
                        DecimalPlaces = 0,
                        ThousandsSeparator = false,
                        Minimum = int.MinValue,
                        Maximum = int.MaxValue,
                        Height = 28
                    };
                    if (int.TryParse(_node.Min, out var min)) numeric.Minimum = min;
                    if (int.TryParse(_node.Max, out var max)) numeric.Maximum = max;
                    if (numeric.Minimum > numeric.Maximum) numeric.Minimum = numeric.Maximum;
                    if (_node.Interval > 0) numeric.Increment = _node.Interval;
                    if (int.TryParse(_node.Value, out var value)) numeric.Value = Math.Min(numeric.Maximum, Math.Max(numeric.Minimum, value));
                    return numeric;
                }
                case ParameterKind.State:
                    return CreateStateCombo(ParameterValueCodec.GetStateType(_node) ?? _node.StateType, true);
                case ParameterKind.DateTime:
                    return new TextBox { Text = _node.Value, MaxLength = 19, Height = 28 };
                case ParameterKind.String:
                    return new TextBox
                    {
                        Text = _node.Value,
                        Multiline = (_node.Value ?? string.Empty).Length > 100 || (_node.Value ?? string.Empty).Contains("\n"),
                        ScrollBars = ScrollBars.Vertical,
                        MaxLength = ParseMaxLength(_node.Max),
                        Height = (_node.Value ?? string.Empty).Length > 100 || (_node.Value ?? string.Empty).Contains("\n") ? 90 : 28
                    };
                default:
                    return new TextBox { Text = _node.Value, ReadOnly = true, Height = 28 };
            }
        }

        private ComboBox CreateStateCombo(string stateType, bool includeNumericRange)
        {
            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                MaxDropDownItems = 20,
                DropDownHeight = 300,
                Height = 28
            };

            int? max = null;
            if (int.TryParse(_node.Max, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxValue) && maxValue >= 0)
            {
                max = maxValue;
            }

            var catalogOptions = ValueFormatter.GetStateOptions(stateType);
            if (!max.HasValue && catalogOptions.Count == 0)
            {
                max = 1;
            }

            var options = catalogOptions
                .Where(o => !max.HasValue || o.Id <= max.Value)
                .ToList();
            var current = 0;
            int.TryParse(_node.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out current);
            if (options.All(o => o.Id != current))
            {
                options.Add(new StateOption(current, "Код " + current.ToString(CultureInfo.InvariantCulture)));
            }

            if (includeNumericRange && max.HasValue && max.Value <= 1000)
            {
                var known = new HashSet<int>(options.Select(o => o.Id));
                for (var i = 0; i <= max.Value; i++)
                {
                    if (!known.Contains(i))
                    {
                        options.Add(new StateOption(i, "Код " + i.ToString(CultureInfo.InvariantCulture)));
                    }
                }
            }

            foreach (var option in options.OrderBy(o => o.Id))
            {
                combo.Items.Add(option);
            }

            var selected = options.FirstOrDefault(o => o.Id == current);
            if (selected != null)
            {
                combo.SelectedItem = selected;
            }
            else if (combo.Items.Count > 0)
            {
                combo.SelectedIndex = 0;
            }

            _stateCombo = combo;
            combo.SelectedIndexChanged += (s, e) => UpdatePreview();
            return combo;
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
                    var numericStateType = ParameterValueCodec.GetStateType(_node);
                    if (!string.IsNullOrEmpty(numericStateType))
                    {
                        if (ParameterValueCodec.IsOutputConfigType(numericStateType))
                        {
                            return "Выберите событие активации и событие деактивации. Значение хранится как 32-битная маска: старшие 16 бит — активация, младшие 16 бит — деактивация.";
                        }
                        if (ParameterValueCodec.IsInputConfigType(numericStateType))
                        {
                            return "Значение состоит из байтов: каждый байт задаёт назначение одного входа.";
                        }
                        if (ParameterValueCodec.LooksLikeBitMask(_node, out _))
                        {
                            return "Параметр является битовой маской. Отметьте нужные биты — числовое значение будет собрано автоматически.";
                        }
                        return "Выберите значение из списка. В скобках показан числовой код.";
                    }
                    return "Введите целое число" + (string.IsNullOrEmpty(_node.Min) ? string.Empty : " от " + _node.Min) +
                           (string.IsNullOrEmpty(_node.Max) ? string.Empty : " до " + _node.Max) + ".";
                case ParameterKind.State:
                    return "Выберите значение из списка. В скобках показан числовой код.";
                case ParameterKind.DateTime:
                    return "Формат: dd/MM/yyyy HH:mm:ss. Например: 03/12/2026 08:46:54.";
                case ParameterKind.String:
                    var parts = new List<string>();
                    if (!string.IsNullOrEmpty(_node.Max)) parts.Add("максимум " + _node.Max + " символов");
                    if (!string.IsNullOrEmpty(_node.Mask)) parts.Add("маска: " + _node.Mask);
                    if (!string.IsNullOrEmpty(_node.StringType)) parts.Add("тип: " + _node.StringType);
                    return parts.Count == 0 ? "Строковое значение." : string.Join("; ", parts) + ".";
                default:
                    return string.Empty;
            }
        }

        private void UpdatePreview()
        {
            if (_preview == null || _stateCombo == null) return;
            if (_stateCombo.SelectedItem is StateOption option)
            {
                var code = option.Id.ToString(CultureInfo.InvariantCulture);
                var label = option.DisplayText;
                _preview.Text = string.Equals(label, code, StringComparison.Ordinal) ||
                                string.Equals(label, "Код " + code, StringComparison.Ordinal)
                    ? "Выбрано: код " + code
                    : "Выбрано: " + label + "  •  код " + code;
            }
            else
            {
                _preview.Text = string.Empty;
            }
        }

        private void ResetToDefault()
        {
            if (string.IsNullOrEmpty(_node.Default)) return;
            if (_customEditor != null)
            {
                _customEditor.SetValue(_node.Default);
                return;
            }

            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                    if (_editor is NumericUpDown numeric && int.TryParse(_node.Default, out var value))
                        numeric.Value = Math.Min(numeric.Maximum, Math.Max(numeric.Minimum, value));
                    break;
                case ParameterKind.State:
                    SelectStateByValue(_node.Default);
                    break;
                case ParameterKind.String:
                case ParameterKind.DateTime:
                    if (_editor is TextBox textBox) textBox.Text = _node.Default;
                    break;
            }

            UpdatePreview();
        }

        private void SelectStateByValue(string value)
        {
            if (_editor is ComboBox combo && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
            {
                foreach (var item in combo.Items)
                {
                    if (item is StateOption option && option.Id == id)
                    {
                        combo.SelectedItem = option;
                        return;
                    }
                }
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

            if (_customEditor != null)
            {
                if (!_customEditor.TryGetValue(out value, out var error))
                {
                    _validation.Text = error;
                    return;
                }
                ResultValue = value;
                DialogResult = DialogResult.OK;
                return;
            }

            switch (_node.Kind)
            {
                case ParameterKind.Numeric:
                    if (_editor is NumericUpDown numeric)
                    {
                        value = ((int)numeric.Value).ToString(CultureInfo.InvariantCulture);
                        break;
                    }
                    if (_editor is ComboBox numericCombo && numericCombo.SelectedItem is StateOption numericOption)
                    {
                        value = numericOption.Id.ToString(CultureInfo.InvariantCulture);
                        break;
                    }
                    _validation.Text = "Некорректный редактор значения.";
                    return;
                case ParameterKind.State:
                    if (!(_editor is ComboBox combo) || !(combo.SelectedItem is StateOption option))
                    {
                        _validation.Text = "Выберите значение.";
                        return;
                    }
                    value = option.Id.ToString(CultureInfo.InvariantCulture);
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
    }
}
