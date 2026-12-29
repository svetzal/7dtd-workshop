using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class CraftStation
    {
        public string Name;
        public double Seconds;
        public int FreeSlots;
        public Func<Recipe, bool> Accepts;
    }

    internal static class CraftPlan
    {
        // One proposed entry costs one queue slot, regardless of its multiplier.
        public static IEnumerable<string> Assign(List<CraftStation> stations, Recipe recipe, int count)
        {
            var eligible = stations.Where(s => s.FreeSlots > 0 && s.Accepts(recipe)).ToList();
            if (eligible.Count == 0)
            {
                yield return "No matching station with the required tool and a free queue slot";
                yield break;
            }
            var amounts = new int[eligible.Count];
            double each = recipe.craftingTime > 0 ? recipe.craftingTime : 1;
            for (int n = 0; n < count; n++)
            {
                int next = 0;
                for (int i = 1; i < eligible.Count; i++)
                    if (eligible[i].Seconds < eligible[next].Seconds) next = i;
                amounts[next]++;
                eligible[next].Seconds += each;
            }
            for (int i = 0; i < eligible.Count; i++)
            {
                if (amounts[i] == 0) continue;
                eligible[i].FreeSlots--;
                yield return $"{eligible[i].Name}    x{amounts[i]}";
            }
        }

        public static Page Preview(List<CraftStation> stations, EntityPlayerLocal player)
        {
            var page = new Page("Craft plan");
            page.Lines.Add("Preview only    /    Ingredients, output space and fuel unchecked");
            page.Lines.Add("Click the recipe header hammer to add a job. Right-click to undo the last job.");
            foreach (var job in XUiC_WorkshopPlan.Jobs)
            {
                var recipe = job.Recipe;
                string tier = job.Tier > 0 ? $"    Tier {job.Tier}" : "";
                page.Lines.Add($"{recipe.GetOutputItemClass().GetLocalizedItemName()}    x{job.Count} crafts{tier}");
                if (!recipe.IsUnlocked(player)) page.Lines.Add("     Recipe locked");
                else page.Lines.AddRange(Assign(stations, recipe, job.Count).Select(line => "     " + line));
            }
            return page;
        }
    }
}
