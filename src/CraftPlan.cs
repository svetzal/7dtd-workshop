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
    }

    internal sealed class CraftRow
    {
        public string Name, Icon, Warning;
        public int Count;
        public readonly List<(string Icon, string Name, long Total)> Ingredients =
            new List<(string, string, long)>();
        public readonly List<(string Name, int Count)> Assignments = new List<(string, int)>();
    }

    internal static class CraftPlan
    {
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

        public static List<CraftRow> Preview(List<CraftStation> stations, EntityPlayerLocal player)
        {
            var rows = new List<CraftRow>();
            var spent = new Dictionary<(CraftStation, int), int>();
            foreach (var job in XUiC_WorkshopPlan.Jobs)
            {
                var recipe = job.Recipe;
                var product = recipe.GetOutputItemClass();
                var row = new CraftRow {
                    Name = product.GetLocalizedItemName() + (product.HasQuality ? $"  T{job.Tier}" : ""),
                    Icon = product.GetIconName(), Count = job.Count
                };
                rows.Add(row);
                if (!recipe.IsUnlocked(player)) { row.Warning = "Recipe locked"; continue; }
                var prepared = Survey.Prepare(recipe, player, job.Tier);
                if (prepared == null) { row.Warning = "Check recipe costs"; continue; }
                foreach (var ingredient in prepared.ingredients)
                {
                    var item = ingredient.itemValue.ItemClass;
                    row.Ingredients.Add((item.GetIconName(), item.GetLocalizedItemName(), (long)ingredient.count * job.Count));
                }
                int Limit(CraftStation s)
                {
                    int room = Survey.OutputCapacity(s.Tile, prepared, prepared.count);
                    if (!recipe.materialBasedRecipe) return room;
                    return Math.Min(room, Survey.SmeltedCapacity(s.Tile, prepared, type =>
                        spent.TryGetValue((s, type), out var used) ? used : 0));
                }
                var split = Split(stations, recipe, job.Count, prepared.craftingTime, Limit);
                if (split.Count == 0) row.Warning = recipe.materialBasedRecipe
                    ? "Check smelted units, tools and forge space" : "Check station, tools and queue space";
                foreach (var part in split)
                {
                    row.Assignments.Add((part.Key.Name, part.Value));
                    if (!recipe.materialBasedRecipe) continue;
                    foreach (var item in prepared.ingredients)
                    {
                        var key = (part.Key, item.itemValue.type);
                        spent.TryGetValue(key, out int previous);
                        spent[key] = previous + item.count * part.Value;
                    }
                }
            }
            return rows;
        }
    }
}
