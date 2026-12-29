using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Workshop;

class ForgeInventory
{
    static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
    }

    static ItemStack Stack(int type, int count) =>
        new ItemStack(new ItemValue(0, false) { type = type }, count);

    static void Main()
    {
        // The game normally fills this registry from XML during world startup.
        string[] names = { "", "resourceScrapIron", "resourceCoal", "resourceWood", "resourceForgedIron" };
        ItemClass.list = new ItemClass[names.Length];
        ItemClass.MaxStackSizeModifier = 1;
        for (int i = 1; i < names.Length; i++)
        {
            var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
            item.pName = names[i];
            item.Stacknumber = new DataItem<int>(6000);
            ItemClass.list[i] = item;
        }
        var grid = new ItemStackGrid { items = new[] {
            Stack(1, 30), Stack(1, 40), Stack(2, 2), Stack(3, 8), Stack(4, 20), Stack(1, 80) } };
        grid.SetSlotLocks(new PackedBoolArray(6));
        grid.SetLocked(5, true);
        var bins = Survey.Supplies(grid).GroupBy(i => grid[i].itemValue.ItemClass.GetItemName())
            .ToDictionary(g => g.Key, g => g.Select(i => new Survey.Source(null, grid, i)).ToList());
        Check(bins.Count == 3 && bins[names[1]].Count == 2, "Locked or finished items eligible");
        var inputs = new[] { Stack(1, 12), ItemStack.Empty };
        var fuel = new[] { Stack(2, 1), ItemStack.Empty };
        var transfer = new Survey.ForgeTransfer(bins);
        Check(transfer.Move(names[1], 50, inputs, 0) == 50, "Split withdrawal");
        Check(transfer.Move(names[1], 50, inputs, 1) == 20, "Double-spent raw items");
        Check(transfer.Move(names[2], 3, fuel) == 2 && transfer.Move(names[3], 1, fuel) == 1,
            "Coal and wood fallback");
        Check(inputs[0].count == 12 && grid[0].count == 30, "Changed inventory during planning");
        var changes = transfer.SlotChanges();
        changes.Add((() => throw new InvalidOperationException("notification"), () => {}));
        try { Transfers.Commit(changes); throw new Exception("Accepted failed write"); }
        catch (AggregateException) {}
        Check(grid[0].count == 30 && grid[1].count == 40 && grid[2].count == 2 && grid[3].count == 8 &&
            inputs[0].count == 12 && inputs[1].IsEmpty() && fuel[0].count == 1 && fuel[1].IsEmpty(), "Rollback");
        Transfers.Commit(transfer.SlotChanges());
        Check(grid[0].IsEmpty() && grid[1].IsEmpty() && grid[2].IsEmpty() && grid[3].count == 7 &&
            grid[4].count == 20 && grid[5].count == 80 && inputs[0].count == 62 && inputs[1].count == 20 &&
            fuel[0].count == 3 && fuel[1].count == 1 && fuel[1].itemValue.type == 3, "Inventory mismatch");
        Console.WriteLine("Game grid transfers, locked slots, mixed fuels and rollback passed.");
    }
}
