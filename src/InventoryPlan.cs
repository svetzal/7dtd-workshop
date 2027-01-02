using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal enum StashMode { TopUp, Expand, Overflow }

    internal sealed class StorageGrid
    {
        public readonly ItemStackGrid Grid;
        public readonly string Label;
        public readonly Action Notify;
        public readonly Dictionary<string, Home> Homes;
        public readonly bool Overflow, General;
        public readonly Func<string, string> StashCategory;
        public readonly ItemStack[] Before, After;
        public readonly bool[] Locked;

        public StorageGrid(ItemStackGrid grid, string label, Action notify = null,
            Dictionary<string, Home> homes = null, bool overflow = false, Func<string, string> stashCategory = null, bool general = false)
        {
            Grid = grid;
            Label = label;
            Notify = notify;
            Homes = homes ?? new Dictionary<string, Home>();
            Overflow = overflow;
            General = general && !overflow;
            StashCategory = stashCategory;
            Before = grid.CloneItems();
            After = ItemStack.Clone(Before);
            Locked = Enumerable.Range(0, grid.Length).Select(grid.IsSlotLocked).ToArray();
        }

        public bool HasRoomFor(ItemStack item) => !Overflow && After.Where((stack, i) =>
            stack.IsEmpty() && !Locked[i] && item.CanMoveTo(Grid.StackLocation, i)).Any();

        public bool CanPin(InventoryLine line) => line.PinItem != null && !Overflow &&
            After.Where((stack, i) => !Locked[i] && (!line.TopUp || !stack.IsEmpty()) &&
                InventoryPlan.Capacity(line.PinItem, this, i) > 0).Any();

        public bool FitsRules(InventoryLine[] lines)
        {
            if (Overflow || lines.Length == 0) return false;
            var used = new HashSet<int>();
            foreach (var line in lines)
            {
                int slot = Enumerable.Range(0, After.Length)
                    .Where(i => !Locked[i] && !used.Contains(i) && (!line.TopUp || !After[i].IsEmpty()) &&
                        line.PinItem != null && InventoryPlan.Capacity(line.PinItem, this, i) > 0)
                    .OrderBy(i => After[i].IsEmpty()).DefaultIfEmpty(-1).First();
                if (slot < 0) return false;
                used.Add(slot);
            }
            return true;
        }

        public void PinForStash(StorageMemory memory, string key, InventoryLine[] lines,
            Func<string, IEnumerable<string>> previous = null)
        {
            if (!FitsRules(lines)) throw new InvalidOperationException("Box unavailable. Refresh to review.");
            var replacements = lines.ToDictionary(l => l.Name, l => previous?.Invoke(l.Name).ToArray() ?? Array.Empty<string>());
            foreach (var pair in replacements)
            {
                foreach (string old in pair.Value) memory.Forget(old, pair.Key);
                memory.Pin(key, pair.Key);
            }
            memory.Save();
        }

        public static bool Plain(ItemStack stack) =>
            Eligible(stack, allowLooseMods: false);

        public static bool Storable(ItemStack stack) => Eligible(stack, allowLooseMods: true);

        public static bool SingleSlot(ItemStack stack) =>
            stack != null && !stack.IsEmpty() && stack.count == 1 &&
            !stack.itemValue.IsMod && !stack.itemValue.ItemClass.IsQuestItem && stack.itemValue.ItemClass.MaxCount == 1;

        public static bool Pinnable(ItemStack stack) => Storable(stack) || SingleSlot(stack);

        static bool Eligible(ItemStack stack, bool allowLooseMods)
        {
            if (stack == null || stack.IsEmpty()) return false;
            var value = stack.itemValue;
            return !value.HasMods() && !value.HasCosmetics() && !(value.Metadata?.Count > 0) &&
                !value.ItemClass.IsQuestItem && ((allowLooseMods && value.IsMod) ||
                (!value.HasQuality && value.ItemClass.MaxCount > 1));
        }

        public static bool Same(ItemStack a, ItemStack b) =>
            a.IsEmpty() ? b.IsEmpty() : !b.IsEmpty() && a.count == b.count && a.itemValue.Equals(b.itemValue);

        public void Prepare(List<(Action, Action)> writes)
        {
            if (Grid.Length != Before.Length) throw new InvalidOperationException("Storage size changed");
            int start = writes.Count;
            for (int i = 0; i < Before.Length; i++)
            {
                if (Same(Before[i], After[i])) continue;
                if (!Same(Before[i], Grid[i]) || Locked[i] != Grid.IsSlotLocked(i))
                    throw new InvalidOperationException("Inventory changed. Preview again.");
                int slot = i;
                writes.Add((() => Grid[slot] = After[slot], () => Grid[slot] = Before[slot]));
            }
            if (Notify != null && writes.Count > start) writes.Add((Notify, Notify));
        }
    }

    internal sealed class InventoryLine
    {
        public string Name;
        public int Held;
        public bool FromVehicle, Kept;
        public void Keep(string reason)
        {
            Kept = true;
            Note = reason;
        }
        public int Moved, Combined, Missing;
        public string Note, SlotDetail;
        public ItemStack PinItem;
        public bool TopUp, NeedsBox;
        public readonly List<string> Routes = new List<string>();
    }

    internal sealed class InventoryPlan
    {
        public readonly List<InventoryLine> Lines = new List<InventoryLine>();
        readonly StorageGrid[] grids;
        public int Total => Lines.Sum(l => l.Moved);
        public string CombinedVehicle { get; }
        public int Combined => Lines.Sum(l => l.Combined);

        readonly bool backpackSource;

        public string StashReceipt()
        {
            string Freed(StorageGrid source, string label)
            {
                int slots = source.Before.Where((item, i) => !item.IsEmpty() && source.After[i].IsEmpty()).Count();
                return $"{slots} {label} slot{(slots == 1 ? "" : "s")} freed.";
            }
            string moved = Total == 0 ? "" : $"Stashed {Total:N0} item{(Total == 1 ? "" : "s")}. ";
            if (Combined > 0) moved += $"Combined {Combined:N0} in backpack. ";
            if (moved.Length == 0) return "Nothing to stash.";
            return moved + Freed(grids[0], backpackSource ? "backpack" : "vehicle") +
                (CombinedVehicle == null ? "" : " " + Freed(grids[1], "vehicle"));
        }

        InventoryPlan(List<StorageGrid> boxes, params StorageGrid[] sources)
        {
            grids = sources.Concat(boxes).ToArray();
            if (grids.Select(g => g.Grid).Distinct().Count() != grids.Length)
                throw new InvalidOperationException("Cannot transfer between the same storage slots.");
        }

        public InventoryPlan(StorageGrid cargo, List<StorageGrid> boxes, bool restock, StashMode mode,
            bool backpack, Loadout loadout = null, CategoryFilter filter = null, StorageGrid belt = null) : this(boxes, cargo)
        {
            backpackSource = backpack;
            PlanSource(cargo, boxes, restock, mode, backpack, loadout, filter, belt);
        }

        public InventoryPlan(StorageGrid bag, StorageGrid vehicle, List<StorageGrid> boxes, StashMode mode,
            Loadout loadout, CategoryFilter filter) : this(boxes, bag, vehicle)
        {
            backpackSource = true;
            CombinedVehicle = vehicle.Label;
            // Both sources reserve space in the same projected boxes before any grid is written.
            PlanSource(bag, boxes, false, mode, true, loadout, filter);
            PlanSource(vehicle, boxes, false, mode, false, loadout, filter);
        }

        void PlanSource(StorageGrid cargo, List<StorageGrid> boxes, bool restock, StashMode mode,
            bool backpack, Loadout loadout, CategoryFilter filter, StorageGrid belt = null)
        {
            var active = loadout;
            if (!backpack) loadout = null;
            if (restock && loadout != null)
            {
                foreach (var target in loadout.Keep.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    if (loadout.Limits.Contains(target.Key) || filter?.Include(target.Key) == false) continue;
                    int held = Available(cargo.After, target.Key);
                    var line = new InventoryLine { Name = target.Key, Held = held };
                    Lines.Add(line);
                    int need = target.Value - held;
                    if (need <= 0) { line.Keep("Carry target met"); continue; }
                    for (int pass = 0; pass < 2 && line.Moved < need; pass++)
                    for (int i = 0; i < cargo.After.Length && line.Moved < need; i++)
                    {
                        var stack = cargo.After[i];
                        if (pass == 0 ? !MatchesSupply(stack, target.Key) : cargo.Locked[i] || !stack.IsEmpty()) continue;
                        Restock(cargo, i, boxes, line, need);
                    }
                    if (line.Moved < need)
                    {
                        bool stocked = boxes.Any(box => box.After.Where((s, i) => !box.Locked[i]).Any(s => MatchesSupply(s, target.Key)));
                        if (!stocked) line.Missing = need - line.Moved;
                        line.Note = stocked ? "No compatible backpack space" : $"Short {line.Missing:N0} in storage";
                    }
                }
                return;
            }
            var protectedSlots = new HashSet<int>();
            // Applying the loadout must not stash a tool still awaiting a decision.
            if (belt != null && loadout != null)
                foreach (var offer in new BeltUpgrades(loadout, belt, cargo).Offers)
                    if (!offer.Equipped) protectedSlots.Add(offer.Source);
            if (loadout != null)
                foreach (var pair in loadout.Equipment)
                    foreach (var match in pair.Value.Select(pair.Key, cargo.After, cargo.Locked))
                        protectedSlots.Add(match.Slot);
            for (int slot = 0; slot < cargo.Before.Length; slot++)
            {
                var stack = cargo.After[slot];
                if (stack.IsEmpty()) continue;
                var line = new InventoryLine { Name = stack.itemValue.ItemClass.GetItemName(), Held = stack.count, FromVehicle = !backpack };
                if (filter?.Include(line.Name) == false) continue;
                Lines.Add(line);
                bool single = StorageGrid.SingleSlot(stack);
                if (single) line.SlotDetail = (stack.itemValue.HasQuality ? $"Q{stack.itemValue.Quality}   /   " : "") + $"Slot {slot + 1}";
                if (cargo.Locked[slot] && !(restock && backpack)) line.Keep("Locked slot");
                else if (stack.itemValue.ItemClass.IsQuestItem) line.Keep("Quest item");
                else if (single)
                {
                    if (restock) line.Keep("Restock skips single-slot items");
                    else if (active != null && (active.Belt.Any(item => item != null && LoadoutExchange.Exact(stack, item)) ||
                        protectedSlots.Contains(slot) || (!backpack && active.WantsEquipment(stack))))
                        line.Keep("Carry for " + active.Name);
                    else if (mode == StashMode.TopUp) line.Note = "Select Allow new stacks to use a free slot";
                    else Stash(cargo, slot, boxes, mode, line, 1, single: true);
                }
                else if (!StorageGrid.Storable(stack))
                    line.Note = stack.itemValue.Metadata?.Count > 0 ? "Custom item data" :
                        stack.itemValue.HasMods() || stack.itemValue.HasCosmetics() ? "Modified item" : "Cannot stack this item";
                else if (restock) Restock(cargo, slot, boxes, line, null);
                else
                {
                    int limit = line.Held;
                    if (loadout == null || !loadout.Keep.TryGetValue(line.Name, out int keep))
                    {
                        Stash(cargo, slot, boxes, mode, line, limit);
                        continue;
                    }
                    limit = Math.Min(limit, Available(cargo.After, line.Name) - keep);
                    if (limit > 0) Stash(cargo, slot, boxes, mode, line, limit);

                    // Earlier slots have already offered their excess to storage.
                    if (!stack.IsEmpty() && stack.count < stack.itemValue.ItemClass.MaxCount)
                    {
                        for (int i = 0; i < slot && !stack.IsEmpty(); i++)
                        {
                            if (cargo.Locked[i] || !MatchesSupply(cargo.After[i], line.Name)) continue;
                            int amount = Move(cargo, slot, cargo, i, stack.count);
                            if (amount == 0) continue;
                            line.Combined += amount;
                            line.Routes.Add($"Backpack slot {i + 1} +{amount:N0}   /   Stack {cargo.After[i].count:N0}");
                        }
                    }
                    if (limit <= 0 && line.Combined == 0) line.Keep("Carry for " + loadout.Name);
                }
            }
        }

        static bool MatchesSupply(ItemStack stack, string name) =>
            StorageGrid.Storable(stack) && stack.itemValue.ItemClass.GetItemName() == name;

        internal static int Available(ItemStack[] bag, string name) => bag.Where(s => MatchesSupply(s, name)).Sum(s => s.count);

        internal static int Capacity(ItemStack item, StorageGrid to, int target)
        {
            var dest = to.After[target];
            if (item.IsEmpty() || !item.CanMoveTo(to.Grid.StackLocation, target)) return 0;
            int count = Math.Min(item.count, item.itemValue.ItemClass.MaxCount);
            if (!dest.IsEmpty() && (!StorageGrid.Plain(dest) || !dest.itemValue.EqualsForMerging(item.itemValue) ||
                !dest.CanStackPartlyWith(item, out count))) return 0;
            return count;
        }

        internal static int Move(StorageGrid from, int source, StorageGrid to, int target, int limit)
        {
            var item = from.After[source];
            var dest = to.After[target];
            int count = Math.Min(Capacity(item, to, target), limit);
            if (count <= 0) return 0;
            if (dest.IsEmpty())
            {
                to.After[target] = item.Clone();
                to.After[target].count = count;
            }
            else dest.count += count;
            item.count -= count;
            if (item.count == 0) from.After[source] = ItemStack.Empty;
            return count;
        }

        static void Restock(StorageGrid cargo, int slot, List<StorageGrid> boxes, InventoryLine line, int? target)
        {
            int need = target ?? (line.Held == 0 ? int.MaxValue : cargo.Before[slot].itemValue.ItemClass.MaxCount - line.Held);
            if (need <= 0) { line.Keep("Full"); return; }
            foreach (var box in boxes.OrderByDescending(b => b.Homes.TryGetValue(line.Name, out var home) && home.Pinned))
            {
                int moved = 0;
                for (int i = 0; i < box.After.Length && line.Moved < need; i++)
                {
                    var source = box.After[i];
                    if (box.Locked[i] || !StorageGrid.Storable(source) || source.itemValue.ItemClass.GetItemName() != line.Name) continue;
                    need = target ?? (source.itemValue.ItemClass.MaxCount - line.Held);
                    int amount = Move(box, i, cargo, slot, need - line.Moved);
                    moved += amount;
                    line.Moved += amount;
                }
                if (moved > 0) line.Routes.Add($"{box.Label} +{moved:N0}");
                if (line.Moved == need) { line.Note = null; return; }
            }
            line.Note = line.Moved == 0 ? "No available stock" : $"Short {need - line.Moved:N0} in storage";
        }

        enum Destination { Pinned, Category, Existing, Remembered, General, Overflow, Skip }

        internal static void Stash(StorageGrid cargo, int slot, List<StorageGrid> boxes, StashMode mode, InventoryLine line, int limit, bool single = false)
        {
            string name = line.Name;
            line.PinItem = cargo.Before[slot];
            line.TopUp = mode == StashMode.TopUp;
            var targets = boxes.Select(box =>
            {
                box.Homes.TryGetValue(name, out var home);
                long held = single ?
                    box.Before.Count(s => StorageGrid.SingleSlot(s) && s.itemValue.type == cargo.After[slot].itemValue.type) :
                    box.Before.Where(s => StorageGrid.Storable(s) &&
                    (s.itemValue.IsMod ? s.itemValue.type == cargo.After[slot].itemValue.type :
                        s.itemValue.EqualsForMerging(cargo.After[slot].itemValue))).Sum(s => (long)s.count);
                string category = box.StashCategory?.Invoke(name);
                var group = box.Overflow ? (mode == StashMode.Overflow ? Destination.Overflow : Destination.Skip) :
                    home?.Pinned == true ? Destination.Pinned :
                    category != null && (held > 0 || mode != StashMode.TopUp) ? Destination.Category :
                    box.General && mode != StashMode.TopUp ? Destination.General :
                    held > 0 ? Destination.Existing :
                    home != null && mode != StashMode.TopUp ? Destination.Remembered : Destination.Skip;
                return (Box: box, Group: group, Held: held, Category: category);
            }).Where(t => t.Group != Destination.Skip).OrderBy(t => t.Group)
                .ThenByDescending(t => t.Held).GroupBy(t => t.Group);

            // Use the original box contents for ranking, but fill stacks opened earlier in this plan too.
            bool matched = false;
            foreach (var group in targets)
            for (int pass = single ? 1 : 0; pass < (mode == StashMode.TopUp ? 1 : 2); pass++)
            foreach (var target in group)
            {
                var box = target.Box;
                bool empty = pass == 1;
                matched = true;
                int moved = 0;
                for (int i = 0; i < box.After.Length && line.Moved < limit; i++)
                {
                    if (box.Locked[i] || box.After[i].IsEmpty() != empty) continue;
                    int amount = Move(cargo, slot, box, i, limit - line.Moved);
                    moved += amount;
                    line.Moved += amount;
                }
                if (moved > 0)
                {
                    string reason = group.Key == Destination.Pinned ? "Pinned" :
                        group.Key == Destination.Category ? "Category   /   " + target.Category :
                        group.Key == Destination.Remembered ? "Remembered" :
                        group.Key == Destination.General ? "General storage" :
                        group.Key == Destination.Overflow ? "Overflow" : single ? "Matching item" : "Matching stack";
                    line.Routes.Add($"{box.Label} +{moved:N0}   /   {reason}");
                }
                if (line.Moved == limit) return;
            }
            if (!matched)
            {
                line.Note = "No matching storage";
                line.NeedsBox = !line.TopUp;
                return;
            }
            line.Note = single ? "No free compatible slot in matching boxes" : $"No space for {limit - line.Moved:N0}";
        }

        public bool CanUseGeneral(StorageGrid box) => !box.General && Lines.Any(line =>
            line.NeedsBox && box.HasRoomFor(line.PinItem));

        public (string Before, string After)? ChangeTo(InventoryPlan fresh)
        {
            if (Total != fresh.Total) return ($"{Total:N0} items", $"{fresh.Total:N0} items");
            if (Combined != fresh.Combined) return ($"Combine {Combined:N0}", $"Combine {fresh.Combined:N0}");
            foreach (var line in Lines)
            {
                var next = fresh.Lines.FirstOrDefault(l => l.Name == line.Name && l.FromVehicle == line.FromVehicle);
                if (next == null) continue;
                var removed = line.Routes.Except(next.Routes).FirstOrDefault();
                var added = next.Routes.Except(line.Routes).FirstOrDefault();
                if (removed != null && added != null) return (removed, added);
            }
            return null;
        }

        public bool Matches(InventoryPlan other)
        {
            if (grids.Length != other.grids.Length) return false;
            for (int i = 0; i < grids.Length; i++)
            {
                var a = grids[i];
                var b = other.grids[i];
                if (a.Grid != b.Grid || a.Label != b.Label || a.Before.Length != b.Before.Length) return false;
                for (int j = 0; j < a.Before.Length; j++)
                {
                    if (a.Before[j].count == a.After[j].count && b.Before[j].count == b.After[j].count) continue;
                    if (!StorageGrid.Same(a.Before[j], b.Before[j]) || !StorageGrid.Same(a.After[j], b.After[j]) ||
                        a.Locked[j] != b.Locked[j]) return false;
                }
            }
            return true;
        }

        public void Apply()
        {
            var writes = new List<(Action, Action)>();
            foreach (var grid in grids) grid.Prepare(writes);
            Transfers.Commit(writes);
        }
    }
}
