using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.Core.Parsing
{
    public static class ArchiveWriter
    {
        public static string ToXml(ArchiveDocument document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (document.Xml?.Root == null) throw new InvalidOperationException("В документе нет XML-дерева.");
            if (!string.Equals(document.Xml.Root.Name.LocalName, "Params", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Архив должен содержать корневой элемент <Params>.");
            }

            var settings = new XmlWriterSettings
            {
                Encoding = Encoding.Unicode,
                Indent = false,
                OmitXmlDeclaration = false,
                NewLineHandling = NewLineHandling.None,
                CloseOutput = false
            };

            using (var writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                using (var xmlWriter = XmlWriter.Create(writer, settings))
                {
                    document.Xml.Save(xmlWriter);
                }
                return writer.ToString();
            }
        }
    }
}
