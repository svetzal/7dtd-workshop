using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class BoxChoice
    {
        public readonly int Index;
        public readonly string Key;
        readonly string name, coordinates;
        public string Label { get; private set; }

        public BoxChoice(int index, string key, string name, string coordinates)
        {
            Index = index;
            Key = key;
            this.name = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
            this.coordinates = coordinates;
        }

        // Sort only the picker. Storage routing still uses the original survey order.
        public static BoxChoice[] Sorted(IEnumerable<BoxChoice> boxes)
        {
            var sorted = boxes.OrderBy(b => b.name == null).ThenBy(b => b.name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(b => b.Key, StringComparer.Ordinal).ToArray();
            foreach (var group in sorted.GroupBy(b => b.name ?? "Box", StringComparer.OrdinalIgnoreCase))
            {
                bool duplicate = group.Count() > 1;
                foreach (var box in group)
                    box.Label = box.name == null || duplicate ? $"{box.name ?? "Box"} ({box.coordinates})" : box.name;
            }
            return sorted;
        }

        public static string Preference(string save, string site) => $"Workshop.StorageBox/{save}/{site}";
        public static int Restore(BoxChoice[] boxes, string key) => Math.Max(0, Array.FindIndex(boxes, b => b.Key == key));
    }

    internal sealed class InventoryPicker
    {
        public int Columns => Labels.Length <= 6 ? 2 : 3;
        public int Rows => Labels.Length > 18 ? 8 : 6;
        public int PageSize => Columns * Rows;
        public readonly string Title;
        public string Hint { get; set; }
        public readonly string[] Labels;
        public readonly int Selected;
        readonly Action<int> select;
        public Action<string> Create { get; set; }
        public Func<string, bool> CanCreate { get; set; }
        public int Page { get; private set; }
        public string Search { get; private set; } = "";
        public int[] Matches { get; private set; }
        public int Pages => Math.Max(1, (Matches.Length + PageSize - 1) / PageSize);

        public InventoryPicker(string title, IEnumerable<string> labels, int selected, Action<int> select)
        {
            Title = title;
            Labels = labels.ToArray();
            Selected = selected;
            this.select = select;
            Filter("");
        }

        public static InventoryPicker Cargo(bool restock, IEnumerable<string> vehicles, int selectedVehicle,
            bool withBackpack, Action<int, bool> select)
        {
            var choices = new List<(string Label, int Vehicle, bool Both)> { ("Backpack", -1, false) };
            int index = 0;
            foreach (string name in vehicles)
            {
                choices.Add((name, index, false));
                if (!restock) choices.Add(("Backpack + " + name, index, true));
                index++;
            }
            int current = choices.FindIndex(c => c.Vehicle == selectedVehicle && c.Both == withBackpack);
            return new InventoryPicker(restock ? "Restock into" : "Stash from", choices.Select(c => c.Label),
                current, i => select(choices[i].Vehicle, choices[i].Both));
        }

        public void Filter(string search)
        {
            Search = search;
            string term = search.Trim();
            Matches = Enumerable.Range(0, Labels.Length)
                .Where(i => Labels[i].IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            Page = term.Length == 0 && Selected >= 0 ? Selected / PageSize : 0;
        }

        public void Turn(int step) => Page = Math.Max(0, Math.Min(Pages - 1, Page + step));

        public void Step(int direction)
        {
            int start = Selected < 0 ? (direction > 0 ? -1 : 0) : Selected;
            select((start + direction + Labels.Length) % Labels.Length);
        }

        public void Choose(int cell) => select(Matches[Page * PageSize + cell]);
    }
}
