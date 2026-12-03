using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace VideoJetPrinterTechnician.Core.Model
{
    public sealed class ArchiveDocument
    {
        public string FilePath { get; set; }
        public string FileName => string.IsNullOrEmpty(FilePath) ? "(без имени)" : Path.GetFileName(FilePath);
        public string Product { get; set; }
        public string Timestamp { get; set; }
        public string ArchiveName { get; set; }
        public string LastUpdated { get; set; }
        public XDocument Xml { get; set; }
        public ParameterNode Root { get; set; }
        public List<ParameterNode> AllNodes { get; } = new List<ParameterNode>();
        public bool IsDirty { get; set; }

        public IEnumerable<ParameterNode> Leaves()
        {
            return AllNodes.Where(n => !n.IsFolder);
        }

        public ParameterNode FindByPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return Root;
            return AllNodes.FirstOrDefault(n => string.Equals(n.Path, path, StringComparison.Ordinal));
        }

        public void UpdateMetadata(string archiveName)
        {
            if (Xml?.Root == null) return;

            var now = DateTime.Now;
            var stamp = now.ToString("ddMMMyy HH:mm:ssfff", System.Globalization.CultureInfo.InvariantCulture)
                .Replace("Jan", "jan").Replace("Feb", "feb").Replace("Mar", "mar").Replace("Apr", "apr")
                .Replace("May", "may").Replace("Jun", "jun").Replace("Jul", "jul").Replace("Aug", "aug")
                .Replace("Sep", "sep").Replace("Oct", "oct").Replace("Nov", "nov").Replace("Dec", "dec");
            Xml.Root.SetAttributeValue("datetime", stamp);

            var archiveNode = FindByPath("UserInterfaces/CLARiTYConfig/Archive");
            var updatedNode = FindByPath("UserInterfaces/CLARiTYConfig/LastUpdated");
            var displayName = string.IsNullOrEmpty(archiveName) ? FileName : archiveName;
            ArchiveName = displayName;
            LastUpdated = now.ToString("dd/MM/yyyy HH:mm:ss");
            archiveNode?.SetValue(displayName);
            updatedNode?.SetValue(LastUpdated);
            Timestamp = stamp;
        }

        public override string ToString()
        {
            return FileName;
        }
    }
}

