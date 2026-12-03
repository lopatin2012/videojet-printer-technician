using System;
using System.Collections.Generic;
using System.Globalization;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.Core.Model
{
    public static class ValueFormatter
    {
        private static readonly System.Collections.Generic.Dictionary<string, string> StateLabels =
            new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NoYes|0", "Нет" },
                { "NoYes|1", "Да" },
                { "DisabledEnabled|0", "Отключено" },
                { "DisabledEnabled|1", "Включено" },
                { "OffOn|0", "Выкл." },
                { "OffOn|1", "Вкл." },
                { "PasswordSystem|0", "Отключена" },
                { "PasswordSystem|1", "Простая" },
                { "PasswordSystem|2", "Расширенная" },
                { "MeasurementUnits|0", "Метрические" },
                { "MeasurementUnits|1", "Дюймовые" },
                { "PrintOrientation|0", "Прямая" },
                { "PrintOrientation|1", "Обратная" },
                { "RibbonColour|0", "Чёрная" },
                { "RibbonColour|1", "Белая" },
                { "RibbonColour|2", "Другой" }
            };

        public static string FormatValue(ParameterNode node)
        {
            if (node == null) return string.Empty;
            if (node.Kind == ParameterKind.Folder) return string.Empty;

            var raw = node.Value ?? string.Empty;
            if (IsEncryptedPassword(node))
            {
                return "••••••••";
            }
            if (node.Kind == ParameterKind.State)
            {
                var label = GetStateLabel(ParameterValueCodec.GetStateType(node) ?? node.StateType, raw);
                if (!string.IsNullOrEmpty(label))
                {
                    return label + " (" + raw + ")";
                }
            }
            if (node.Kind == ParameterKind.Numeric)
            {
                var decoded = ParameterValueCodec.FormatStateNumeric(node, raw);
                if (!string.IsNullOrEmpty(decoded))
                {
                    return decoded + " (" + raw + ")";
                }
            }
            if (node.Kind == ParameterKind.String && raw.Length == 0)
            {
                return "(пусто)";
            }
            if (raw.Length > 120)
            {
                return raw.Substring(0, 117) + "...";
            }
            return raw;
        }

        public static string GetStateLabel(string stateType, string value)
        {
            var key = (stateType ?? string.Empty) + "|" + (value ?? string.Empty);
            if (StateLabels.TryGetValue(key, out var label)) return label;
            return StateTypeCatalog.GetLabel(stateType, value);
        }

        public static IReadOnlyList<StateOption> GetStateOptions(string stateType)
        {
            var result = new System.Collections.Generic.List<StateOption>();
            foreach (var option in StateTypeCatalog.GetOptions(stateType))
            {
                var label = GetStateLabel(stateType, option.Id.ToString(CultureInfo.InvariantCulture));
                result.Add(new StateOption(option.Id, label ?? option.Text));
            }
            return result;
        }

        public static bool IsEncryptedPassword(ParameterNode node)
        {
            if (node == null) return false;
            var path = node.Path ?? string.Empty;
            if (path.IndexOf("/Passwords/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.EndsWith("/Password", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith("/AdminPassword", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }

        public static string FormatDateTime(DateTime value)
        {
            return value.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
        }

        public static bool TryParseDateTime(string text, out DateTime value)
        {
            return DateTime.TryParseExact(
                (text ?? string.Empty).Trim(),
                new[] { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy H:mm:ss", "dd/MM/yyyy HH:mm", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out value);
        }
    }
}

