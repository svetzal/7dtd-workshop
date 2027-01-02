using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal enum RecipePreference { Selected, FewestIngredients, Fastest }

    internal sealed class RecipeOption
    {
        public readonly Recipe Original, Prepared;
        public readonly int Crafts;
        public readonly long Units;

        public RecipeOption(Recipe original, Recipe prepared, int crafts)
        {
            Original = original;
            Prepared = prepared;
            Crafts = crafts;
            Units = prepared.ingredients.Sum(i => (long)i.count) * crafts;
        }
    }

    internal sealed class CraftRequest
    {
        public readonly List<RecipeOption> Options = new List<RecipeOption>();
        public string Error;

        internal static string Restriction(Recipe recipe, EntityPlayerLocal player, int tier)
        {
            if (recipe.IsScrap) return "Scrap this item manually in Crafting";
            if (recipe.isQuest || recipe.isChallenge) return "Complete quest and challenge crafts manually";
            if (recipe.wildcardCampfireCategory || recipe.wildcardForgeCategory)
                return "Choose a specific recipe in Crafting";
            if (recipe.ingredients == null) return "Recipe has no ingredient list";
            if (recipe.ingredients.Any(i => i.itemValue.HasQuality))
                return "Craft manually to choose which quality item to use";
            if (!recipe.IsUnlocked(player)) return Requirements.Unlock(recipe, player);
            if (recipe.GetOutputItemClass().HasQuality && (tier < 1 || tier > recipe.GetCraftingTier(player)))
                return $"Requires tier {tier}  /  Current maximum {recipe.GetCraftingTier(player)}";
            return null;
        }

        public static CraftRequest Read(Recipe selected, EntityPlayerLocal player, int count, int tier)
        {
            var request = new CraftRequest { Error = Restriction(selected, player, tier) };
            if (request.Error != null)
            {
                // Display costs even though this recipe must never reach dispatch.
                if (selected.ingredients?.Count > 0)
                    request.Options.Add(new RecipeOption(selected, selected.IsLearnable && tier >= 0
                        ? Survey.Prepare(selected, player, tier) ?? selected : selected, count));
                return request;
            }
            var prepared = Survey.Prepare(selected, player, tier);
            if (!Valid(prepared)) { request.Error = "Check recipe costs"; return request; }
            request.Options.Add(new RecipeOption(selected, prepared, count));
            if (Settings.Preference == RecipePreference.Selected) return request;
            foreach (var other in CraftingManager.GetAllRecipes())
            {
                if (other == null || ReferenceEquals(other, selected) || other.itemValueType != selected.itemValueType ||
                    Restriction(other, player, tier) != null) continue;
                request.AddAlternative(other, Survey.Prepare(other, player, tier));
            }
            return request;
        }

        static bool Valid(Recipe recipe) => recipe != null && recipe.ingredients.Count > 0 &&
            recipe.count > 0 && recipe.craftingTime >= 0;

        public void AddAlternative(Recipe original, Recipe prepared)
        {
            var selected = Options[0];
            if (!Valid(prepared) || prepared.itemValueType != selected.Prepared.itemValueType ||
                prepared.craftingTier != selected.Prepared.craftingTier) return;
            long output = (long)selected.Crafts * selected.Prepared.count;
            if (output % prepared.count != 0 || output / prepared.count > short.MaxValue) return;
            Options.Add(new RecipeOption(original, prepared, (int)(output / prepared.count)));
        }

        public static HashSet<string> IngredientsFor(IEnumerable<RecipeOption> options) =>
            new HashSet<string>(options.Where(o => !o.Original.materialBasedRecipe)
                .SelectMany(o => o.Prepared.ingredients).Select(i => i.itemValue.ItemClass.GetItemName()));
    }

    internal sealed class CraftQuote
    {
        public RecipeOption Option;
        public Dictionary<CraftStation, int> Parts;
        public Survey.ForgeTransfer Transfer;
        public double Finish;
        public string Comparison;

        public string Summary => $"{Option.Units:N0} inputs  /  ~{Report.Duration(Finish)}";
    }

    // Each alternative starts from identical stock, station queues and planned withdrawals.
    internal sealed class CraftPlanner
    {
        List<CraftStation> stations;
        Dictionary<(TileEntityWorkstation, int), int> spent = new Dictionary<(TileEntityWorkstation, int), int>();
        Dictionary<TileEntityWorkstation, List<RecipeQueueItem>> queued =
            new Dictionary<TileEntityWorkstation, List<RecipeQueueItem>>();
        Survey.ForgeTransfer reserved;

        public CraftPlanner(List<CraftStation> stations, Dictionary<string, List<Survey.Source>> bins)
        {
            this.stations = stations;
            reserved = new Survey.ForgeTransfer(bins);
        }

        // Carry forward only reservations. Each candidate sees its own stock and stations.
        public CraftPlanner At(BaseStock location)
        {
            var trial = (CraftPlanner)MemberwiseClone();
            trial.stations = location.Stations.Select(s => s.Copy()).ToList();
            trial.reserved = reserved.Copy(location.Bins);
            trial.queued = queued.ToDictionary(k => k.Key, k => k.Value.ToList());
            trial.spent = new Dictionary<(TileEntityWorkstation, int), int>(spent);
            foreach (var station in trial.stations)
            {
                if (!queued.TryGetValue(station.Tile, out var entries)) continue;
                station.FreeSlots -= entries.Count;
                station.Seconds += entries.Sum(q => q.Multiplier * (double)q.Recipe.craftingTime);
            }
            return trial;
        }

        public long Available(Recipe recipe, ItemStack ingredient)
        {
            if (!recipe.materialBasedRecipe) return reserved.Available(ingredient);
            int type = ingredient.itemValue.type;
            long total = 0;
            foreach (var station in stations.Where(s => s.Accepts(recipe)))
            {
                var stack = station.Tile.Input?.FirstOrDefault(i => i?.itemValue?.type == type);
                spent.TryGetValue((station.Tile, type), out int used);
                total += Math.Max(0, (stack?.count ?? 0) - used);
            }
            return total;
        }

        string Evaluate(RecipeOption option, out CraftQuote quote, out bool shortage, out bool waitForStation)
        {
            shortage = false;
            waitForStation = false;
            quote = null;
            var recipe = option.Prepared;
            int Capacity(CraftStation s)
            {
                queued.TryGetValue(s.Tile, out var extra);
                int room = Survey.OutputCapacity(s.Tile, recipe, recipe.count, extra);
                if (!option.Original.materialBasedRecipe) return room;
                return Math.Min(room, Survey.SmeltedCapacity(s.Tile, recipe, type =>
                    spent.TryGetValue((s.Tile, type), out int used) ? used : 0));
            }
            var trial = stations.Select(s => s.Copy()).ToList();
            var parts = CraftPlan.Split(trial, option.Original, option.Crafts, recipe.craftingTime, Capacity);
            if (parts.Count == 0)
            {
                waitForStation = true;
                var matches = stations.Where(s => s.Accepts(option.Original)).ToList();
                if (matches.Count == 0) return StationRequirement(recipe);
                var open = matches.Where(s => s.FreeSlots > 0).ToList();
                if (open.Count == 0) return "All matching station queues are full";
                long room = open.Sum(s => (long)Capacity(s));
                string cause = option.Original.materialBasedRecipe ? "smelted stock and space in Output" : "space in Output";
                return $"Room for {room:N0} of {option.Crafts:N0} crafts with current {cause}";
            }
            var transfer = reserved.Copy();
            if (!option.Original.materialBasedRecipe)
                foreach (var item in recipe.ingredients)
                {
                    long need = (long)item.count * option.Crafts;
                    long have = transfer.Available(item);
                    if (need > have || need > int.MaxValue || !transfer.Take(item, option.Crafts))
                    {
                        shortage = true;
                        return $"Short of {SupplyNames.Display(item.itemValue.ItemClass)}  /  Have {have:N0}, need {need:N0}";
                    }
                }
            foreach (var station in parts.Keys)
            {
                if (station.Tile.IsUserAccessing())
                {
                    waitForStation = true;
                    return $"{station.Name} is in use";
                }
                if (!Survey.ReserveFuel(station, transfer)) return $"{station.Name} needs more fuel or a free fuel slot";
            }
            quote = new CraftQuote { Option = option, Parts = parts, Transfer = transfer,
                Finish = parts.Keys.Max(s => s.Seconds) };
            return null;
        }

        int personalSlots;
        double personalSeconds;

        // All bases share the same player queue. At() carries its reservations across orders.
        public string ReservePlayer(XUiC_CraftingQueue queue, RecipeOption option, out double finish)
        {
            finish = 0;
            if (queue == null || !HandCraft.Eligible(option.Original)) return "Player crafting unavailable";
            if (personalSlots >= HandCraft.FreeSlots(queue)) return "Player crafting queue full";
            var trial = reserved.Copy();
            foreach (var ingredient in option.Prepared.ingredients)
                if (!trial.Take(ingredient, option.Crafts))
                    return $"Short of {SupplyNames.Display(ingredient.itemValue.ItemClass)} for hand crafting";
            reserved = trial;
            personalSlots++;
            personalSeconds += option.Prepared.craftingTime * option.Crafts;
            finish = personalSeconds + queue.GetRecipesToCraft().Where(s => s != null && s.HasRecipe())
                .Sum(s => Math.Max(0, s.GetTotalRecipeCraftingTimeLeft()));
            return null;
        }

        public string SubmitPlayer(XUiC_CraftingQueue queue, RecipeOption option)
        {
            string error = ReservePlayer(queue, option, out _);
            return error ?? HandCraft.Commit(queue, option.Prepared, option.Crafts, reserved.StorageChanges());
        }

        // Supply targets can use a smaller batch, including intermediate crafts. Explicit craft orders stay exact.
        public RecipeOption PartialSupply(RecipeOption target, IngredientTree tree)
        {
            if (StationBlocker(target.Original) != null) return null;
            int low = 1, high = target.Crafts - 1;
            RecipeOption best = null;
            while (low <= high)
            {
                int count = low + (high - low) / 2;
                var trial = new RecipeOption(target.Original, target.Prepared, count);
                string error = Evaluate(trial, out _, out bool shortage, out _);
                bool possible = error == null;
                if (!possible && shortage && tree != null && !trial.Original.materialBasedRecipe)
                {
                    var probe = (CraftPlanner)MemberwiseClone();
                    probe.missingInputs = true;
                    var rows = tree.Describe(trial, probe);
                    possible = probe.Components(trial, rows, ref error, null, out _) != null;
                }
                if (possible)
                {
                    best = trial;
                    low = count + 1;
                }
                else high = count - 1;
            }
            return best;
        }

        // Only draft previews carry these holds forward. Never add them to a queue write.
        public void HoldLaterInputs(List<IngredientRow> rows, Dictionary<int, long> remaining)
        {
            reserved = reserved.Copy();
            var parents = new Stack<IngredientRow>();
            foreach (var row in rows)
            {
                while (parents.Count > row.Depth) parents.Pop();
                if (row.Depth == 0 || remaining.ContainsKey(parents.Peek().Ingredient.itemValue.type))
                {
                    int count = (int)Math.Min(int.MaxValue, Math.Min(row.Have, row.Need));
                    if (count > 0) reserved.Take(new ItemStack(row.Ingredient.itemValue, count), 1);
                }
                parents.Push(row);
            }
        }

        public string StationBlocker(Recipe recipe)
        {
            if (stations.Any(s => s.FreeSlots > 0 && s.Accepts(recipe))) return null;
            return stations.Any(s => s.Accepts(recipe)) ? "All matching station queues are full" : StationRequirement(recipe);
        }

        public string CheckStep(RecipeOption option, out bool waitForStation)
        {
            var error = Evaluate(option, out _, out bool shortage, out waitForStation);
            return shortage ? null : error;
        }

        static string StationRequirement(Recipe recipe)
        {
            if (HandCraft.Eligible(recipe)) return "No workbench available for automatic steps";
            string area = string.IsNullOrEmpty(recipe.craftingArea) ? "workbench" : recipe.craftingArea;
            var tool = recipe.craftingToolType > 0 ? ItemClass.GetForId(recipe.craftingToolType) : null;
            return $"Requires an available {area}" + (tool == null ? "" : $" with {tool.GetLocalizedItemName()}");
        }

        bool missingInputs;
        public bool WaitForStation { get; private set; }

        // Recheck the live tree after each pickup. Never replace lost inputs by silently
        // expanding the remaining work beyond the quantities the player submitted.
        public List<CraftQuote> Components(RecipeOption root, List<IngredientRow> rows, ref string reason,
            CraftContinuation continuation, out Dictionary<int, long> remaining)
        {
            remaining = null;
            if (!missingInputs || root.Original.materialBasedRecipe) return null;
            var blocker = rows.FirstOrDefault(r => r.Blocked);
            if (blocker != null)
            {
                WaitForStation = blocker.WaitForStation;
                reason = blocker.Name + "   /   " + blocker.Action;
                if (blocker.Shortage && blocker.Depth > 0)
                {
                    var parent = rows.TakeWhile(r => r != blocker).LastOrDefault(r => r.Depth == blocker.Depth - 1);
                    if (parent != null) reason += " for " + parent.Name;
                }
                return null;
            }
            var missing = rows.Where(r => r.Step != null).ToList();
            if (missing.Count == 0) return null;
            if (Settings.Pickup == Delivery.Manual || Settings.Sources == Ingredients.StorageOnly)
            {
                reason = "To craft ingredients automatically, enable pickup and allow backpack ingredients in Settings.";
                return null;
            }
            var amounts = missing.GroupBy(r => r.Step.Original.itemValueType)
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Need - r.Have));
            if (continuation != null)
            {
                var extra = new List<string>();
                foreach (var group in missing.GroupBy(r => r.Step.Original.itemValueType))
                {
                    continuation.Remaining.TryGetValue(group.Key, out long limit);
                    long gap = amounts[group.Key] - limit;
                    if (gap <= 0) continue;
                    var row = group.First();
                    var recipe = row.Step.Prepared;
                    long batches = group.Sum(r => (long)r.Step.Crafts) - (limit + recipe.count - 1) / recipe.count;
                    if (batches <= 0) continue;
                    var costs = recipe.ingredients.Select(i =>
                        $"{i.count * batches:N0} {SupplyNames.Display(i.itemValue.ItemClass)}");
                    extra.Add($"{gap:N0} {row.Name}   /   " + string.Join(", ", costs));
                }
                var job = continuation.Root;
                string cost = string.Join("\n", extra);
                if (extra.Count > 0 && job.ApprovedCost != cost)
                {
                    job.ExtraCost = cost;
                    reason = CraftHistory.ReplacementPrompt;
                    return null;
                }
            }

            // Schedule every independent branch whose inputs are ready in this pass.
            var trial = (CraftPlanner)MemberwiseClone();
            trial.stations = stations.Select(s => s.Copy()).ToList();
            trial.queued = queued.ToDictionary(k => k.Key, k => k.Value.ToList());
            trial.spent = new Dictionary<(TileEntityWorkstation, int), int>(spent);
            var steps = new List<CraftQuote>();
            var ready = missing.Where(r => r.Step.Original.materialBasedRecipe ||
                !r.Step.Prepared.ingredients.Any(i => amounts.ContainsKey(i.itemValue.type)));
            foreach (var group in ready.GroupBy(r => r.Step.Original))
            {
                var row = group.First();
                long count = group.Sum(r => (long)r.Step.Crafts);
                if (count > short.MaxValue) { reason = row.Name + "   /   Reduce batch size"; return null; }
                var option = new RecipeOption(group.Key, row.Step.Prepared, (int)count);
                var quote = trial.Choose(new CraftRequest { Options = { option } }, out var error);
                if (quote == null)
                {
                    WaitForStation = trial.WaitForStation;
                    reason = row.Name + "   /   " + error;
                    return null;
                }
                steps.Add(quote);
            }
            if (steps.Count == 0) { reason = "Recipe cycle. Supply one of the ingredients directly."; return null; }
            foreach (var row in ready.ToList())
                amounts[row.Step.Original.itemValueType] -= row.Need - row.Have;
            foreach (var step in steps)
                if (amounts[step.Option.Original.itemValueType] == 0) amounts.Remove(step.Option.Original.itemValueType);
            remaining = amounts;
            stations = trial.stations;
            queued = trial.queued;
            spent = trial.spent;
            reserved = trial.reserved;
            reason = null;
            return steps;
        }

        public CraftQuote Choose(CraftRequest request, out string error)
        {
            missingInputs = false;
            WaitForStation = false;
            error = request.Error;
            if (error != null) return null;
            var available = new List<CraftQuote>();
            foreach (var option in request.Options)
            {
                var reason = Evaluate(option, out var quote, out bool shortage, out bool wait);
                if (option == request.Options[0])
                {
                    missingInputs = shortage;
                    WaitForStation = wait;
                }
                if (reason == null) available.Add(quote);
                else error ??= reason;
            }
            if (available.Count == 0) return null;
            error = null;
            var ranked = Settings.Preference == RecipePreference.Fastest
                ? available.OrderBy(q => q.Finish).ThenBy(q => q.Option.Units)
                : available.OrderBy(q => q.Option.Units).ThenBy(q => q.Finish);
            var top = ranked.Take(2).ToArray();
            var winner = top[0];
            var second = top.ElementAtOrDefault(1);
            if (second != null)
            {
                string Station(CraftQuote q) => q.Parts.Keys.First().Name.Split('(')[0].Trim();
                winner.Comparison = $"Chosen   {Station(winner)}  /  {winner.Summary}       Next   {Station(second)}  /  {second.Summary}";
            }
            else if (request.Options.Count > 1) winner.Comparison = "Only one recipe can run with the available stock and stations.";
            reserved = winner.Transfer;
            foreach (var part in winner.Parts)
            {
                var tile = part.Key.Tile;
                var station = stations.First(s => s.Tile == tile);
                station.Seconds = part.Key.Seconds;
                station.FreeSlots = part.Key.FreeSlots;
                if (!queued.TryGetValue(tile, out var entries)) queued[tile] = entries = new List<RecipeQueueItem>();
                entries.Add(new RecipeQueueItem { Recipe = winner.Option.Prepared, Multiplier = (short)part.Value });
                if (!winner.Option.Original.materialBasedRecipe) continue;
                foreach (var item in winner.Option.Prepared.ingredients)
                {
                    var key = (tile, item.itemValue.type);
                    spent.TryGetValue(key, out int previous);
                    spent[key] = previous + item.count * part.Value;
                }
            }
            return winner;
        }
    }
}
