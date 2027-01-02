using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    // All planning uses private grid copies. The live slots are written only on confirmation.
    internal sealed class LoadoutExchange
    {
        readonly StorageGrid belt, bag;
        readonly StorageGrid[] grids;
        readonly List<StorageGrid> boxes;
        readonly Func<string, string> label;
        readonly Loadout target;
        readonly bool spend;
        readonly Func<ItemValue, int> durability;
        readonly SavedItem[] assignments;
        readonly Dictionary<string, EquipmentTarget> equipment;
        readonly HashSet<(StorageGrid Grid, int Slot)> reserved = new HashSet<(StorageGrid, int)>();
        public readonly Dictionary<string, int> Missing = new Dictionary<string, int>();
        public readonly Dictionary<int, int> BeltNeeds = new Dictionary<int, int>();

        void Short(int slot, int count)
        {
            string name = assignments[slot].Name;
            BeltNeeds.Add(slot, count);
            Missing.TryGetValue(name, out int previous);
            Missing[name] = previous + count;
        }

        public readonly List<string> Preview = new List<string>();
        public string Blocker;
        public string RepairIssue { get; private set; }
        public int Changes { get; private set; }
        public string TransferSummary { get; }
        public readonly List<string> EquipmentChanges = new List<string>();
        public readonly List<string> Restocked = new List<string>();

        public LoadoutExchange(Loadout target, StorageGrid belt, StorageGrid bag, List<StorageGrid> boxes,
            StashMode mode, Func<string, string> label, bool spend = true, StorageGrid vehicle = null,
            Func<ItemValue, int> durability = null)
        {
            this.spend = spend;
            this.durability = durability;
            this.belt = belt;
            this.bag = bag;
            this.boxes = boxes;
            this.target = target;
            this.label = label;
            equipment = target.Equipment.ToDictionary(p => p.Key, p => p.Value.Copy());
            assignments = (SavedItem[])target.Belt.Clone();
            grids = new[] { belt, bag }.Concat(boxes).ToArray();
            if (grids.Select(g => g.Grid).Distinct().Count() != grids.Length)
                throw new InvalidOperationException("Duplicate inventory. Refresh.");
            if (assignments.Length > 0 && assignments.Length != belt.Before.Length)
                Blocker = "Toolbelt size changed. Capture the loadout again.";
            if (Blocker == null) Arrange();
            if (Blocker != null) return;
            var stash = new InventoryPlan(bag, boxes, false, mode, true, target, belt: belt);
            int stashed = stash.Total;
            // Cargo can supply the backpack via storage, but never receives displaced gear.
            if (vehicle != null)
            {
                if (grids.Any(g => g.Grid == vehicle.Grid)) throw new InvalidOperationException("Duplicate vehicle inventory.");
                grids = grids.Append(vehicle).ToArray();
                stashed += new InventoryPlan(vehicle, boxes, false, mode, false, target).Total;
            }
            int packed = PackEquipment();
            var refill = new InventoryPlan(bag, boxes, true, mode, true, target);
            foreach (var line in refill.Lines.Where(l => l.Moved > 0).OrderByDescending(l => l.Moved))
                Restocked.Add($"{line.Moved:N0} {label(line.Name)}");
            TransferSummary = $"Stashed {stashed:N0}. Restocked {refill.Total + packed:N0}.";
            foreach (var line in refill.Lines.Where(l => l.Held + l.Moved < target.Keep[l.Name]))
            {
                if (line.Missing > 0 && spend && target.CraftMissing)
                {
                    Missing.TryGetValue(line.Name, out int previous);
                    Missing[line.Name] = previous + line.Missing;
                }
                else Preview.Add($"{label(line.Name)}   /   {line.Note}");
            }
            foreach (var line in stash.Lines.Where(l => l.Note == "No matching storage" || l.Note?.StartsWith("No space") == true))
                Preview.Add($"{label(line.Name)}   /   {line.Note}");
            foreach (var grid in grids)
            for (int i = 0; i < grid.After.Length; i++)
            {
                if (StorageGrid.Same(grid.Before[i], grid.After[i])) continue;
                Changes++;
                if (grid == belt)
                {
                    bool repaired = !grid.After[i].IsEmpty() && !grid.Before[i].IsEmpty() &&
                        grid.Before[i].itemValue.type == grid.After[i].itemValue.type &&
                        grid.Before[i].itemValue.Quality == grid.After[i].itemValue.Quality &&
                        grid.Before[i].itemValue.UseTimes > grid.After[i].itemValue.UseTimes;
                    EquipmentChanges.Add($"Toolbelt #{i + 1}   /   {Describe(grid.After[i])}" +
                        (repaired ? "   /   Less wear" : ""));
                }
                Preview.Add($"{grid.Label} #{i + 1}    {Describe(grid.Before[i])}  >  {Describe(grid.After[i])}");
            }
        }

        int PackEquipment()
        {
            int packed = 0;
            foreach (var pair in target.Equipment)
            {
                var candidates = grids.Skip(1).SelectMany(grid => Enumerable.Range(0, grid.After.Length)
                    .Where(i => (grid == bag || !grid.Locked[i]) && StorageGrid.SingleSlot(grid.After[i]) &&
                        grid.After[i].itemValue.ItemClass.GetItemName() == pair.Key)
                    .Select(i => (Grid: grid, Slot: i))).ToArray();
                var choices = pair.Value.Select(pair.Key, candidates.Select(c => c.Grid.After[c.Slot]).ToArray(),
                    candidates.Select(c => c.Grid.Locked[c.Slot]).ToArray()).ToList();
                foreach (var choice in choices) reserved.Add(candidates[choice.Slot]);
                if (choices.Count < pair.Value.Count)
                    Preview.Add($"{label(pair.Key)}   /   Short {pair.Value.Count - choices.Count}   /   Check storage and slot locks");
                foreach (var choice in choices)
                {
                    var source = candidates[choice.Slot];
                    int slot = source.Slot;
                    bool retrieved = source.Grid != bag;
                    if (retrieved)
                    {
                        var stack = source.Grid.After[slot];
                        // A full pack can exchange a lower-ranked copy for the chosen one.
                        slot = Enumerable.Range(0, bag.After.Length).Where(i => !bag.Locked[i] &&
                            !reserved.Contains((bag, i)) && Fits(stack, bag, i) &&
                            (bag.After[i].IsEmpty() || (bag.After[i].itemValue.type == stack.itemValue.type &&
                            Fits(bag.After[i], source.Grid, source.Slot))))
                            .OrderBy(i => bag.After[i].IsEmpty()).DefaultIfEmpty(-1).First();
                        if (slot < 0)
                        {
                            Preview.Add($"Free a backpack slot for {Describe(stack)}.");
                            continue;
                        }
                        source.Grid.After[source.Slot] = bag.After[slot];
                        bag.After[slot] = stack;
                        reserved.Add((bag, slot));
                        packed++;
                    }
                    if (spend && target.Upgrades)
                    {
                        if (!bag.Locked[slot]) Upgrade(bag, slot, choice.Pin);
                        else if (NeedsRepair(bag.After[slot].itemValue, durability))
                            SkipRepair($"Unlock backpack #{slot + 1} to repair {label(pair.Key)}.");
                    }
                    if (retrieved) Restocked.Add($"1 {Describe(bag.After[slot])}");
                    else if (!StorageGrid.Same(bag.Before[slot], bag.After[slot]))
                        EquipmentChanges.Add($"Backpack #{slot + 1}   /   {Describe(bag.After[slot])} updated");
                }
            }
            return packed;
        }

        string Describe(ItemStack stack)
        {
            if (stack.IsEmpty()) return "Empty";
            var item = stack.itemValue;
            return label(item.ItemClass.GetItemName()) + (item.HasQuality ? $" Q{item.Quality}" : $" x{stack.count}");
        }

        IEnumerable<(StorageGrid Grid, int Slot)> Sources(int? after = null)
        {
            foreach (var grid in grids)
            for (int i = 0; i < grid.After.Length; i++)
            {
                // Earlier unassigned slots may still hold an item needed later.
                if (grid == belt && (!after.HasValue || i == after.Value || (i < after.Value && assignments[i] != null))) continue;
                if (!grid.Locked[i] && !grid.After[i].IsEmpty() && !grid.After[i].itemValue.ItemClass.IsQuestItem)
                    yield return (grid, i);
            }
        }

        internal static bool Exact(ItemStack stack, SavedItem wanted) => !stack.IsEmpty() &&
            stack.itemValue.ItemClass.GetItemName() == wanted.Name &&
            (StorageGrid.Plain(stack) || (stack.itemValue.Seed == wanted.Seed && stack.itemValue.Quality == wanted.Quality));

        internal static bool Fits(ItemStack stack, StorageGrid grid, int slot) =>
            stack.IsEmpty() || stack.CanMoveTo(grid.Grid.StackLocation, slot);

        void Arrange()
        {
            for (int i = 0; i < assignments.Length; i++)
            {
                var wanted = assignments[i];
                if (wanted == null) continue;
                var current = belt.After[i];
                if (BeltUpgrades.Better(target, wanted, current))
                {
                    Preview.Add($"Toolbelt #{i + 1}   /   Keep equipped {label(wanted.Name)} Q{current.itemValue.Quality}");
                    continue;
                }
                if (belt.Locked[i] || (!current.IsEmpty() && current.itemValue.ItemClass.IsQuestItem))
                {
                    if (!Exact(current, wanted) || current.count != wanted.Count)
                    { Blocker = $"Toolbelt #{i + 1} is protected."; return; }
                    continue;
                }
                if (!Exact(current, wanted))
                {
                    var source = Sources(i).FirstOrDefault(s => Exact(s.Grid.After[s.Slot], wanted) &&
                        Fits(s.Grid.After[s.Slot], belt, i) && Fits(current, s.Grid, s.Slot));
                    if (source.Grid == null)
                    {
                        if (spend && target.CraftMissing && wanted.Quality == 0)
                        {
                            Short(i, wanted.Count);
                            continue;
                        }
                        Preview.Add($"Toolbelt #{i + 1} needs {label(wanted.Name)}" +
                            (wanted.Quality > 0 ? $" Q{wanted.Quality} (saved item)" : ""));
                        continue;
                    }
                    if (current.IsEmpty() && StorageGrid.Plain(source.Grid.After[source.Slot]))
                        InventoryPlan.Move(source.Grid, source.Slot, belt, i, wanted.Count);
                    else
                    {
                        belt.After[i] = source.Grid.After[source.Slot];
                        source.Grid.After[source.Slot] = current;
                    }
                }
                if (StorageGrid.Plain(belt.After[i]))
                {
                    foreach (var source in Sources(i))
                    {
                        if (belt.After[i].count >= wanted.Count) break;
                        if (StorageGrid.Plain(source.Grid.After[source.Slot]))
                            InventoryPlan.Move(source.Grid, source.Slot, belt, i, wanted.Count - belt.After[i].count);
                    }
                    if (belt.After[i].count < wanted.Count)
                    {
                        if (!spend || !target.CraftMissing)
                            Preview.Add($"Toolbelt #{i + 1} needs {wanted.Count - belt.After[i].count} more {label(wanted.Name)}");
                        else Short(i, wanted.Count - belt.After[i].count);
                    }
                }
            }

            for (int i = 0; i < assignments.Length; i++)
            {
                var stack = belt.After[i];
                if (stack.IsEmpty()) continue;
                // Keep the current item until the requested replacement is available.
                if (assignments[i] != null && !Exact(stack, assignments[i])) continue;
                int excess = stack.count - (assignments[i]?.Count ?? 0);
                if (excess <= 0) continue;
                if (belt.Locked[i] || stack.itemValue.ItemClass.IsQuestItem)
                { Blocker = $"Toolbelt #{i + 1} is protected."; return; }
                foreach (var grid in grids.Skip(1))
                {
                    for (int pass = 0; pass < 2 && excess > 0; pass++)
                    for (int slot = 0; slot < grid.After.Length && excess > 0; slot++)
                    {
                        if (grid.Locked[slot] || grid.After[slot].IsEmpty() != (pass == 1)) continue;
                        excess -= InventoryPlan.Move(belt, i, grid, slot, excess);
                    }
                    if (excess == 0) break;
                }
                if (excess > 0) { Blocker = $"Make room for {Describe(stack)}."; return; }
            }
            if (!spend || !target.Upgrades) return;
            for (int i = 0; i < assignments.Length; i++)
            {
                var stack = belt.After[i];
                if (assignments[i] == null || !Exact(stack, assignments[i]) || !stack.itemValue.HasQuality ||
                    stack.itemValue.ItemClass.IsQuestItem) continue;
                if (!belt.Locked[i]) Upgrade(belt, i);
                else if (NeedsRepair(stack.itemValue, durability))
                    SkipRepair($"Toolbelt #{i + 1} is locked. Unlock it to repair {Describe(stack)}.");
            }
        }

        void SkipRepair(string reason)
        {
            RepairIssue ??= reason;
            Preview.Add(reason);
        }

        internal static bool CanTransferParts(ItemValue old, ItemValue next) =>
            !(next.HasMods() || next.HasCosmetics() ||
                    Enumerable.Range(0, old.ModificationCount).Any(i => i >= next.ModificationCount && old.GetModification(i)?.IsEmpty() == false) ||
                    Enumerable.Range(0, old.CosmeticModCount).Any(i => i >= next.CosmeticModCount && old.GetCosmeticMod(i)?.IsEmpty() == false));

        internal static int TransferParts(ItemValue old, ItemValue next)
        {
            int moved = 0;
            for (int i = 0; i < old.ModificationCount; i++)
            {
                var mod = old.GetModification(i);
                if (mod == null || mod.IsEmpty()) continue;
                next.SetModification(i, mod);
                old.SetModification(i, ItemValue.None);
                moved++;
            }
            for (int i = 0; i < old.CosmeticModCount; i++)
            {
                var mod = old.GetCosmeticMod(i);
                if (mod == null || mod.IsEmpty()) continue;
                next.SetCosmeticMod(i, mod);
                old.SetCosmeticMod(i, ItemValue.None);
                moved++;
            }
            return moved;
        }

        void Upgrade(StorageGrid destination, int slot, int pin = -1)
        {
            var original = destination.After[slot];
            var old = original.itemValue;
            string reason = null;
            foreach (var source in Sources()
                .Where(s => s.Grid.After[s.Slot].itemValue.type == old.type &&
                            s.Grid.After[s.Slot].itemValue.Quality > old.Quality &&
                            !reserved.Contains(s) && !target.WantsEquipment(s.Grid.After[s.Slot]))
                .OrderByDescending(s => s.Grid.After[s.Slot].itemValue.Quality)
                .ThenBy(s => s.Grid.After[s.Slot].itemValue.UseTimes))
            {
                var replacement = source.Grid.After[source.Slot];
                var next = replacement.itemValue;
                if (destination == belt && (source.Grid == bag ||
                    assignments[slot].Declined == BeltUpgrades.Identity(next))) continue;
                if (!Fits(replacement, destination, slot) || !Fits(original, source.Grid, source.Slot) ||
                    original.count != 1 || replacement.count != 1) continue;
                if (!CanTransferParts(old, next))
                { reason ??= "Upgrade has mods or too few slots"; continue; }
                var problem = Repair(replacement);
                if (problem != null) { reason ??= problem; continue; }
                int moved = TransferParts(old, next);
                Preview.Add($"{destination.Label} Upgrade #{slot + 1}   /   {Describe(original)} to Q{next.Quality}   /   Transfer {moved} mods and dyes");
                source.Grid.After[source.Slot] = original;
                destination.After[slot] = replacement;
                var saved = SavedItem.Capture(replacement);
                if (destination == belt) assignments[slot] = saved;
                else if (pin >= 0) equipment[saved.Name].Specific[pin] = saved;
                return;
            }
            var repair = Repair(original);
            if (repair != null) SkipRepair($"Keep {Describe(original)}   /   {repair}");
            else if (reason != null) Preview.Add($"Keep {Describe(original)}   /   {reason}");
        }

        internal static bool NeedsRepair(ItemValue item, Func<ItemValue, int> durability)
        {
            if (!item.HasQuality || item.ItemClass.IsQuestItem || item.UseTimes <= 0) return false;
            int maximum = durability?.Invoke(item) ?? item.MaxUseTimes;
            return maximum > 0 && item.UseTimes * 2 >= maximum;
        }

        string Repair(ItemStack equipment)
        {
            var next = equipment.itemValue;
            if (!NeedsRepair(next, durability)) return null;
            var tools = next.ItemClass.RepairTools;
            string material = tools?.Length > 0 ? tools[0].Value : null;
            int amount = material == null ? 0 : ItemClass.GetItemClass(material, false)?.RepairAmount?.Value ?? 0;
            if (amount <= 0) return "Unknown repair cost";
            int cost = checked((int)Math.Ceiling(Math.Ceiling(next.UseTimes) / amount));
            var stock = Sources().Where(s => StorageGrid.Plain(s.Grid.After[s.Slot]) &&
                s.Grid.After[s.Slot].itemValue.ItemClass.GetItemName() == material)
                .OrderBy(s => s.Grid == bag).ToList();
            int have = stock.Sum(s => s.Grid.After[s.Slot].count);
            if (have < cost) return $"Repair needs {cost} {label(material)}, have {have}";
            Preview.Add($"Repair {Describe(equipment)}   /   Spend {cost} {label(material)}");
            foreach (var part in stock)
            {
                var stack = part.Grid.After[part.Slot];
                int take = Math.Min(cost, stack.count);
                stack.count -= take;
                if (stack.count == 0) part.Grid.After[part.Slot] = ItemStack.Empty;
                cost -= take;
                if (cost == 0) break;
            }
            next.UseTimes = 0;
            return null;
        }

        internal sealed class PreviewChanged : InvalidOperationException
        {
            public PreviewChanged(string reason) : base(reason + " Nothing moved. Review the updated preview.") {}
        }

        public void Apply(LoadoutExchange fresh, Action save)
        {
            if (Blocker != null || fresh.Blocker != null || target != fresh.target ||
                !Preview.SequenceEqual(fresh.Preview) || grids.Length != fresh.grids.Length)
            {
                // Slot lines may contain private box names and coordinates. Keep them out of failure messages.
                var added = fresh.Preview.Except(Preview).FirstOrDefault(line =>
                    !fresh.grids.Skip(2).Any(grid => line.StartsWith(grid.Label + " #", StringComparison.Ordinal)));
                string reason = added == null ? "Moves or requirements changed." :
                    "Changed: " + string.Join(" ", added.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
                throw new PreviewChanged(fresh.Blocker ?? reason);
            }
            var writes = new List<(Action, Action)>();
            for (int i = 0; i < grids.Length; i++)
            {
                var grid = grids[i];
                var other = fresh.grids[i];
                if (grid.Grid != other.Grid || grid.After.Length != other.After.Length ||
                    !grid.Locked.SequenceEqual(other.Locked) ||
                    !grid.Before.Zip(other.Before, StorageGrid.Same).All(equal => equal) ||
                    !grid.After.Zip(other.After, StorageGrid.Same).All(equal => equal))
                    throw new PreviewChanged("Inventory or slot locks changed.");
                grid.Prepare(writes);
            }
            var previous = target.Belt;
            var previousEquipment = target.Equipment;
            writes.Add((() => { target.Belt = assignments; target.Equipment = equipment; save(); },
                () => { target.Belt = previous; target.Equipment = previousEquipment; }));
            Transfers.Commit(writes);
        }
    }
}
