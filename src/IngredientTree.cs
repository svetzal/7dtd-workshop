using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class IngredientRow
    {
        public string Name, Icon, Action;
        public long Have, Need;
        public int Depth;
        public bool Blocked;
        public RecipeOption Step;
    }

    // Describe shortages without changing inventories or station queues.
    internal sealed class IngredientTree
    {
        readonly Dictionary<int, List<Recipe>> recipes = new Dictionary<int, List<Recipe>>();
        readonly Func<Recipe, Recipe> prepare;
        readonly Func<Recipe, string> restriction;

        public IngredientTree(List<Recipe> requested, IEnumerable<Recipe> catalog,
            Func<Recipe, Recipe> prepare, Func<Recipe, string> restriction)
        {
            this.prepare = prepare;
            this.restriction = restriction;
            var byProduct = catalog.Where(r => r != null && r.ingredients?.Count > 0 && !r.IsScrap &&
                !r.wildcardCampfireCategory && !r.wildcardForgeCategory && !r.isQuest && !r.isChallenge)
                .ToLookup(r => r.itemValueType);
            // Include component recipes in the same station and stock survey as the parent.
            var seen = new HashSet<Recipe>(requested);
            for (int i = 0; i < requested.Count; i++)
            {
                if (requested[i].materialBasedRecipe) continue;
                foreach (var ingredient in requested[i].ingredients)
                {
                    int type = ingredient.itemValue.type;
                    if (recipes.ContainsKey(type)) continue;
                    var options = recipes[type] = byProduct[type].ToList();
                    foreach (var option in options)
                        if (seen.Add(option)) requested.Add(option);
                }
            }
        }

        public List<IngredientRow> Describe(RecipeOption root, CraftPlanner planner)
        {
            var rows = new List<IngredientRow>();
            var path = new HashSet<int>();
            var stock = new Dictionary<(int, bool), long>();
            void Visit(Recipe original, Recipe prepared, long crafts, int depth)
            {
                path.Add(original.itemValueType);
                foreach (var ingredient in prepared.ingredients)
                {
                    var item = ingredient.itemValue.ItemClass;
                    int type = ingredient.itemValue.type;
                    var key = (type, original.materialBasedRecipe);
                    if (!stock.TryGetValue(key, out long have))
                        have = planner.Available(original, ingredient);
                    if (ingredient.count <= 0) continue;
                    if (crafts > long.MaxValue / ingredient.count)
                    {
                        rows.Add(new IngredientRow { Name = item.GetLocalizedItemName(), Icon = item.GetIconName(),
                            Depth = depth, Have = have, Action = "Quantity too large", Blocked = true, Need = -1 });
                        continue;
                    }
                    long need = crafts * ingredient.count;
                    long missing = Math.Max(0, need - have);
                    stock[key] = Math.Max(0, have - need);
                    var row = new IngredientRow { Name = item.GetLocalizedItemName(), Icon = item.GetIconName(),
                        Depth = depth, Have = have, Need = need, Action = "In stock" };
                    rows.Add(row);
                    if (missing == 0) continue;
                    row.Blocked = true;
                    row.Action = original.materialBasedRecipe ? $"Smelt {missing:N0} units" : $"Short {missing:N0}";
                    if (original.materialBasedRecipe || !recipes.TryGetValue(type, out var choices) || choices.Count == 0) continue;
                    if (path.Contains(type)) { row.Action = "Recipe cycle"; continue; }
                    if (depth >= 10 || rows.Count >= 200) { row.Action = "Preview limit"; continue; }

                    // Prefer an unlocked route whose immediate ingredients are already available.
                    var options = choices.Select(r => (Original: r, Prepared: prepare(r), Error: restriction(r)))
                        .Where(o => o.Prepared?.count > 0 && o.Prepared.ingredients.Count > 0 &&
                            o.Prepared.ingredients.All(p => p.count > 0))
                        .Select(o => (o.Original, o.Prepared, o.Error, Crafts: 1 + (missing - 1) / o.Prepared.count));
                    var best = options.OrderBy(o => o.Error != null)
                        .ThenBy(o => o.Prepared.ingredients.Any(part =>
                        {
                            if (!stock.TryGetValue((part.itemValue.type, o.Original.materialBasedRecipe), out long left))
                                left = planner.Available(o.Original, part);
                            return left / part.count < o.Crafts;
                        }))
                        .ThenBy(o => Settings.Preference == RecipePreference.Fastest ?
                            o.Prepared.craftingTime * (double)o.Crafts :
                            o.Prepared.ingredients.Sum(p => (double)p.count) * o.Crafts)
                        .FirstOrDefault();
                    if (best.Original == null) continue;
                    row.Blocked = best.Error != null;
                    row.Action = best.Error ?? $"Make {missing:N0}";
                    if (depth == 0 && !row.Blocked && best.Crafts <= short.MaxValue &&
                        !best.Original.materialBasedRecipe && string.IsNullOrEmpty(best.Original.craftingArea) &&
                        best.Prepared.craftingTime >= 0 && !best.Prepared.GetOutputItemClass().HasQuality)
                        row.Step = new RecipeOption(best.Original, best.Prepared, (int)best.Crafts);
                    Visit(best.Original, best.Prepared, best.Crafts, depth + 1);
                    stock[key] += (best.Prepared.count - missing % best.Prepared.count) % best.Prepared.count;
                }
                path.Remove(original.itemValueType);
            }
            Visit(root.Original, root.Prepared, root.Crafts, 0);
            return rows;
        }
    }
}
