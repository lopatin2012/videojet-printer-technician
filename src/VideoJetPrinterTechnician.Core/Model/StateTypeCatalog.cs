using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Linq;

namespace VideoJetPrinterTechnician.Core.Model
{
    public sealed class StateOption
    {
        public int Id { get; }
        public string Text { get; }

        public StateOption(int id, string text)
        {
            Id = id;
            Text = string.IsNullOrWhiteSpace(text) ? "Код " + id.ToString(CultureInfo.InvariantCulture) : text.Trim();
        }

        public string DisplayText => Text.Length <= 120 ? Text : Text.Substring(0, 117) + "...";

        public override string ToString()
        {
            var code = Id.ToString(CultureInfo.InvariantCulture);
            if (string.Equals(Text, code, StringComparison.Ordinal) ||
                string.Equals(Text, "Код " + code, StringComparison.Ordinal))
            {
                return code;
            }
            return code + " — " + DisplayText;
        }
    }

    public sealed class StateTypeDefinition
    {
        private readonly Dictionary<int, StateOption> _byId;

        public StateTypeDefinition(string id, IEnumerable<StateOption> options)
        {
            Id = id;
            Options = options.OrderBy(o => o.Id).ToList();
            _byId = Options.ToDictionary(o => o.Id);
        }

        public string Id { get; }
        public IReadOnlyList<StateOption> Options { get; }
        public int MaxId => Options.Count == 0 ? 0 : Options.Max(o => o.Id);
        public bool HasOption(int id) => _byId.ContainsKey(id);

        public bool TryGetOption(int id, out StateOption option)
        {
            return _byId.TryGetValue(id, out option);
        }

        public string GetLabel(int id)
        {
            return _byId.TryGetValue(id, out var option) ? option.Text : null;
        }
    }

    /// <summary>
    /// Каталог вариантов значений из language-файла CLARiTY.
    /// Встроенная копия используется как база, установленный en.lang.xml (если есть) уточняет её.
    /// </summary>
    public static class StateTypeCatalog
    {
        private const string EmbeddedResourceName = "VideoJetPrinterTechnician.Core.Resources.state-types.xml";
        private static readonly object Sync = new object();
        private static Dictionary<string, StateTypeDefinition> _types;

        public static IReadOnlyList<StateOption> GetOptions(string stateType)
        {
            var definition = Find(stateType);
            return definition == null ? Array.Empty<StateOption>() : definition.Options;
        }

        public static bool TryGet(string stateType, out StateTypeDefinition definition)
        {
            definition = Find(stateType);
            return definition != null;
        }

        public static string GetLabel(string stateType, int value)
        {
            var definition = Find(stateType);
            return definition?.GetLabel(value);
        }

        public static string GetLabel(string stateType, string value)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            {
                return null;
            }
            return GetLabel(stateType, number);
        }

        public static bool HasStateType(string stateType)
        {
            return Find(stateType) != null;
        }

        public static int GetMaxId(string stateType)
        {
            return Find(stateType)?.MaxId ?? 0;
        }

        public static void Reload()
        {
            lock (Sync)
            {
                _types = null;
            }
        }

        private static StateTypeDefinition Find(string stateType)
        {
            if (string.IsNullOrWhiteSpace(stateType)) return null;
            var types = GetTypes();
            return types.TryGetValue(stateType.Trim(), out var definition) ? definition : null;
        }

        private static Dictionary<string, StateTypeDefinition> GetTypes()
        {
            var types = _types;
            if (types != null) return types;

            lock (Sync)
            {
                if (_types == null)
                {
                    _types = LoadAll();
                }
                return _types;
            }
        }

        private static Dictionary<string, StateTypeDefinition> LoadAll()
        {
            var result = new Dictionary<string, StateTypeDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (var source in EnumerateSources())
            {
                try
                {
                    if (source.Value is Stream stream)
                    {
                        using (stream)
                        {
                            LoadXml(stream, result);
                        }
                    }
                    else if (File.Exists(source.Key))
                    {
                        using (var file = File.OpenRead(source.Key))
                        {
                            LoadXml(file, result);
                        }
                    }
                }
                catch
                {
                    // Повреждённый или недоступный файл не должен ломать приложение.
                }
            }

            return result;
        }

        private static IEnumerable<KeyValuePair<string, object>> EnumerateSources()
        {
            yield return new KeyValuePair<string, object>("embedded:" + EmbeddedResourceName, OpenEmbedded());

            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            foreach (var candidate in new[]
            {
                Path.Combine(baseDirectory, "state-types.xml"),
                Path.Combine(baseDirectory, "Resources", "state-types.xml"),
                Path.Combine(baseDirectory, "en.lang.xml")
            })
            {
                if (File.Exists(candidate))
                {
                    yield return new KeyValuePair<string, object>(candidate, null);
                }
            }

            foreach (var candidate in InstalledLanguageFiles())
            {
                if (File.Exists(candidate))
                {
                    yield return new KeyValuePair<string, object>(candidate, null);
                }
            }
        }

        private static IEnumerable<string> InstalledLanguageFiles()
        {
            var roots = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            };

            foreach (var root in roots.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                yield return Path.Combine(root, "CLARICOM", "CLARiTYConfig", "en.lang.xml");
                yield return Path.Combine(root, "CLARICOM", "CLARiTYConfig", "ru.lang.xml");
            }
        }

        private static Stream OpenEmbedded()
        {
            return typeof(StateTypeCatalog).Assembly.GetManifestResourceStream(EmbeddedResourceName);
        }

        private static void LoadXml(Stream stream, Dictionary<string, StateTypeDefinition> result)
        {
            var document = XDocument.Load(stream, LoadOptions.PreserveWhitespace);
            if (document.Root == null) return;

            foreach (var typeElement in document.Descendants().Where(e => e.Name.LocalName == "StateType"))
            {
                var typeId = (string)typeElement.Attribute("id");
                if (string.IsNullOrWhiteSpace(typeId)) continue;

                var options = new List<StateOption>();
                foreach (var optionElement in typeElement.Elements().Where(e => e.Name.LocalName == "S"))
                {
                    if (!int.TryParse((string)optionElement.Attribute("id"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
                    {
                        continue;
                    }
                    var text = (string)optionElement.Attribute("t");
                    options.Add(new StateOption(id, NormalizeText(text)));
                }

                if (options.Count > 0)
                {
                    result[typeId.Trim()] = new StateTypeDefinition(typeId.Trim(), options);
                }
            }
        }

        private static string NormalizeText(string text)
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
