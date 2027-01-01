using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal static partial class Survey
    {
        // Reserve tray space for pending outputs before admitting another multiplier.
        internal static int OutputCapacity(TileEntityWorkstation station, Recipe recipe, int yieldCount, List<RecipeQueueItem> planned = null)
        {
            if (station.Output == null || yieldCount <= 0) return 0;
            int empty = 0;
            var room = new Dictionary<int, long>();
            foreach (var stack in station.Output)
            {
                if (stack == null || stack.IsEmpty()) { empty++; continue; }
                var item = stack.itemValue;
                if (item.HasQuality || item.HasMods() || item.Metadata?.Count > 0) continue;
                room.TryGetValue(item.type, out long left);
                room[item.type] = left + Math.Max(0, item.ItemClass.MaxCount - stack.count);
            }
            IEnumerable<RecipeQueueItem> queue = station.Queue ?? Array.Empty<RecipeQueueItem>();
            if (planned != null) queue = queue.Concat(planned);
            foreach (var entry in queue)
            {
                if (entry?.Recipe == null || entry.Multiplier <= 0) continue;
                int type = entry.Recipe.itemValueType;
                var product = entry.Recipe.GetOutputItemClass();
                int size = product.HasQuality ? 1 : product.MaxCount;
                if (size <= 0) return 0;
                room.TryGetValue(type, out long left);
                long need = (long)entry.Multiplier * entry.Recipe.count - left;
                long slots = need > 0 ? (need + size - 1) / size : 0;
                if (slots > empty) return 0;
                empty -= (int)slots;
                room[type] = slots * size - need;
            }
            room.TryGetValue(recipe.itemValueType, out long space);
            var output = recipe.GetOutputItemClass();
            int max = output.HasQuality ? 1 : output.MaxCount;
            return (int)Math.Min(short.MaxValue, (space + (long)empty * max) / yieldCount);
        }

        internal static Recipe Prepare(Recipe original, EntityPlayerLocal player, int tier)
        {
            var ui = LocalPlayerUI.GetUIForPlayer(player).xui;
            var recipe = new Recipe {
                ingredients = new List<ItemStack>(),
                itemValueType = original.itemValueType, craftingArea = original.craftingArea,
                count = XUiM_Recipes.GetRecipeCraftOutputCount(ui, original),
                craftingTime = XUiM_Recipes.GetRecipeCraftTime(ui, original),
                craftingToolType = original.craftingToolType, craftExpGain = original.craftExpGain,
                tags = original.tags, craftingTier = original.GetOutputItemClass().HasQuality ? tier : 1
            };
            float scale = XUiM_Recipes.GetCraftingInputModifier(original);
            if (scale <= 0) return null;
            foreach (var raw in original.ingredients)
            {
                int units = raw.count;
                if (original.UseIngredientModifier)
                    units = (int)EffectManager.GetValue(PassiveEffects.CraftingIngredientCount, null, units,
                        player, original, FastTags<TagGroup.Global>.Parse(raw.itemValue.ItemClass.GetItemName()),
                        true, true, true, true, true, tier, true, false);
                if (units <= 0) continue;
                int cost = original.UseIngredientModifier ? Math.Max(1, (int)(units * scale)) : units;
                recipe.ingredients.Add(new ItemStack(raw.itemValue.Clone(), cost));
            }
            return recipe;
        }

        internal static RecipeQueueItem[] Append(RecipeQueueItem[] queue, Recipe recipe, int count, int owner)
        {
            // The last slot runs first. Keep the relative order and timers of queued work.
            var pending = queue.Where(q => q != null && (q.Multiplier > 0 || q.Recipe != null)).ToList();
            if (pending.Count >= queue.Length || count <= 0 || count > short.MaxValue)
                throw new InvalidOperationException("Queue changed");
            var next = Enumerable.Range(0, queue.Length).Select(i => new RecipeQueueItem()).ToArray();
            pending.CopyTo(next, next.Length - pending.Count);
            next[next.Length - pending.Count - 1] = new RecipeQueueItem {
                Recipe = recipe, Multiplier = (short)count, StartingEntityId = owner,
                Quality = checked((byte)recipe.craftingTier), IsCrafting = pending.Count == 0,
                OneItemCraftTime = recipe.craftingTime, CraftingTimeLeft = recipe.craftingTime
            };
            return next;
        }

        internal static int SmeltedCapacity(TileEntityWorkstation station, Recipe recipe, Func<int, int> spent = null)
        {
            if (!IsForge(station) || XUiM_Recipes.DisableSmelter) return 0;
            int capacity = short.MaxValue;
            foreach (var item in recipe.ingredients)
            {
                var stack = station.Input.FirstOrDefault(s => s?.itemValue?.type == item.itemValue.type);
                int available = (stack?.count ?? 0) - (spent?.Invoke(item.itemValue.type) ?? 0);
                capacity = Math.Min(capacity, Math.Max(0, available) / item.count);
            }
            return capacity;
        }

        internal static string Submit(World world, EntityPlayerLocal player, Recipe original, int count, int tier, int plan, WorkshopBase site, CraftContinuation continuation = null, Action<RecipeOption> preview = null, bool byHand = false, Dictionary<int, long> earlierInputs = null)
        {
            if (!ConnectionManager.Instance.IsSinglePlayer || player == null || player.IsDead() ||
                GameManager.Instance.IsPaused() || LocalPlayerUI.AnyCursorWindowOpen()) return "Unavailable";
            if (!site.Ready(world)) return "Base chunks loading";
            var request = CraftRequest.Read(original, player, count, tier);
            if (request.Error != null) return request.Error;
            var candidates = request.Options.Select(o => o.Original).ToList();
            // Harmony rewrites Submit during observation. Keep generic collection
            // construction and mutation in the current planner's unpatched code.
            var stock = new BaseStock(site);
            var stations = stock.Stations;
            var bins = stock.Bins;
            var names = CraftRequest.IngredientsFor(request.Options);
            IngredientTree tree = null;
            if (!original.materialBasedRecipe)
            {
                tree = new IngredientTree(candidates, CraftingManager.GetAllRecipes(),
                    r => Prepare(r, player, 1), r => CraftRequest.Restriction(r, player, 1));
                names.UnionWith(candidates.SelectMany(r => r.ingredients).Select(i => i.itemValue.ItemClass.GetItemName()));
            }
            foreach (var tile in InOrder(world, player, site))
            {
                if (tile.IsUserAccessing()) continue;
                if (tile is TileEntityWorkstation station && station.IsPlayerPlaced)
                {
                    if (station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] && station.IsBesideWater) continue;
                    var matches = XUiM_Recipes.FilterRecipesByWorkstation(station.blockValue.Block.GetBlockName(),
                        candidates);
                    if (matches.Count > 0)
                        stock.AddStation(Candidate(station, matches, station.Tools ?? Array.Empty<ItemStack>()));
                }
                else if (tile is TileEntityComposite box && box.PlayerPlaced && box.LocalPlayerIsOwner)
                {
                    var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                    if (grid == null) continue;
                    AddSupplies(bins, CraftSupplies(box, grid, names));
                }
            }
            if (names.Count > 0 && player.bag?.ItemGrid is ItemStackGrid backpack)
                IncludeBackpack(bins, backpack, names);
            if (preview != null && earlierInputs != null) CraftHistory.Protect(bins, earlierInputs);
            if (byHand) CraftHistory.For(world).Protect(site, bins);
            if (byHand)
                return new CraftPlanner(stations, bins).SubmitPlayer(
                    HandCraft.Queue(LocalPlayerUI.GetUIForPlayer(player).xui), request.Options[0]);
            return Dispatch(world, player.entityId, request, stations, bins, plan, tree, tier, continuation, site, preview);
        }

        internal static void IncludeBackpack(Dictionary<string, List<Source>> bins, ItemStackGrid backpack,
            HashSet<string> names)
        {
            if (Settings.Sources == Ingredients.StorageOnly) return;
            AddSupplies(bins, CraftSupplies(null, backpack, names));
            if (Settings.Sources == Ingredients.BackpackFirst)
                foreach (var name in names)
                    if (bins.TryGetValue(name, out var sources))
                        bins[name] = sources.OrderByDescending(s => s.Grid == backpack).ToList();
        }

        internal static void AddSupplies(Dictionary<string, List<Source>> bins, IEnumerable<Source> supplies)
        {
            foreach (var source in supplies)
            {
                var name = source.Grid[source.Index].itemValue.ItemClass.GetItemName();
                if (!bins.TryGetValue(name, out var list)) bins[name] = list = new List<Source>();
                list.Add(source);
            }
        }

        internal static bool ReserveFuel(CraftStation part, ForgeTransfer transfer)
        {
            var station = part.Tile;
            if (!station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel]) return true;
            double need = Math.Max(part.Seconds, MeltSeconds(station)) - station.BurnTotalTimeLeft
                - transfer.PlannedFuel(station.Fuel);
            foreach (var name in new[] { "resourceCoal", "resourceWood" })
            {
                if (need <= 0) break;
                int seconds = ItemClass.GetFuelValue(ItemClass.GetItem(name, false));
                int requested = LoadOrder.FuelItems(need, seconds, int.MaxValue);
                need -= transfer.Move(name, requested, station.Fuel) * seconds;
            }
            return need <= 0;
        }

        internal static string Dispatch(World world, int owner, CraftRequest request,
            List<CraftStation> stations, Dictionary<string, List<Source>> bins, int plan, IngredientTree tree = null, int tier = 1,
            CraftContinuation continuation = null, WorkshopBase site = null, Action<RecipeOption> preview = null)
        {
            bins = new Dictionary<string, List<Source>>(bins);
            CraftHistory.For(world).Protect(site, bins, continuation?.Root);
            var planner = new CraftPlanner(stations, bins);
            var quote = planner.Choose(request, out string reason);
            if (quote == null && !planner.WaitForStation && request.Error == null && tree != null && request.Options.Count > 0)
            {
                var root = request.Options[0];
                var rows = tree.Describe(root, planner);
                var steps = planner.Components(root, rows, ref reason, continuation, out var remaining);
                if (steps != null && preview != null) { preview(root); return null; }
                if (steps != null) return Enqueue(world, owner, steps, plan, continuation, site, root, tier, remaining, rows);
            }
            if (quote != null && preview != null) { preview(quote.Option); return null; }
            if (quote != null) return Enqueue(world, owner, new List<CraftQuote> { quote }, plan, continuation, site);
            if (preview != null && request.Error == null && request.Options.Count > 0)
            {
                var partial = new CraftPlanner(stations, bins).PartialSupply(request.Options[0], tree);
                if (partial != null) { preview(partial); return null; }
            }
            if (continuation != null) continuation.WaitForStation = planner.WaitForStation;
            return reason;
        }

        static string Enqueue(World world, int owner, List<CraftQuote> steps, int plan, CraftContinuation continuation, WorkshopBase site,
            RecipeOption root = null, int tier = 1, Dictionary<int, long> remaining = null, List<IngredientRow> rows = null)
        {
            // Each quote includes all earlier withdrawals in this stage. Apply each queue,
            // fuel slot and smelted stack only once, even when two recipes share a forge.
            var writes = steps.Last().Transfer.StorageChanges();
            var queues = new Dictionary<TileEntityWorkstation, RecipeQueueItem[]>();
            var smelted = new Dictionary<(TileEntityWorkstation Tile, int Type), int>();
            var jobs = new List<SubmittedJob>();
            var lit = new List<TileEntityWorkstation>();
            foreach (var step in steps)
            {
                var recipe = step.Option.Prepared;
                jobs.Add(new SubmittedJob(plan, recipe, step.Parts, owner: owner));
                foreach (var part in step.Parts)
                {
                    var tile = part.Key.Tile;
                    if (tile.IsUserAccessing())
                    {
                        if (continuation != null) continuation.WaitForStation = true;
                        return $"{part.Key.Name} is in use";
                    }
                    queues.TryGetValue(tile, out var queue);
                    queues[tile] = Append(queue ?? tile.Queue, recipe, part.Value, owner);
                    if (!step.Option.Original.materialBasedRecipe) continue;
                    foreach (var item in recipe.ingredients)
                    {
                        var key = (tile, item.itemValue.type);
                        smelted.TryGetValue(key, out int used);
                        smelted[key] = checked(used + item.count * part.Value);
                    }
                }
            }
            foreach (var charge in smelted)
            {
                var stack = charge.Key.Tile.Input.First(s => s?.itemValue?.type == charge.Key.Type);
                int before = stack.count;
                int after = before - charge.Value;
                if (after < 0) return "Short of smelted units";
                writes.Add((() => stack.count = after, () => stack.count = before));
            }
            foreach (var pair in queues)
            {
                var tile = pair.Key;
                var before = tile.Queue;
                bool burns = tile.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel];
                if (!tile.IsBurning && (burns || !before.Any(q => q?.Multiplier > 0)))
                {
                    var tick = tile.lastTickTime;
                    writes.Add((tile.ResetTickTime, () => tile.lastTickTime = tick));
                }
                writes.Add((() => tile.Queue = pair.Value, () => tile.Queue = before));
                if (burns && !tile.IsBurning)
                {
                    writes.Add((() => tile.IsBurning = true, () => tile.IsBurning = false));
                    lit.Add(tile);
                }
            }
            var history = CraftHistory.For(world);
            if (history.Unreadable) return history.Warning;
            var final = continuation?.Root ?? (root == null ? jobs.Single() :
                new SubmittedJob(plan, root.Prepared, new Dictionary<CraftStation, int>(), root.Crafts));
            if (continuation == null)
            {
                final.Site = site;
                final.CaptureTree(rows, root?.Prepared ?? steps[0].Option.Prepared);
            }
            // Checkpoint the stopped order before the native write. A failed transfer
            // leaves the original stage available for review instead of replaying it.
            if (continuation != null && !history.Save()) return history.Warning;
            Transfers.Commit(writes);
            if (continuation == null) history.Record(final);
            else history.StageCommitted(final);
            if (root != null) history.WaitFor(final, root.Original, tier, jobs, remaining);
            else if (continuation != null) history.Assemble(final, jobs.Single());
            history.Save();
            foreach (var station in lit)
            {
                try { station.UpdateLightState(world, station.blockValue); station.UpdateVisible(); }
                catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
            return null;
        }
    }
}
