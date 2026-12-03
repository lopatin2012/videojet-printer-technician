using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.Core.Parsing
{
    public static class ArchiveParser
    {
        public static ArchiveDocument Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Не указан путь к архиву.", nameof(path));
            if (!File.Exists(path)) throw new FileNotFoundException("Файл архива не найден.", path);

            XDocument xml;
            try
            {
                xml = XDocument.Load(path, LoadOptions.PreserveWhitespace);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Не удалось прочитать XML архива: " + ex.Message, ex);
            }

            return BuildDocument(xml, path);
        }

        public static ArchiveDocument Parse(string xmlText, string sourceName = null)
        {
            if (string.IsNullOrWhiteSpace(xmlText)) throw new ArgumentException("Пустой XML параметров.", nameof(xmlText));
            XDocument xml;
            try
            {
                xml = XDocument.Parse(xmlText, LoadOptions.PreserveWhitespace);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Не удалось разобрать XML параметров: " + ex.Message, ex);
            }

            return BuildDocument(xml, sourceName);
        }

        private static ArchiveDocument BuildDocument(XDocument xml, string sourceName)
        {
            var rootElement = xml.Root;
            if (rootElement == null || !string.Equals(rootElement.Name.LocalName, "Params", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Это не похоже на архив параметров VideoJet: ожидался корневой элемент <Params>.");
            }

            var document = new ArchiveDocument
            {
                FilePath = sourceName,
                Xml = xml,
                Product = (string)rootElement.Attribute("product"),
                Timestamp = (string)rootElement.Attribute("datetime")
            };

            var root = new ParameterNode
            {
                Id = string.Empty,
                Path = string.Empty,
                Kind = ParameterKind.Folder,
                Element = rootElement
            };
            document.Root = root;
            document.AllNodes.Add(root);

            ParseChildren(rootElement, root, document);

            document.ArchiveName = document.FindByPath("UserInterfaces/CLARiTYConfig/Archive")?.Value;
            document.LastUpdated = document.FindByPath("UserInterfaces/CLARiTYConfig/LastUpdated")?.Value;
            document.IsDirty = false;
            return document;
        }

        public static void Save(ArchiveDocument document, string path)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (document.Xml?.Root == null) throw new InvalidOperationException("В документе нет XML-дерева.");
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Не указан путь для сохранения.", nameof(path));

            document.UpdateMetadata(Path.GetFileNameWithoutExtension(path));

            var settings = new XmlWriterSettings
            {
                Encoding = Encoding.Unicode,
                Indent = false,
                OmitXmlDeclaration = false,
                NewLineHandling = NewLineHandling.None,
                CloseOutput = true
            };

            using (var writer = XmlWriter.Create(path, settings))
            {
                document.Xml.Save(writer);
            }

            document.FilePath = path;
            document.IsDirty = false;
        }

        public static bool LooksLikeArchive(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                var info = new FileInfo(path);
                if (info.Length < 16) return false;

                using (var stream = File.OpenRead(path))
                {
                    var header = new byte[4];
                    var read = stream.Read(header, 0, header.Length);
                    if (read < 2) return false;

                    // UTF-16 LE BOM
                    if (header[0] == 0xFF && header[1] == 0xFE) return true;
                    // UTF-8 BOM
                    if (read >= 3 && header[0] == 0xEF && header[1] == 0xBB && header[2] == 0xBF) return true;
                    // "<?xml" in ASCII or UTF-16 LE without BOM
                    if (header[0] == (byte)'<' && header[1] == (byte)'?') return true;
                    if (header[0] == (byte)'<' && header[1] == 0x00) return true;
                }
            }
            catch
            {
                // ignored
            }
            return false;
        }

        private static void ParseChildren(XElement container, ParameterNode parent, ArchiveDocument document)
        {
            foreach (var element in container.Elements())
            {
                var kind = KindFromElement(element.Name.LocalName);
                var id = (string)element.Attribute("id") ?? string.Empty;

                // Пустая папка-обёртка (например, <Col id="" flags="7">) не создаёт отдельный уровень.
                if (kind == ParameterKind.Folder && string.IsNullOrEmpty(id))
                {
                    ParseChildren(element, parent, document);
                    continue;
                }

                var node = new ParameterNode
                {
                    Id = id,
                    Path = CombinePath(parent.Path, id),
                    Kind = kind,
                    Element = element,
                    Parent = parent
                };

                ReadAttributes(node, element);
                node.DisplayValue = ValueFormatter.FormatValue(node);
                node.Description = BuildDescription(node);

                parent.Children.Add(node);
                document.AllNodes.Add(node);

                if (kind == ParameterKind.Folder)
                {
                    ParseChildren(element, node, document);
                }
            }
        }

        private static void ReadAttributes(ParameterNode node, XElement element)
        {
            node.Flags = ParseInt((string)element.Attribute("flags"));
            node.Min = (string)element.Attribute("min");
            node.Max = (string)element.Attribute("max");
            node.Default = (string)element.Attribute("def");
            node.NumericType = (string)element.Attribute("numType");
            node.StateType = (string)element.Attribute("stateType");
            node.StringType = (string)element.Attribute("strType");
            node.Mask = (string)element.Attribute("mask");
            node.Interval = ParseInt((string)element.Attribute("interval"));
            node.Value = node.IsFolder ? string.Empty : element.Value;

            if (node.IsFolder)
            {
                node.IsReadOnly = true;
                node.ReadOnlyReason = "Папка";
                return;
            }

            if (node.Kind == ParameterKind.Blob || node.Kind == ParameterKind.File || node.Kind == ParameterKind.Unknown)
            {
                node.IsReadOnly = true;
                node.ReadOnlyReason = "Двоичные данные";
            }
            else if (ValueFormatter.IsEncryptedPassword(node))
            {
                node.IsReadOnly = true;
                node.ReadOnlyReason = "Зашифрованный пароль";
            }
            else if (string.Equals(node.Path, "UserInterfaces/CLARiTYConfig/Archive", StringComparison.Ordinal) ||
                     string.Equals(node.Path, "UserInterfaces/CLARiTYConfig/LastUpdated", StringComparison.Ordinal))
            {
                node.IsReadOnly = true;
                node.ReadOnlyReason = "Служебное поле";
            }
        }

        private static string BuildDescription(ParameterNode node)
        {
            if (node.IsFolder) return null;
            if (node.IsReadOnly) return node.ReadOnlyReason;

            switch (node.Kind)
            {
                case ParameterKind.Numeric:
                    var range = string.IsNullOrEmpty(node.Min) && string.IsNullOrEmpty(node.Max)
                        ? null
                        : "диапазон " + (node.Min ?? "?") + ".." + (node.Max ?? "?");
                    string values = null;
                    var stateType = ParameterValueCodec.GetStateType(node);
                    if (!string.IsNullOrEmpty(stateType))
                    {
                        if (ParameterValueCodec.IsOutputConfigType(stateType))
                        {
                            values = "события активации и деактивации";
                        }
                        else if (ParameterValueCodec.IsInputConfigType(stateType))
                        {
                            values = "назначения входов";
                        }
                        else if (ParameterValueCodec.LooksLikeBitMask(node, out var bitCount))
                        {
                            values = "битовая маска, " + bitCount + " бит";
                        }
                        else
                        {
                            values = "вариантов: " + (StateTypeCatalog.GetMaxId(stateType) + 1);
                        }
                    }
                    return string.Join("; ", new[] { values, range }.Where(s => !string.IsNullOrEmpty(s)));

                case ParameterKind.String:
                    var limits = string.IsNullOrEmpty(node.Max) ? null : "до " + node.Max + " симв.";
                    var mask = string.IsNullOrEmpty(node.Mask) ? null : "маска: " + node.Mask;
                    return string.Join("; ", new[] { limits, mask }.Where(s => !string.IsNullOrEmpty(s)));

                case ParameterKind.State:
                    var count = StateTypeCatalog.GetOptions(ParameterValueCodec.GetStateType(node) ?? node.StateType).Count;
                    var states = count > 0
                        ? "вариантов: " + count
                        : (string.IsNullOrEmpty(node.Max) ? null : "значения 0.." + node.Max);
                    return states;

                case ParameterKind.DateTime:
                    return "формат dd/MM/yyyy HH:mm:ss";

                default:
                    return null;
            }
        }

        private static ParameterKind KindFromElement(string localName)
        {
            switch (localName)
            {
                case "Col":
                    return ParameterKind.Folder;
                case "Num":
                    return ParameterKind.Numeric;
                case "Str":
                    return ParameterKind.String;
                case "Sta":
                    return ParameterKind.State;
                case "DT":
                    return ParameterKind.DateTime;
                case "BLOB":
                    return ParameterKind.Blob;
                case "File":
                case "ZippedFile":
                    return ParameterKind.File;
                case "Link":
                    return ParameterKind.Link;
                default:
                    return ParameterKind.Unknown;
            }
        }

        private static string CombinePath(string parent, string id)
        {
            if (string.IsNullOrEmpty(id)) return parent ?? string.Empty;
            if (string.IsNullOrEmpty(parent)) return id;
            return parent + "/" + id;
        }

        private static int ParseInt(string text)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
        }
    }
}

