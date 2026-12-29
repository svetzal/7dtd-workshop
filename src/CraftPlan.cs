using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class CraftStation
    {
        public TileEntityWorkstation Tile;
        public string Name;
        public double Seconds;
        public int FreeSlots;
        public Func<Recipe, bool> Accepts;
        public CraftStation Copy() => (CraftStation)MemberwiseClone();
    }

    internal sealed class CraftRow
    {
        public string Name, Icon, Warning, Summary, Comparison;
        public int Count, ActualCrafts;
        public List<IngredientRow> Tree;
        public readonly List<(string Icon, string Name, long Total)> Ingredients =
            new List<(string, string, long)>();
        public readonly List<(string Name, int Count)> Assignments = new List<(string, int)>();
    }

    internal static class CraftPlan
    {
        public static bool RemoveProposal(int index, int displayedCount)
        {
            // The installed loader exposes the pending list as IReadOnlyList. Keep the
            // edit in the reloadable view and refuse stale or immutable snapshots.
            if (!(XUiC_WorkshopPlan.Jobs is IList<(Recipe Recipe, int Count, int Tier)> pending) ||
                pending.IsReadOnly || pending.Count != displayedCount || index < 0 || index >= pending.Count)
                return false;
            pending.RemoveAt(index);
            return true;
        }

        // One proposed entry costs one queue slot, regardless of its multiplier.
        public static Dictionary<CraftStation, int> Split(List<CraftStation> stations, Recipe recipe,
            int count, double seconds, Func<CraftStation, int> capacity)
        {
            var eligible = stations.Where(s => s.FreeSlots > 0 && s.Accepts(recipe)).ToList();
            var limits = eligible.Select(s => Math.Min(short.MaxValue, capacity(s))).ToArray();
            var amounts = new int[eligible.Count];
            var result = new Dictionary<CraftStation, int>();
            if (count <= 0 || limits.Sum(x => (long)x) < count) return result;
            for (int n = 0; n < count; n++)
            {
                int next = -1;
                for (int i = 0; i < eligible.Count; i++)
                {
                    if (amounts[i] >= limits[i]) continue;
                    if (next < 0 || eligible[i].Seconds < eligible[next].Seconds) next = i;
                }
                amounts[next]++;
                eligible[next].Seconds += seconds;
            }
            for (int i = 0; i < eligible.Count; i++)
            {
                if (amounts[i] == 0) continue;
                eligible[i].FreeSlots--;
                result.Add(eligible[i], amounts[i]);
            }
            return result;
        }

        public static List<CraftRow> Preview(CraftPlanner planner, List<CraftRequest> requests, IngredientTree tree)
        {
            var rows = new List<CraftRow>();
            for (int i = 0; i < requests.Count; i++)
            {
                var job = XUiC_WorkshopPlan.Jobs[i];
                var product = job.Recipe.GetOutputItemClass();
                var row = new CraftRow {
                    Name = product.GetLocalizedItemName() + (product.HasQuality ? $"  T{job.Tier}" : ""),
                    Icon = product.GetIconName(), Count = job.Count
                };
                rows.Add(row);
                var quote = planner.Choose(requests[i], out row.Warning);
                var option = quote?.Option ?? requests[i].Options.FirstOrDefault();
                if (option == null) continue;
                if (quote == null)
                {
                    row.Tree = tree.Describe(option, planner);
                    var steps = planner.Components(option, row.Tree, ref row.Warning, null, out var remaining);
                    if (steps != null)
                    {
                        foreach (var part in row.Tree.Where(r => r.Step != null))
                        {
                            string when = remaining.ContainsKey(part.Step.Original.itemValueType) ? "Later" : "First";
                            part.Action = $"{when}   /   Make {part.Need - part.Have:N0}";
                        }
                        row.ActualCrafts = job.Count;
                        row.Summary = remaining.Count > 0
                            ? $"Submit starts {steps.Count} ingredient jobs. Later steps queue after pickup."
                            : $"Submit queues {steps.Count} ingredient jobs first, then {row.Name} after pickup.";
                    }
                    continue;
                }
                foreach (var ingredient in option.Prepared.ingredients)
                {
                    var item = ingredient.itemValue.ItemClass;
                    row.Ingredients.Add((item.GetIconName(), item.GetLocalizedItemName(), (long)ingredient.count * option.Crafts));
                }
                row.ActualCrafts = option.Crafts;
                row.Summary = option.Crafts != job.Count
                    ? $"{job.Count:N0} requested  /  {option.Crafts:N0} crafts for {(long)option.Crafts * option.Prepared.count:N0} items"
                    : $"{(long)option.Crafts * option.Prepared.count:N0} items  /  {quote.Summary}";
                row.Comparison = quote.Comparison;
                foreach (var part in quote.Parts)
                    row.Assignments.Add((part.Key.Name, part.Value));
            }
            return rows;
        }
    }
}
