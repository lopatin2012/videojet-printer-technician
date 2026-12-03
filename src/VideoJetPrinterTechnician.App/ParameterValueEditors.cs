using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.App
{
    internal interface IParameterValueEditor
    {
        int PreferredHeight { get; }
        bool TryGetValue(out string value, out string error);
        void SetValue(string value);
    }

    internal sealed class OutputConfigEditor : UserControl, IParameterValueEditor
    {
        private readonly string _stateType;
        private readonly ComboBox _activation;
        private readonly ComboBox _deactivation;
        private readonly CheckBox _auto;
        private readonly Label _note;
        private bool _usesLowAutoFlag;

        public OutputConfigEditor(ParameterNode node)
        {
            _stateType = ParameterValueCodec.GetStateType(node) ?? node.NumericType;
            Width = 524;
            Height = 186;
            BackColor = Color.White;

            var activationLabel = new Label
            {
                Text = "Активируется, когда:",
                Location = new Point(0, 0),
                Size = new Size(Width, 20),
                Font = new Font("Segoe UI Semibold", 9F)
            };

            _activation = CreateCombo(new Point(0, 22));

            var deactivationLabel = new Label
            {
                Text = "Деактивируется, когда:",
                Location = new Point(0, 58),
                Size = new Size(Width, 20),
                Font = new Font("Segoe UI Semibold", 9F)
            };

            _deactivation = CreateCombo(new Point(0, 80));

            _auto = new CheckBox
            {
                Text = "Автоматически деактивировать через 100 мс",
                Location = new Point(0, 118),
                Size = new Size(Width, 24),
                BackColor = Color.Transparent
            };
            _auto.CheckedChanged += (s, e) => UpdateNote();

            _note = new Label
            {
                Location = new Point(0, 148),
                Size = new Size(Width, 34),
                ForeColor = UiHelpers.Muted,
                AutoEllipsis = true
            };

            Controls.AddRange(new Control[] { activationLabel, _activation, deactivationLabel, _deactivation, _auto, _note });
            SetValue(node.Value);
        }

        public int PreferredHeight => 186;

        public bool TryGetValue(out string value, out string error)
        {
            value = null;
            error = null;
            if (!(_activation.SelectedItem is StateOption activation) || !(_deactivation.SelectedItem is StateOption deactivation))
            {
                error = "Выберите событие активации и деактивации.";
                return false;
            }

            value = ParameterValueCodec.EncodeOutputConfig(
                activation.Id,
                deactivation.Id,
                _auto.Checked,
                _usesLowAutoFlag);
            return true;
        }

        public void SetValue(string value)
        {
            if (!ParameterValueCodec.TryDecodeOutputConfig(value, out var decoded))
            {
                decoded = new OutputConfigValue { Raw = 0, ActivationId = 0, DeactivationId = 0 };
            }

            _usesLowAutoFlag = decoded.UsesLowAutoFlag;
            FillCombo(_activation, decoded.ActivationId);
            FillCombo(_deactivation, decoded.DeactivationId);
            _auto.Checked = decoded.AutoDeactivate;
            UpdateNote();
        }

        private ComboBox CreateCombo(Point location)
        {
            return new ComboBox
            {
                Location = location,
                Size = new Size(Width, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                MaxDropDownItems = 18,
                DropDownHeight = 280,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
        }

        private void FillCombo(ComboBox combo, int selectedId)
        {
            combo.BeginUpdate();
            try
            {
                combo.Items.Clear();
                var options = ValueFormatter.GetStateOptions(_stateType).ToList();
                if (options.All(o => o.Id != selectedId))
                {
                    options.Add(new StateOption(selectedId, "Код " + selectedId.ToString(CultureInfo.InvariantCulture)));
                    options = options.OrderBy(o => o.Id).ToList();
                }
                foreach (var option in options)
                {
                    combo.Items.Add(option);
                }
                combo.SelectedItem = options.FirstOrDefault(o => o.Id == selectedId);
            }
            finally
            {
                combo.EndUpdate();
            }
        }

        private void UpdateNote()
        {
            if (!TryGetValue(out var value, out _)) return;
            var decoded = ParameterValueCodec.FormatOutputConfig(_stateType, value);
            var raw = value;
            _note.Text = string.IsNullOrEmpty(decoded)
                ? "Значение: " + raw
                : "Результат: " + decoded + "   (" + raw + ")";
        }
    }

    internal sealed class InputConfigEditor : UserControl, IParameterValueEditor
    {
        private readonly string _stateType;
        private readonly string _max;
        private readonly List<ComboBox> _inputs = new List<ComboBox>();
        private readonly List<Label> _labels = new List<Label>();
        private readonly Label _note;

        public InputConfigEditor(ParameterNode node)
        {
            _stateType = ParameterValueCodec.GetStateType(node) ?? node.NumericType;
            _max = node.Max;
            Width = 524;
            BackColor = Color.White;

            var header = new Label
            {
                Text = "Для каждого входа выберите назначение:",
                Location = new Point(0, 0),
                Size = new Size(Width, 20),
                Font = new Font("Segoe UI Semibold", 9F)
            };
            Controls.Add(header);

            SetValue(node.Value);
            _note = new Label
            {
                Location = new Point(0, PreferredHeight - 22),
                Size = new Size(Width, 22),
                ForeColor = UiHelpers.Muted,
                AutoEllipsis = true
            };
            Controls.Add(_note);
            UpdateNote();
        }

        public int PreferredHeight => 30 + Math.Max(1, _inputs.Count) * 30 + 28;

        public bool TryGetValue(out string value, out string error)
        {
            value = null;
            error = null;
            var bytes = new List<byte>();
            foreach (var combo in _inputs)
            {
                if (!(combo.SelectedItem is StateOption option))
                {
                    error = "Выберите значение для каждого входа.";
                    return false;
                }
                if (option.Id < 0 || option.Id > 255)
                {
                    error = "Код входа должен быть в диапазоне 0..255.";
                    return false;
                }
                bytes.Add((byte)option.Id);
            }
            value = ParameterValueCodec.EncodeInputConfig(bytes);
            return true;
        }

        public void SetValue(string value)
        {
            if (!ParameterValueCodec.TryDecodeInputConfig(value, _max, out var decoded))
            {
                decoded = new InputConfigValue { ByteCount = 1, Values = new byte[1] };
            }

            foreach (var combo in _inputs)
            {
                Controls.Remove(combo);
                combo.Dispose();
            }
            foreach (var label in _labels)
            {
                Controls.Remove(label);
                label.Dispose();
            }
            _inputs.Clear();
            _labels.Clear();

            for (var i = 0; i < decoded.Values.Length; i++)
            {
                var label = new Label
                {
                    Text = decoded.Values.Length == 1 ? "Вход:" : "Вход " + (i + 1).ToString(CultureInfo.InvariantCulture) + ":",
                    Location = new Point(0, 28 + i * 30),
                    Size = new Size(80, 22)
                };
                _labels.Add(label);

                var combo = new ComboBox
                {
                    Location = new Point(84, 25 + i * 30),
                    Size = new Size(Width - 84, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    MaxDropDownItems = 18,
                    DropDownHeight = 280,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                FillCombo(combo, decoded.Values[i]);
                _inputs.Add(combo);
                Controls.Add(label);
                Controls.Add(combo);
                combo.SelectedIndexChanged += (s, e) => UpdateNote();
            }

            if (_note != null)
            {
                _note.Top = PreferredHeight - 22;
            }
            UpdateNote();
        }

        private void FillCombo(ComboBox combo, int selectedId)
        {
            combo.BeginUpdate();
            try
            {
                combo.Items.Clear();
                var options = ValueFormatter.GetStateOptions(_stateType).ToList();
                if (options.All(o => o.Id != selectedId))
                {
                    options.Add(new StateOption(selectedId, "Код " + selectedId.ToString(CultureInfo.InvariantCulture)));
                    options = options.OrderBy(o => o.Id).ToList();
                }
                foreach (var option in options)
                {
                    combo.Items.Add(option);
                }
                combo.SelectedItem = options.FirstOrDefault(o => o.Id == selectedId);
            }
            finally
            {
                combo.EndUpdate();
            }
        }

        private void UpdateNote()
        {
            if (_note == null || !TryGetValue(out var value, out _)) return;
            var decoded = ParameterValueCodec.FormatInputConfig(_stateType, _max, value);
            _note.Text = string.IsNullOrEmpty(decoded)
                ? "Значение: " + value
                : "Результат: " + decoded + "   (" + value + ")";
        }
    }

    internal sealed class BitMaskEditor : UserControl, IParameterValueEditor
    {
        private readonly CheckedListBox _list;
        private readonly int _bitCount;

        public BitMaskEditor(ParameterNode node)
        {
            Width = 524;
            Height = 210;
            BackColor = Color.White;
            _bitCount = 1;
            if (ParameterValueCodec.LooksLikeBitMask(node, out var bitCount))
            {
                _bitCount = bitCount;
            }

            var header = new Label
            {
                Text = "Отметьте установленные биты:",
                Location = new Point(0, 0),
                Size = new Size(Width, 20),
                Font = new Font("Segoe UI Semibold", 9F)
            };
            Controls.Add(header);

            _list = new CheckedListBox
            {
                Location = new Point(0, 24),
                Size = new Size(Width, 182),
                CheckOnClick = true,
                IntegralHeight = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            for (var i = 0; i < _bitCount; i++)
            {
                var label = ValueFormatter.GetStateLabel(ParameterValueCodec.GetStateType(node) ?? node.NumericType, i.ToString(CultureInfo.InvariantCulture));
                _list.Items.Add(new BitItem(i, "Бит " + i.ToString(CultureInfo.InvariantCulture) +
                    (string.IsNullOrEmpty(label) ? string.Empty : " — " + label)));
            }
            Controls.Add(_list);
            SetValue(node.Value);
        }

        public int PreferredHeight => 210;

        public bool TryGetValue(out string value, out string error)
        {
            value = null;
            error = null;
            uint raw = 0;
            foreach (var item in _list.CheckedItems)
            {
                if (item is BitItem bit)
                {
                    raw |= 1u << bit.Index;
                }
            }
            value = raw.ToString(CultureInfo.InvariantCulture);
            return true;
        }

        public void SetValue(string value)
        {
            uint.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var raw);
            for (var i = 0; i < _list.Items.Count; i++)
            {
                var bit = (BitItem)_list.Items[i];
                _list.SetItemChecked(i, (raw & (1u << bit.Index)) != 0);
            }
        }

        private sealed class BitItem
        {
            public int Index { get; }
            public string Text { get; }
            public BitItem(int index, string text) { Index = index; Text = text; }
            public override string ToString() => Text;
        }
    }
}
