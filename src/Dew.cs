using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed partial class DewCollector
    {
        internal const string Jar = "drinkJarEmpty";
        public readonly string Name;
        public readonly StorageGrid Fuel, Output;
        public readonly bool Busy;
        public int Loaded, Stored;
        public int Jars => Fuel == null ? 0 : Fuel.Before.Where(IsJar).Sum(s => s.count);
        public int Water => Output == null ? 0 : Output.Before.Where(IsWater).Sum(s => s.count);
        static bool IsJar(ItemStack stack) => StorageGrid.Plain(stack) && stack.itemValue.ItemClass.GetItemName() == Jar;
        static bool IsWater(ItemStack stack) => StorageGrid.Plain(stack) &&
            (stack.itemValue.ItemClass.GetItemName() == "drinkJarRiverWater" ||
             stack.itemValue.ItemClass.GetItemName() == "drinkJarBoiledWater");

        public DewCollector(string name, TileEntityCollector tile, bool busy)
        {
            Name = name;
            Busy = busy;
            if (busy) return;
            // These grids wrap the live slots. Only finished output stacks move.
            StorageGrid Slots(ItemStack[] items, Action notify)
            {
                var grid = new ItemStackGrid { items = items };
                grid.SetSlotLocks(new PackedBoolArray(items.Length));
                return new StorageGrid(grid, name, notify);
            }
            Fuel = Slots(tile.FuelSlots, () =>
            {
                tile.FuelSlots = ItemStack.Clone(tile.FuelSlots);
                tile.SetModified();
            });
            Output = Slots(tile.Items, tile.SetModified);
        }

        public static void Transfer(List<DewCollector> rows, List<StorageGrid> boxes, StashMode mode, bool apply)
        {
            var free = rows.Where(r => !r.Busy).ToList();
            // Give every collector one jar before supplying a second for double yields.
            for (int target = 1; target <= 2; target++)
            foreach (var row in free)
            {
                if (row.Jars + row.Loaded >= target) continue;
                int slot = Array.FindIndex(row.Fuel.After, s => IsJar(s) && s.count < s.itemValue.ItemClass.MaxCount);
                if (slot < 0) slot = Array.FindIndex(row.Fuel.After, s => s.IsEmpty());
                if (slot < 0) continue;
                foreach (var box in boxes)
                {
                    int source = Array.FindIndex(box.After, IsJar);
                    while (source >= 0 && box.Locked[source]) source = Array.FindIndex(box.After, source + 1, IsJar);
                    if (source < 0 || InventoryPlan.Move(box, source, row.Fuel, slot, 1) == 0) continue;
                    row.Loaded++;
                    break;
                }
            }
            foreach (var row in free)
            for (int i = 0; i < row.Output.Before.Length; i++)
            {
                var stack = row.Output.Before[i];
                if (!IsWater(stack)) continue;
                var line = new InventoryLine { Name = stack.itemValue.ItemClass.GetItemName() };
                InventoryPlan.Stash(row.Output, i, boxes, mode, line, stack.count);
                row.Stored += line.Moved;
            }
            if (!apply || !free.Any(r => r.Stored + r.Loaded > 0)) return;
            var writes = new List<(Action, Action)>();
            foreach (var box in boxes) box.Prepare(writes);
            foreach (var row in free)
            {
                row.Fuel.Prepare(writes);
                row.Output.Prepare(writes);
            }
            Transfers.Commit(writes);
        }
    }
}
