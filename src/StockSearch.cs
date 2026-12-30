using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    // One row per item type per physical box, even inside overlapping base radii.
    internal sealed class StockSearch
    {
        public static IEnumerable<WorkshopBase> Areas(UnityEngine.Vector3 player, bool remote) =>
            Bases.Locations.Where(site => InventorySurvey.InReach(player, site, remote)).OrderBy(site => site == Bases.Nearby);

        internal sealed class Row
        {
            public string Name, Item, Box;
            public List<string> Sites;
            public long Count, Locked, Total;
        }

        readonly Dictionary<string, List<string>> locations = new Dictionary<string, List<string>>();
        readonly List<Row> rows = new List<Row>();
        public int Boxes => locations.Count;

        public void Add(string site, string key, string box, ItemStackGrid grid, Func<string, string> label)
        {
            if (locations.TryGetValue(key, out var sites))
            {
                if (!sites.Contains(site)) sites.Add(site);
                return;
            }
            locations[key] = sites = new List<string> { site };
            var contents = new Dictionary<string, Row>();
            for (int i = 0; i < grid.Length; i++)
            {
                var stack = grid[i];
                if (stack == null || stack.IsEmpty()) continue;
                string name = stack.itemValue.ItemClass.GetItemName();
                if (!contents.TryGetValue(name, out var row))
                {
                    row = new Row { Name = name, Item = label(name), Box = box, Sites = sites };
                    contents.Add(name, row);
                    rows.Add(row);
                }
                row.Count += stack.count;
                if (grid.IsSlotLocked(i)) row.Locked += stack.count;
            }
        }

        public List<Row> Find(string query, Func<string, bool> include)
        {
            var words = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var results = new List<Row>();
            foreach (var group in rows.GroupBy(r => r.Name).Where(g => include(g.Key))
                .OrderBy(g => g.First().Item, StringComparer.CurrentCultureIgnoreCase))
            {
                var hits = group.Where(r => words.All(word =>
                    r.Item.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    r.Box.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                    r.Sites.Any(site => site.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0)))
                    .OrderBy(r => r.Sites[0]).ThenBy(r => r.Box).ToList();
                long total = hits.Sum(r => r.Count);
                foreach (var hit in hits) hit.Total = total;
                results.AddRange(hits);
            }
            return results;
        }
    }
}
