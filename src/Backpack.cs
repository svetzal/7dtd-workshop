using System;
using System.Collections.Generic;

namespace Workshop
{
    internal static class Backpack
    {
        // Only plan changes against clones. The native setters notify the tray and backpack owners.
        public static int Collect(TileEntityWorkstation tile, ItemStackGrid bag, Recipe recipe,
            int[] protectedCounts, int limit)
        {
            var before = tile.Output;
            var tray = ItemStack.Clone(before);
            var deposits = new Dictionary<int, ItemStack>();
            int moved = 0;
            for (int slot = 0; slot < tray.Length && moved < limit; slot++)
            {
                var source = tray[slot];
                if (source == null || source.IsEmpty() || source.itemValue.type != recipe.itemValueType) continue;
                var value = source.itemValue;
                if (value.HasQuality && value.Quality != recipe.craftingTier) continue;
                if (value.HasMods() || value.Metadata?.Count > 0) continue;
                int available = Math.Min(source.count - protectedCounts[slot], limit - moved);
                // Prefer filling matching stacks before opening new slots.
                for (int pass = 0; pass < 2 && available > 0; pass++)
                for (int i = 0; i < bag.Length && available > 0; i++)
                {
                    if (bag.IsSlotLocked(i)) continue;
                    if (!deposits.TryGetValue(i, out var dest)) dest = bag[i];
                    bool empty = dest.IsEmpty();
                    if (empty != (pass == 1) || !source.CanMoveTo(bag.StackLocation, i)) continue;
                    if (!empty && (value.HasQuality || !value.EqualsForMerging(dest.itemValue))) continue;
                    int held = empty ? 0 : dest.count;
                    int amount = Math.Min(available, (value.HasQuality ? 1 : value.ItemClass.MaxCount) - held);
                    if (amount <= 0) continue;
                    var next = (empty ? source : dest).Clone();
                    next.count = held + amount;
                    deposits[i] = next;
                    source.count -= amount;
                    moved += amount;
                    available -= amount;
                }
                if (source.count == 0) tray[slot] = ItemStack.Empty;
            }
            if (moved == 0) return 0;
            var writes = new List<(Action, Action)> { (() => tile.Output = tray, () => tile.Output = before) };
            foreach (var entry in deposits)
            {
                int index = entry.Key;
                var previous = bag.GetItemClone(index);
                writes.Add((() => bag[index] = entry.Value, () => bag[index] = previous));
            }
            Transfers.Commit(writes);
            return moved;
        }
    }
}
