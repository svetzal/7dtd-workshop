using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal static partial class Survey
    {
        internal static IEnumerable<Source> Supplies(TileEntityComposite box, ItemStackGrid grid, int reservePercent,
            ForgeStock stock = null)
        {
            // Count locked stacks toward this box's floor first. Never withdraw from them.
            var remaining = new Dictionary<string, int>();
            var unlocked = new List<int>();
            for (int i = 0; i < grid.Length; i++)
            {
                var stack = grid[i];
                if (stack == null || stack.IsEmpty() || stack.itemValue.HasMods()) continue;
                var item = stack.itemValue.ItemClass;
                var name = item.GetItemName();
                if (!RawItems.ContainsKey(name) && name != "resourceCoal" && name != "resourceWood") continue;
                if (!remaining.ContainsKey(name))
                    remaining[name] = (int)Math.Ceiling(item.MaxCount * (reservePercent / 100d));
                if (grid.IsSlotLocked(i)) remaining[name] = Math.Max(0, remaining[name] - stack.count);
                else unlocked.Add(i);
            }
            foreach (int i in unlocked)
            {
                var stack = grid[i];
                string name = stack.itemValue.ItemClass.GetItemName();
                int keep = Math.Min(stack.count, remaining[name]);
                remaining[name] -= keep;
                if (stock != null && RawItems.TryGetValue(name, out var material))
                {
                    stock.Unlocked[material] += stack.count;
                    stock.Auto[material] += stack.count - keep;
                }
                if (stack.count > keep) yield return new Source(box, grid, i, keep);
            }
        }

        internal static IEnumerable<Source> CraftSupplies(TileEntityComposite box, ItemStackGrid grid,
            HashSet<string> ingredients)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                var stack = grid[i];
                if (stack == null || stack.IsEmpty() || grid.IsSlotLocked(i)) continue;
                var value = stack.itemValue;
                var name = value.ItemClass.GetItemName();
                if (!ingredients.Contains(name) && (box == null || (name != "resourceCoal" && name != "resourceWood"))) continue;
                if (value.HasMods() || value.HasQuality || value.Metadata?.Count > 0) continue;
                yield return new Source(box, grid, i, 0, ingredientOnly: box == null);
            }
        }

        internal static string Replenish(World world, EntityPlayerLocal player, int reservePercent,
            HashSet<TileEntityWorkstation> lit, WorkshopBase site)
        {
            if (!site.Ready(world)) return "Base chunks loading";
            var stations = new Dictionary<Forge, TileEntityWorkstation>();
            var bins = new Dictionary<string, List<Source>>();
            var stock = SmallBatches.Materials.ToDictionary(m => m, m => 0L);
            foreach (var tile in InOrder(world, player, site))
            {
                if (tile.IsUserAccessing()) continue;
                if (tile is TileEntityWorkstation stove && !IsForge(stove) &&
                    site.FinishedFire(stove, stove.Queue?.Any(j => j?.Recipe != null && j.Multiplier > 0) == true))
                {
                    stove.IsBurning = false;
                    stove.UpdateLightState(world, stove.blockValue);
                    stove.UpdateVisible();
                }
                if (tile is TileEntityWorkstation station && IsForge(station))
                {
                    var queue = (station.Queue ?? Array.Empty<RecipeQueueItem>())
                        .Where(j => j?.Recipe != null && j.Multiplier > 0);
                    var forge = ReadForge(station, QueueSeconds(queue), MeltSeconds(station));
                    if (forge.Unavailable == null) stations.Add(forge, station);
                }
                else if (tile is TileEntityComposite box && box.PlayerPlaced && box.LocalPlayerIsOwner)
                {
                    var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                    if (grid == null) continue;
                    foreach (var source in Supplies(box, grid, reservePercent))
                    {
                        string name = grid[source.Index].itemValue.ItemClass.GetItemName();
                        if (!bins.TryGetValue(name, out var sources)) bins[name] = sources = new List<Source>();
                        sources.Add(source);
                        if (RawItems.TryGetValue(name, out var m)) stock[m] += source.Available;
                    }
                }
            }

            var orders = LoadOrder.Plan(stations.Keys.ToList(), stock);
            int waiting = 0, running = 0;
            foreach (var pair in orders)
            {
                var forge = pair.Key;
                var station = stations[forge];
                var order = pair.Value;
                if (station.IsUserAccessing()) continue;
                if (order.Finish <= 0 && forge.Queue <= 0)
                {
                    bool finished = site.FinishedFire(station, false);
                    if ((lit.Remove(station) || finished) && station.IsBurning)
                    {
                        station.IsBurning = false;
                        station.UpdateLightState(world, station.blockValue);
                        station.UpdateVisible();
                    }
                    continue;
                }
                if (order.Finish <= 0 && !lit.Contains(station)) continue;
                var transfer = new ForgeTransfer(bins);
                foreach (var input in order.Inputs)
                {
                    int added = transfer.Move(ItemNames[input.Value.Material], input.Value.Count,
                        station.Input, input.Key);
                    if (added != input.Value.Count)
                        throw new InvalidOperationException("Input changed at " + forge.Name);
                }

                double need = order.FuelNeeded(forge);
                foreach (var name in new[] { "resourceCoal", "resourceWood" })
                {
                    if (need <= 0) break;
                    int seconds = ItemClass.GetFuelValue(ItemClass.GetItem(name, false));
                    int requested = LoadOrder.FuelItems(need, seconds, int.MaxValue);
                    int added = transfer.Move(name, requested, station.Fuel);
                    need -= added * seconds;
                }
                if (need > 0) waiting++;
                if (forge.Fuel <= 0 && transfer.FuelAdded == 0) continue;
                bool ignite = !station.IsBurning;
                if (transfer.Count > 0 || ignite)
                {
                    transfer.Apply(station, ignite);
                    if (ignite) lit.Add(station);
                    string additions = string.Join(", ", order.Inputs.Values.Select(i => $"{i.Material} +{i.Count}"));
                    UnityEngine.Debug.Log($"[Workshop] {forge.Name} {additions} | fuel +{transfer.FuelAdded}, ignition {ignite}");
                    if (ignite)
                    {
                        station.UpdateLightState(world, station.blockValue);
                        station.UpdateVisible();
                    }
                }
                running++;
            }
            return $"{running}/{stations.Count} working" + (waiting > 0 ? $"   {waiting} short fuel" : "");
        }

        internal sealed class Source : IEquatable<Source>
        {
            // Overlapping scans and backpack views can describe the same physical slot.
            public bool Equals(Source other) => other != null && ReferenceEquals(Grid, other.Grid) && Index == other.Index;
            public override bool Equals(object other) => Equals(other as Source);
            public override int GetHashCode() => Grid.GetHashCode() ^ Index;

            public readonly TileEntityComposite Box;
            public readonly ItemStackGrid Grid;
            public readonly int Index, Keep;
            public readonly bool IngredientOnly;
            public int Available => Grid[Index].count - Keep;

            public Source(TileEntityComposite box, ItemStackGrid grid, int index, int keep, bool ingredientOnly = false)
            {
                Box = box;
                Grid = grid;
                Index = index;
                Keep = keep;
                IngredientOnly = ingredientOnly;
            }
        }

        // A transfer never crosses a frame. Source grids own their stacks, so use
        // the grid setter and distinct clones for the forge and for rollback.
        internal sealed class ForgeTransfer
        {
            readonly Dictionary<string, List<Source>> bins;
            readonly Dictionary<Source, int> taken = new Dictionary<Source, int>();
            readonly Dictionary<(ItemStack[] Slots, int Index), ItemStack> deposits =
                new Dictionary<(ItemStack[], int), ItemStack>();
            public int Count { get; private set; }
            public int FuelAdded { get; private set; }

            public ForgeTransfer(Dictionary<string, List<Source>> bins) => this.bins = bins;

            public ForgeTransfer Copy(Dictionary<string, List<Source>> scope = null)
            {
                var trial = new ForgeTransfer(scope ?? bins);
                foreach (var entry in taken) trial.taken.Add(entry.Key, entry.Value);
                foreach (var entry in deposits) trial.deposits.Add(entry.Key, entry.Value);
                return trial;
            }

            public double PlannedFuel(ItemStack[] fuel)
            {
                double seconds = 0;
                foreach (var entry in deposits)
                    if (entry.Key.Slots == fuel)
                        seconds += (entry.Value.count - (fuel[entry.Key.Index]?.count ?? 0)) *
                            (double)ItemClass.GetFuelValue(entry.Value.itemValue);
                return seconds;
            }

            public long Available(ItemStack ingredient)
            {
                if (!bins.TryGetValue(ingredient.itemValue.ItemClass.GetItemName(), out var sources)) return 0;
                long available = 0;
                foreach (var source in sources)
                {
                    var stack = source.Grid[source.Index];
                    if (stack.IsEmpty() || !ingredient.itemValue.EqualsForMerging(stack.itemValue)) continue;
                    taken.TryGetValue(source, out int used);
                    available += Math.Max(0, source.Available - used);
                }
                return available;
            }

            public bool Take(ItemStack ingredient, int crafts)
            {
                int need = checked(ingredient.count * crafts);
                if (!bins.TryGetValue(ingredient.itemValue.ItemClass.GetItemName(), out var sources)) return false;
                foreach (var source in sources)
                {
                    var stack = source.Grid[source.Index];
                    if (stack.IsEmpty() || !ingredient.itemValue.EqualsForMerging(stack.itemValue)) continue;
                    taken.TryGetValue(source, out int used);
                    int amount = Math.Min(need, source.Available - used);
                    if (amount <= 0) continue;
                    taken[source] = used + amount;
                    need -= amount;
                    if (need == 0) return true;
                }
                return false;
            }

            public int Move(string name, int requested, ItemStack[] slots, int? input = null)
            {
                if (requested <= 0 || !bins.TryGetValue(name, out var sources)) return 0;
                int moved = 0;
                foreach (var source in sources)
                {
                    var stack = source.Grid[source.Index];
                    if (source.IngredientOnly || stack.IsEmpty() || stack.itemValue.ItemClass.GetItemName() != name) continue;
                    taken.TryGetValue(source, out int used);
                    for (int i = input ?? 0; i < slots.Length && used < source.Available; i++)
                    {
                        if (input.HasValue && i != input.Value) break;
                        if (!deposits.TryGetValue((slots, i), out var dest)) dest = slots[i];
                        bool empty = dest == null || dest.IsEmpty();
                        if (!empty && !dest.itemValue.EqualsForMerging(stack.itemValue)) continue;
                        int held = empty ? 0 : dest.count;
                        int amount = Math.Min(Math.Min(requested - moved, source.Available - used),
                            stack.itemValue.ItemClass.MaxCount - held);
                        if (amount <= 0) continue;
                        var next = (empty ? stack : dest).Clone();
                        next.count = held + amount;
                        deposits[(slots, i)] = next;
                        taken[source] = used += amount;
                        moved += amount;
                        Count += amount;
                        if (!input.HasValue) FuelAdded += amount;
                        if (moved == requested) return moved;
                    }
                }
                return moved;
            }

            public List<(Action, Action)> SlotChanges()
            {
                var writes = new List<(Action, Action)>();
                foreach (var entry in taken)
                {
                    var source = entry.Key;
                    if (source.Grid.IsSlotLocked(source.Index)) throw new InvalidOperationException("Storage slot locked");
                    var before = source.Grid.GetItemClone(source.Index);
                    var after = before.Clone();
                    after.count -= entry.Value;
                    if (after.count < source.Keep) throw new InvalidOperationException("Storage count changed");
                    writes.Add((() => source.Grid[source.Index] = after, () => source.Grid[source.Index] = before));
                }
                foreach (var entry in deposits)
                {
                    var (slots, index) = entry.Key;
                    var before = slots[index];
                    writes.Add((() => slots[index] = entry.Value, () => slots[index] = before));
                }
                return writes;
            }

            public List<(Action, Action)> StorageChanges()
            {
                var boxes = taken.Keys.Select(s => s.Box).Where(b => b != null).Distinct().ToArray();
                if (boxes.Any(b => !Report.CanInspect(b.PlayerPlaced,
                        b.LocalPlayerIsOwner, b.IsUserAccessing())))
                    throw new InvalidOperationException("Storage or forge unavailable");
                var writes = SlotChanges();
                foreach (var box in boxes)
                    writes.Add((box.SetModified, box.SetModified));
                return writes;
            }

            public void Apply(TileEntityWorkstation station, bool ignite)
            {
                if (station.IsUserAccessing()) throw new InvalidOperationException("Forge unavailable");
                var writes = StorageChanges();
                if (ignite)
                {
                    var priorTick = station.lastTickTime;
                    writes.Add((station.ResetTickTime, () => station.lastTickTime = priorTick));
                    writes.Add((() => station.IsBurning = true, () => station.IsBurning = false));
                }
                else writes.Add((station.SetModified, station.SetModified));
                Transfers.Commit(writes);
            }
        }
    }
}
