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

        public static Page Preview(List<CraftStation> stations, EntityPlayerLocal player)
        {
            var page = new Page("Craft plan");
            page.Lines.Add("Keep / box applies to ingredients and fuel. Click to change it for this plan.");
            page.Lines.Add("Click the recipe header hammer to add a job. Right-click to undo the last job.");
            foreach (var job in XUiC_WorkshopPlan.Jobs)
            {
                var recipe = job.Recipe;
                string tier = job.Tier > 0 ? $"    Tier {job.Tier}" : "";
                page.Lines.Add($"{recipe.GetOutputItemClass().GetLocalizedItemName()}    x{job.Count} crafts{tier}");
                if (!recipe.IsUnlocked(player)) page.Lines.Add("     Recipe locked");
                else
                {
                    var ui = LocalPlayerUI.GetUIForPlayer(player).xui;
                    var split = Split(stations, recipe, job.Count, XUiM_Recipes.GetRecipeCraftTime(ui, recipe),
                        s => Survey.OutputCapacity(s.Tile, recipe, XUiM_Recipes.GetRecipeCraftOutputCount(ui, recipe)));
                    if (split.Count == 0) page.Lines.Add("     No matching station with tools, queue and output space");
                    foreach (var part in split) page.Lines.Add($"     {part.Key.Name}    x{part.Value}");
                }
            }
            return page;
        }
    }
}
