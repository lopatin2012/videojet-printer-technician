using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace VideoJetPrinterTechnician.Core.Model
{
    /// <summary>
    /// Необязательный каталог названий и пояснений параметров из language-файла CLARiTY.
    /// Если CLARiTYConfig не установлена, приложение использует понятные имена,
    /// собранные из идентификаторов, и встроенные описания групп.
    /// </summary>
    public static class ParameterTextCatalog
    {
        private static readonly object Sync = new object();
        private static Dictionary<string, string> _texts;

        public static string GetText(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var texts = GetTexts();
            return texts.TryGetValue(id.Trim(), out var text) ? text : null;
        }

        public static string GetDescription(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var texts = GetTexts();
            var key = id.Trim();
            foreach (var suffix in new[] { "/Text", "/Detail", "/Help" })
            {
                if (texts.TryGetValue(key + suffix, out var text) && !string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
            return null;
        }

        public static void Reload()
        {
            lock (Sync)
            {
                _texts = null;
            }
        }

        private static Dictionary<string, string> GetTexts()
        {
            var texts = _texts;
            if (texts != null) return texts;

            lock (Sync)
            {
                if (_texts == null)
                {
                    _texts = Load();
                }
                return _texts;
            }
        }

        private static Dictionary<string, string> Load()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in EnumerateFiles())
            {
                try
                {
                    var document = XDocument.Load(file, LoadOptions.PreserveWhitespace);
                    foreach (var element in document.Descendants().Where(e => e.Name.LocalName == "T"))
                    {
                        var id = (string)element.Attribute("id");
                        var text = (string)element.Attribute("t");
                        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text)) continue;
                        result[id.Trim()] = Normalize(text);
                    }
                }
                catch
                {
                    // Повреждённый language-файл не должен мешать работе с архивом.
                }
            }
            return result;
        }

        private static IEnumerable<string> EnumerateFiles()
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            foreach (var candidate in new[]
            {
                Path.Combine(baseDirectory, "en.lang.xml"),
                Path.Combine(baseDirectory, "ru.lang.xml")
            })
            {
                if (File.Exists(candidate)) yield return candidate;
            }

            var roots = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            };

            foreach (var root in roots.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                foreach (var language in new[] { "en.lang.xml", "ru.lang.xml" })
                {
                    var candidate = Path.Combine(root, "CLARICOM", "CLARiTYConfig", language);
                    if (File.Exists(candidate)) yield return candidate;
                }
            }
        }

        private static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            var builder = new StringBuilder(text.Length);
            var previousSpace = false;
            foreach (var ch in text)
            {
                if (char.IsWhiteSpace(ch))
                {
                    if (!previousSpace) builder.Append(' ');
                    previousSpace = true;
                }
                else
                {
                    builder.Append(ch);
                    previousSpace = false;
                }
            }
            return builder.ToString().Trim();
        }
    }
}
