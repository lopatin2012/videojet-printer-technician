using System;
using System.Collections.Generic;
using System.Globalization;

namespace VideoJetPrinterTechnician.Core.Model
{
    public sealed class OutputConfigValue
    {
        public uint Raw { get; set; }
        public int ActivationId { get; set; }
        public int DeactivationId { get; set; }
        public bool AutoDeactivate { get; set; }
        public bool UsesLowAutoFlag { get; set; }
    }

    public sealed class InputConfigValue
    {
        public uint Raw { get; set; }
        public int ByteCount { get; set; }
        public byte[] Values { get; set; }
    }

    /// <summary>
    /// Кодирование/декодирование составных числовых параметров, которые в CLARiTY
    /// выглядят как наборы событий или входов.
    /// </summary>
    public static class ParameterValueCodec
    {
        public const uint AutoDeactivateFlag = 0x80000000u;
        public const uint AutoDeactivateLowFlag = 0x00008000u;

        public static bool IsOutputConfigType(string numericType)
        {
            return !string.IsNullOrEmpty(numericType) &&
                   numericType.StartsWith("NumOutputConfig", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsInputConfigType(string numericType)
        {
            return !string.IsNullOrEmpty(numericType) &&
                   numericType.StartsWith("NumInputConfig", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetStateType(ParameterNode node)
        {
            if (node == null) return null;
            if (!string.IsNullOrEmpty(node.NumericType) && StateTypeCatalog.HasStateType(node.NumericType))
            {
                return node.NumericType;
            }
            if (!string.IsNullOrEmpty(node.StateType) && StateTypeCatalog.HasStateType(node.StateType))
            {
                return node.StateType;
            }
            return null;
        }

        public static bool TryParse(string text, out uint value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (uint.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) return true;
            if (long.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var signed))
            {
                value = unchecked((uint)signed);
                return true;
            }
            return false;
        }

        public static bool TryDecodeOutputConfig(string text, out OutputConfigValue result)
        {
            result = null;
            if (!TryParse(text, out var raw)) return false;

            result = new OutputConfigValue
            {
                Raw = raw,
                ActivationId = (int)((raw >> 16) & 0x7FFFu),
                DeactivationId = (int)(raw & 0x7FFFu),
                AutoDeactivate = (raw & AutoDeactivateFlag) != 0 || (raw & AutoDeactivateLowFlag) != 0,
                UsesLowAutoFlag = (raw & AutoDeactivateFlag) == 0 && (raw & AutoDeactivateLowFlag) != 0
            };
            return true;
        }

        public static string EncodeOutputConfig(int activationId, int deactivationId, bool autoDeactivate, bool useLowAutoFlag)
        {
            var raw = ((uint)(activationId & 0x7FFF) << 16) | (uint)(deactivationId & 0x7FFF);
            if (autoDeactivate)
            {
                raw |= useLowAutoFlag ? AutoDeactivateLowFlag : AutoDeactivateFlag;
            }
            return raw.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryDecodeInputConfig(string text, string max, out InputConfigValue result)
        {
            result = null;
            if (!TryParse(text, out var raw)) return false;

            var byteCount = GetInputByteCount(raw, max);
            var values = new byte[byteCount];
            for (var i = 0; i < byteCount; i++)
            {
                values[i] = (byte)((raw >> (8 * i)) & 0xFF);
            }

            result = new InputConfigValue { Raw = raw, ByteCount = byteCount, Values = values };
            return true;
        }

        public static int GetInputByteCount(uint raw, string max)
        {
            var highest = raw;
            if (uint.TryParse(max, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxValue) && maxValue > highest)
            {
                highest = maxValue;
            }

            var bits = 0;
            while (highest > 0)
            {
                bits++;
                highest >>= 1;
            }

            var bytes = (bits + 7) / 8;
            if (bytes < 1) bytes = 1;
            if (bytes > 8) bytes = 8;
            return bytes;
        }

        public static string EncodeInputConfig(IEnumerable<byte> values)
        {
            uint raw = 0;
            var index = 0;
            foreach (var value in values)
            {
                if (index >= 8) break;
                raw |= (uint)value << (8 * index);
                index++;
            }
            return raw.ToString(CultureInfo.InvariantCulture);
        }

        public static string FormatOutputConfig(ParameterNode node, string text)
        {
            return FormatOutputConfig(GetStateType(node), text);
        }

        public static string FormatOutputConfig(string stateType, string text)
        {
            if (!TryDecodeOutputConfig(text, out var value)) return null;
            var activation = GetStateLabel(stateType, value.ActivationId);
            var deactivation = GetStateLabel(stateType, value.DeactivationId);
            var result = activation + " → " + deactivation;
            if (value.AutoDeactivate)
            {
                result += " · автоотключение 100 мс";
            }
            return result;
        }

        public static string FormatInputConfig(ParameterNode node, string text)
        {
            return FormatInputConfig(GetStateType(node), node?.Max, text);
        }

        public static string FormatInputConfig(string stateType, string max, string text)
        {
            if (!TryDecodeInputConfig(text, max, out var value)) return null;
            var parts = new List<string>();
            for (var i = 0; i < value.Values.Length; i++)
            {
                var code = value.Values[i];
                if (code == 0 && value.Values.Length > 1) continue;
                var label = GetStateLabel(stateType, code);
                parts.Add(value.Values.Length == 1 ? label : "Вход " + (i + 1).ToString(CultureInfo.InvariantCulture) + ": " + label);
            }
            if (parts.Count == 0) return "Все входы: Not Used";
            return string.Join("; ", parts);
        }

        public static string FormatStateNumeric(ParameterNode node, string text)
        {
            var stateType = GetStateType(node);
            if (node == null || node.Kind != ParameterKind.Numeric || string.IsNullOrEmpty(stateType)) return null;

            if (IsOutputConfigType(stateType))
            {
                var output = FormatOutputConfig(stateType, text);
                if (output != null) return output;
            }

            if (IsInputConfigType(stateType))
            {
                var input = FormatInputConfig(stateType, node.Max, text);
                if (input != null) return input;
            }

            if (TryParse(text, out var raw))
            {
                var label = GetStateLabel(stateType, (int)(raw & 0x7FFFFFFF));
                if (!string.IsNullOrEmpty(label)) return label;
            }

            return null;
        }

        public static string GetStateLabel(string stateType, int value)
        {
            var label = StateTypeCatalog.GetLabel(stateType, value);
            return string.IsNullOrEmpty(label) ? "Код " + value.ToString(CultureInfo.InvariantCulture) : label;
        }

        public static bool LooksLikeBitMask(ParameterNode node, out int bitCount)
        {
            bitCount = 0;
            var stateType = GetStateType(node);
            if (node == null || node.Kind != ParameterKind.Numeric || string.IsNullOrEmpty(stateType)) return false;
            if (IsOutputConfigType(stateType) || IsInputConfigType(stateType)) return false;
            if (!StateTypeCatalog.TryGet(stateType, out var definition)) return false;
            if (definition.Options.Count < 2) return false;
            if (!uint.TryParse(node.Max, NumberStyles.Integer, CultureInfo.InvariantCulture, out var max) || max == 0) return false;

            var bits = 0;
            var value = max;
            while (value > 0)
            {
                bits++;
                value >>= 1;
            }
            if (bits < 2 || bits > 32) return false;
            if (bits < 32 && max != ((1u << bits) - 1)) return false;
            if (bits == 32 && max != uint.MaxValue) return false;

            // Если максимальное значение совпадает с последним кодом состояния,
            // это обычный перечислимый список, а не битовая маска.
            if (definition.MaxId == max) return false;
            if (definition.MaxId > max) return false;

            bitCount = bits;
            return true;
        }
    }
}
