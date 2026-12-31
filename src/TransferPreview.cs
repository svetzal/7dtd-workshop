using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal enum TransferGroup { Moving, Attention, Keeping }

    internal sealed class TransferPreview
    {
        internal sealed class Row
        {
            public TransferGroup Group;
            public InventoryLine Line;
            public bool Expanded;
            public int Count;
            public string Title(bool receipt)
            {
                string title = Group == TransferGroup.Moving ? (receipt ? "Moved" : "Moving") :
                    Group == TransferGroup.Attention ? "Needs attention" : "Keeping";
                return (Expanded ? "-   " : "+   ") + title + $"   ({Count})";
            }
        }

        public readonly List<Row> Rows = new List<Row>();
        readonly HashSet<TransferGroup> hidden = new HashSet<TransferGroup> { TransferGroup.Keeping };

        public void Reset()
        {
            hidden.Clear();
            hidden.Add(TransferGroup.Keeping);
        }

        public void Toggle(TransferGroup group, List<InventoryLine> lines)
        {
            if (!hidden.Remove(group)) hidden.Add(group);
            Refresh(lines);
        }

        public void Refresh(List<InventoryLine> lines)
        {
            Rows.Clear();
            foreach (var group in lines.GroupBy(line => line.Kept ? TransferGroup.Keeping :
                line.Note != null || line.Missing > 0 ? TransferGroup.Attention : TransferGroup.Moving).OrderBy(g => g.Key))
            {
                bool expanded = !hidden.Contains(group.Key);
                Rows.Add(new Row { Group = group.Key, Count = group.Count(), Expanded = expanded });
                if (expanded)
                    foreach (var line in group) Rows.Add(new Row { Group = group.Key, Line = line });
            }
        }
    }
}
