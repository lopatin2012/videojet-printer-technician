using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using VideoJetPrinterTechnician.Core.Comparison;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.Core.Export
{
    public static class ArchiveExporter
    {
        public static void ExportCsv(ArchiveDocument document, string path)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            var sb = new StringBuilder();
            sb.AppendLine("Path;Name;Type;Value;DisplayValue;Min;Max;Default;StateType;NumericType;StringType;Flags;ReadOnly");

            foreach (var node in document.Leaves().OrderBy(n => n.Path, StringComparer.Ordinal))
            {
                sb.AppendLine(string.Join(";", new[]
                {
                    Csv(node.Path),
                    Csv(node.Name),
                    Csv(node.Kind.ToString()),
                    Csv(node.Value),
                    Csv(node.DisplayValue),
                    Csv(node.Min),
                    Csv(node.Max),
                    Csv(node.Default),
                    Csv(node.StateType),
                    Csv(node.NumericType),
                    Csv(node.StringType),
                    Csv(node.Flags.ToString(CultureInfo.InvariantCulture)),
                    Csv(node.IsReadOnly ? "да" : "нет")
                }));
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public static void ExportDifferencesCsv(ComparisonResult result, string path)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            var sb = new StringBuilder();
            sb.AppendLine("Status;Path;Name;Type;OldValue;NewValue;OldDisplay;NewDisplay");

            foreach (var difference in result.Differences)
            {
                sb.AppendLine(string.Join(";", new[]
                {
                    Csv(difference.StatusText),
                    Csv(difference.Path),
                    Csv(difference.Name),
                    Csv(difference.Kind.ToString()),
                    Csv(difference.OldValue),
                    Csv(difference.NewValue),
                    Csv(difference.OldDisplay),
                    Csv(difference.NewDisplay)
                }));
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        public static void ExportJson(ArchiveDocument document, string path)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            var sb = new StringBuilder();
            sb.AppendLine("[");
            var nodes = document.Leaves().OrderBy(n => n.Path, StringComparer.Ordinal).ToList();
            for (var i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                sb.Append("  {");
                sb.Append("\"path\":").Append(Json(n.Path)).Append(",");
                sb.Append("\"name\":").Append(Json(n.Name)).Append(",");
                sb.Append("\"kind\":").Append(Json(n.Kind.ToString())).Append(",");
                sb.Append("\"value\":").Append(Json(n.Value)).Append(",");
                sb.Append("\"displayValue\":").Append(Json(n.DisplayValue)).Append(",");
                sb.Append("\"min\":").Append(Json(n.Min)).Append(",");
                sb.Append("\"max\":").Append(Json(n.Max)).Append(",");
                sb.Append("\"default\":").Append(Json(n.Default)).Append(",");
                sb.Append("\"stateType\":").Append(Json(n.StateType)).Append(",");
                sb.Append("\"numericType\":").Append(Json(n.NumericType)).Append(",");
                sb.Append("\"stringType\":").Append(Json(n.StringType)).Append(",");
                sb.Append("\"flags\":").Append(n.Flags.ToString(CultureInfo.InvariantCulture)).Append(",");
                sb.Append("\"readOnly\":").Append(n.IsReadOnly ? "true" : "false");
                sb.Append("}");
                if (i < nodes.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("]");

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string Csv(string value)
        {
            value = value ?? string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string Json(string value)
        {
            if (value == null) return "null";
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (var c in value)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}

