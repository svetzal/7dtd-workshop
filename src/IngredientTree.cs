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
        public ItemStack Ingredient;
        public bool Blocked, WaitForStation, Shortage;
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
            int explored = 0;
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
                        rows.Add(new IngredientRow { Name = SupplyNames.Display(item), Icon = item.GetIconName(),
                            Depth = depth, Have = have, Action = "Quantity too large", Blocked = true, Need = -1 });
                        continue;
                    }
                    long need = crafts * ingredient.count;
                    long missing = Math.Max(0, need - have);
                    stock[key] = Math.Max(0, have - need);
                    var row = new IngredientRow { Name = SupplyNames.Display(item), Icon = item.GetIconName(),
                        Depth = depth, Ingredient = ingredient, Have = have, Need = need, Action = "In stock" };
                    rows.Add(row);
                    if (missing == 0) continue;
                    row.Blocked = true;
                    row.Action = original.materialBasedRecipe ? $"Smelt {missing:N0} units" : $"Short {missing:N0}";
                    if (original.materialBasedRecipe || !recipes.TryGetValue(type, out var choices) || choices.Count == 0)
                    {
                        row.Shortage = true;
                        continue;
                    }
                    if (path.Contains(type)) { row.Action = "Recipe cycle"; continue; }
                    if (depth >= 32 || explored >= 512) { row.Action = "Recipe search limit"; continue; }

                    // Prefer an unlocked route whose immediate ingredients are already available.
                    var options = choices.Select(r => (Original: r, Prepared: prepare(r), Error: restriction(r)))
                        .Where(o => o.Prepared?.count > 0 && o.Prepared.ingredients.Count > 0 &&
                            o.Prepared.ingredients.All(p => p.count > 0))
                        .Select(o => (o.Original, o.Prepared, o.Error, Crafts: 1 + (missing - 1) / o.Prepared.count));
                    var ranked = options.OrderBy(o => o.Error != null)
                        .ThenBy(o => planner.StationBlocker(o.Original) != null)
                        .ThenBy(o => o.Prepared.ingredients.Any(part =>
                        {
                            if (!stock.TryGetValue((part.itemValue.type, o.Original.materialBasedRecipe), out long left))
                                left = planner.Available(o.Original, part);
                            return left / part.count < o.Crafts;
                        }))
                        .ThenBy(o => Settings.Preference == RecipePreference.Fastest ?
                            o.Prepared.craftingTime * (double)o.Crafts :
                            o.Prepared.ingredients.Sum(p => (double)p.count) * o.Crafts)
                        .ToList();
                    // Try other routes if a preferred branch hits a locked recipe, cycle or missing input.
                    // Prefer a supply-only fix with fewer missing item types. Preserve recipe order on ties.
                    int start = rows.Count;
                    var initial = stock;
                    int fewestShortages = int.MaxValue;
                    List<IngredientRow> fallback = null;
                    Dictionary<(int, bool), long> fallbackStock = null;
                    foreach (var choice in ranked)
                    {
                        if (++explored > 512) { row.Action = "Recipe search limit"; break; }
                        stock = new Dictionary<(int, bool), long>(initial);
                        var error = choice.Error;
                        if (choice.Crafts > short.MaxValue) error ??= "Reduce batch size";
                        if (choice.Prepared.craftingTime < 0 || choice.Prepared.GetOutputItemClass().HasQuality)
                            error ??= "Craft manually";
                        if (error == null)
                        {
                            error = planner.StationBlocker(choice.Original);
                            row.WaitForStation = error != null;
                        }
                        row.Blocked = error != null;
                        row.Action = error ?? $"Make {missing:N0}";
                        row.Step = error == null ? new RecipeOption(choice.Original, choice.Prepared, (int)choice.Crafts) : null;
                        Visit(choice.Original, choice.Prepared, choice.Crafts, depth + 1);
                        stock[key] += (choice.Prepared.count - missing % choice.Prepared.count) % choice.Prepared.count;
                        if (!row.Blocked && !rows.Skip(start).Any(child => child.Blocked))
                        {
                            // A ready alternative can still lack fuel or tray space.
                            string unavailable = rows.Skip(start).Any(child => child.Step != null)
                                ? null : planner.CheckStep(row.Step, out row.WaitForStation);
                            if (unavailable == null)
                            {
                                fallback = null;
                                break;
                            }
                            row.Blocked = true;
                            row.Action = unavailable;
                            row.Step = null;
                        }
                        var blockers = rows.Skip(start - 1).Where(r => r.Blocked);
                        int shortages = blockers.Any(r => !r.Shortage) ? int.MaxValue :
                            blockers.Select(r => r.Ingredient.itemValue.type).Distinct().Count();
                        if (fallback == null || shortages < fewestShortages)
                        {
                            fewestShortages = shortages;
                            fallback = rows.GetRange(start - 1, rows.Count - start + 1);
                            fallbackStock = stock;
                        }
                        rows.RemoveRange(start - 1, rows.Count - start + 1);
                        row = new IngredientRow { Name = SupplyNames.Display(item), Icon = item.GetIconName(),
                            Depth = depth, Ingredient = ingredient, Have = have, Need = need, Blocked = true };
                        rows.Add(row);
                    }
                    if (fallback != null)
                    {
                        rows.RemoveAt(start - 1);
                        rows.AddRange(fallback);
                        stock = fallbackStock;
                    }
                }
                path.Remove(original.itemValueType);
            }
            Visit(root.Original, root.Prepared, root.Crafts, 0);
            return rows;
        }
    }
}
