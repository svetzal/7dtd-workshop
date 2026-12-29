using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal static partial class Survey
    {
        // Reserve tray space for pending outputs before admitting another multiplier.
        internal static int OutputCapacity(TileEntityWorkstation station, Recipe recipe, int yieldCount)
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
            foreach (var entry in station.Queue ?? Array.Empty<RecipeQueueItem>())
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

        internal static string Submit(World world, EntityPlayerLocal player, Recipe original, int count, int tier, int plan)
        {
            if (!ConnectionManager.Instance.IsSinglePlayer || player == null || player.IsDead() ||
                GameManager.Instance.IsPaused() || LocalPlayerUI.AnyCursorWindowOpen()) return "Unavailable";
            if (!WorkshopBase.Ready(world)) return "Base chunks loading";
            if (!original.IsUnlocked(player)) return "Recipe locked";
            if (original.IsScrap || original.isQuest || original.isChallenge || original.wildcardCampfireCategory ||
                original.wildcardForgeCategory || original.ingredients.Any(i => i.itemValue.HasQuality))
                return "Requires manual crafting";
            if (original.GetOutputItemClass().HasQuality && (tier < 1 || tier > original.GetCraftingTier(player)))
                return "Tier unavailable";
            var recipe = Prepare(original, player, tier);
            if (recipe == null || recipe.ingredients.Count == 0 || recipe.count <= 0 || recipe.craftingTime < 0)
                return "Check recipe costs";
            var stations = new List<CraftStation>();
            var bins = new Dictionary<string, List<Source>>();
            var names = new HashSet<string>(recipe.ingredients.Select(i => i.itemValue.ItemClass.GetItemName()));
            foreach (var tile in InOrder(world, player))
            {
                if (tile.IsUserAccessing()) continue;
                if (tile is TileEntityWorkstation station && station.IsPlayerPlaced)
                {
                    if (station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] && station.IsBesideWater) continue;
                    var matches = XUiM_Recipes.FilterRecipesByWorkstation(station.blockValue.Block.GetBlockName(),
                        new[] { original });
                    if (matches.Count > 0)
                        stations.Add(Candidate(station, matches, station.Tools ?? Array.Empty<ItemStack>()));
                }
                else if (tile is TileEntityComposite box && box.PlayerPlaced && box.LocalPlayerIsOwner)
                {
                    var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                    if (grid == null) continue;
                    AddSupplies(bins, CraftSupplies(box, grid, names));
                }
            }
            if (!original.materialBasedRecipe && player.bag?.ItemGrid is ItemStackGrid backpack)
                IncludeBackpack(bins, backpack, names);
            return Dispatch(world, player.entityId, original, recipe, count, stations, bins, plan);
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

        internal static string Dispatch(World world, int owner, Recipe original, Recipe recipe, int count,
            List<CraftStation> stations, Dictionary<string, List<Source>> bins, int plan)
        {
            int Capacity(CraftStation s)
            {
                int room = OutputCapacity(s.Tile, recipe, recipe.count);
                return original.materialBasedRecipe ? Math.Min(room, SmeltedCapacity(s.Tile, recipe)) : room;
            }
            var parts = CraftPlan.Split(stations, original, count, recipe.craftingTime, Capacity);
            if (parts.Count == 0) return "Check station, tools, queue, output or smelted units";
            var transfer = new ForgeTransfer(bins);
            if (!original.materialBasedRecipe)
                foreach (var item in recipe.ingredients)
                    if (!transfer.Take(item, count)) return "Short of " + item.itemValue.ItemClass.GetLocalizedItemName();

            var changes = new List<(Action, Action)>();
            var lit = new List<TileEntityWorkstation>();
            foreach (var part in parts)
            {
                var station = part.Key.Tile;
                if (station.IsUserAccessing()) return "Station in use";
                if (original.materialBasedRecipe)
                {
                    foreach (var group in recipe.ingredients.GroupBy(i => i.itemValue.type))
                    {
                        var stack = station.Input.First(s => s?.itemValue?.type == group.Key);
                        int before = stack.count;
                        int after = checked(before - group.Sum(i => i.count) * part.Value);
                        if (after < 0) return "Short of smelted units";
                        changes.Add((() => stack.count = after, () => stack.count = before));
                    }
                }
                bool burns = station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel];
                if (burns)
                {
                    double need = Math.Max(part.Key.Seconds, MeltSeconds(station)) - station.BurnTotalTimeLeft;
                    foreach (var name in new[] { "resourceCoal", "resourceWood" })
                    {
                        if (need <= 0) break;
                        int seconds = ItemClass.GetFuelValue(ItemClass.GetItem(name, false));
                        int requested = LoadOrder.FuelItems(need, seconds, int.MaxValue);
                        need -= transfer.Move(name, requested, station.Fuel) * seconds;
                    }
                    if (need > 0) return "Check fuel supply and fuel slots";
                }
                var beforeQueue = station.Queue;
                var next = Append(beforeQueue, recipe, part.Value, owner);
                if (!station.IsBurning && (burns || !beforeQueue.Any(q => q?.Multiplier > 0)))
                {
                    var tick = station.lastTickTime;
                    changes.Add((station.ResetTickTime, () => station.lastTickTime = tick));
                }
                changes.Add((() => station.Queue = next, () => station.Queue = beforeQueue));
                if (burns && !station.IsBurning)
                {
                    changes.Add((() => station.IsBurning = true, () => station.IsBurning = false));
                    lit.Add(station);
                }
            }
            var writes = transfer.StorageChanges();
            writes.AddRange(changes);
            var history = CraftHistory.For(world);
            var job = new SubmittedJob(plan, recipe, parts);
            Transfers.Commit(writes);
            history.Record(job);
            foreach (var station in lit)
            {
                WorkshopBase.TrackFire(station);
                try { station.UpdateLightState(world, station.blockValue); station.UpdateVisible(); }
                catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
            return null;
        }
    }
}
