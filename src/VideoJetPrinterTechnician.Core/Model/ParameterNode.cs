using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace VideoJetPrinterTechnician.Core.Model
{
    public sealed class ParameterNode
    {
        public string Id { get; set; }
        public string Path { get; set; }
        public string Name => string.IsNullOrEmpty(Id) ? "(root)" : Id;
        public ParameterKind Kind { get; set; }
        public string Value { get; set; }
        public string Min { get; set; }
        public string Max { get; set; }
        public string Default { get; set; }
        public int Flags { get; set; }
        public string NumericType { get; set; }
        public string StateType { get; set; }
        public string StringType { get; set; }
        public string Mask { get; set; }
        public int Interval { get; set; }
        public bool IsReadOnly { get; set; }
        public string ReadOnlyReason { get; set; }
        public string DisplayValue { get; set; }
        public string Description { get; set; }
        public ParameterNode Parent { get; set; }
        public List<ParameterNode> Children { get; } = new List<ParameterNode>();
        public XElement Element { get; set; }

        public bool IsFolder => Kind == ParameterKind.Folder;
        public bool HasChildren => Children.Count > 0;
        public int Level
        {
            get
            {
                var level = 0;
                var p = Parent;
                while (p != null)
                {
                    level++;
                    p = p.Parent;
                }
                return level;
            }
        }

        public string TypeLabel
        {
            get
            {
                switch (Kind)
                {
                    case ParameterKind.Numeric:
                        if (!string.IsNullOrEmpty(NumericType)) return NumericType;
                        return string.IsNullOrEmpty(StateType) ? "Число" : StateType;
                    case ParameterKind.String:
                        return string.IsNullOrEmpty(StringType) ? "Строка" : StringType;
                    case ParameterKind.State:
                        if (!string.IsNullOrEmpty(StateType)) return StateType;
                        return string.IsNullOrEmpty(NumericType) ? "Состояние" : NumericType;
                    case ParameterKind.DateTime:
                        return "Дата/время";
                    case ParameterKind.Blob:
                        return "BLOB";
                    case ParameterKind.File:
                        return "Файл";
                    case ParameterKind.Link:
                        return "Ссылка";
                    case ParameterKind.Folder:
                        return "Папка";
                    default:
                        return "Параметр";
                }
            }
        }

        public ParameterNode GetChild(string id)
        {
            return Children.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.Ordinal));
        }

        public IEnumerable<ParameterNode> Descendants()
        {
            foreach (var child in Children)
            {
                yield return child;
                foreach (var descendant in child.Descendants())
                {
                    yield return descendant;
                }
            }
        }

        public IEnumerable<ParameterNode> Leaves()
        {
            return Descendants().Where(n => !n.IsFolder);
        }

        public void SetValue(string value)
        {
            Value = value ?? string.Empty;
            if (Element != null)
            {
                var cdata = Element.Nodes().OfType<XCData>().FirstOrDefault();
                if (cdata != null)
                {
                    cdata.Value = Value;
                }
                else
                {
                    Element.Value = Value;
                }
            }
            DisplayValue = ValueFormatter.FormatValue(this);
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Path) ? Name : Path;
        }
    }
}

