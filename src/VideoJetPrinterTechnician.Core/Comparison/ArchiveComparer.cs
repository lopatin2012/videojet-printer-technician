using System;
using System.Collections.Generic;
using System.Linq;
using VideoJetPrinterTechnician.Core.Model;

namespace VideoJetPrinterTechnician.Core.Comparison
{
    public enum DifferenceStatus
    {
        Added,
        Removed,
        Changed,
        Same
    }

    public sealed class ParameterDifference
    {
        public string Path { get; set; }
        public string Name { get; set; }
        public ParameterKind Kind { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string OldDisplay { get; set; }
        public string NewDisplay { get; set; }
        public DifferenceStatus Status { get; set; }

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case DifferenceStatus.Added: return "Добавлен";
                    case DifferenceStatus.Removed: return "Удалён";
                    case DifferenceStatus.Changed: return "Изменён";
                    default: return "Без изменений";
                }
            }
        }
    }

    public sealed class ComparisonResult
    {
        public List<ParameterDifference> Differences { get; } = new List<ParameterDifference>();
        public int AddedCount => Differences.Count(d => d.Status == DifferenceStatus.Added);
        public int RemovedCount => Differences.Count(d => d.Status == DifferenceStatus.Removed);
        public int ChangedCount => Differences.Count(d => d.Status == DifferenceStatus.Changed);

        public string Summary => $"Изменено: {ChangedCount}, добавлено: {AddedCount}, удалено: {RemovedCount}";
    }

    public static class ArchiveComparer
    {
        public static ComparisonResult Compare(ArchiveDocument left, ArchiveDocument right, bool includeUnchanged = false, bool includeMetadata = false)
        {
            if (left == null) throw new ArgumentNullException(nameof(left));
            if (right == null) throw new ArgumentNullException(nameof(right));

            var leftMap = BuildMap(left);
            var rightMap = BuildMap(right);
            var result = new ComparisonResult();

            var paths = new HashSet<string>(leftMap.Keys, StringComparer.Ordinal);
            paths.UnionWith(rightMap.Keys);

            foreach (var path in paths.OrderBy(p => p, StringComparer.Ordinal))
            {
                if (!includeMetadata && IsMetadataPath(path)) continue;

                leftMap.TryGetValue(path, out var leftNode);
                rightMap.TryGetValue(path, out var rightNode);

                DifferenceStatus status;
                if (leftNode == null)
                {
                    status = DifferenceStatus.Added;
                }
                else if (rightNode == null)
                {
                    status = DifferenceStatus.Removed;
                }
                else if (!string.Equals(leftNode.Value, rightNode.Value, StringComparison.Ordinal))
                {
                    status = DifferenceStatus.Changed;
                }
                else
                {
                    status = DifferenceStatus.Same;
                }

                if (status == DifferenceStatus.Same && !includeUnchanged) continue;

                var node = rightNode ?? leftNode;
                result.Differences.Add(new ParameterDifference
                {
                    Path = path,
                    Name = node?.Name,
                    Kind = node?.Kind ?? ParameterKind.Unknown,
                    OldValue = leftNode?.Value,
                    NewValue = rightNode?.Value,
                    OldDisplay = leftNode?.DisplayValue,
                    NewDisplay = rightNode?.DisplayValue,
                    Status = status
                });
            }

            return result;
        }

        private static Dictionary<string, ParameterNode> BuildMap(ArchiveDocument document)
        {
            var map = new Dictionary<string, ParameterNode>(StringComparer.Ordinal);
            foreach (var node in document.Leaves())
            {
                if (!string.IsNullOrEmpty(node.Path))
                {
                    map[node.Path] = node;
                }
            }
            return map;
        }

        private static bool IsMetadataPath(string path)
        {
            return string.Equals(path, "UserInterfaces/CLARiTYConfig/Archive", StringComparison.Ordinal) ||
                   string.Equals(path, "UserInterfaces/CLARiTYConfig/LastUpdated", StringComparison.Ordinal);
        }
    }
}

