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
        var menu = new InControl.OneAxisInputControl();
        menu.CommitWithState(true, 1, .016f);
        Check(menu.WasPressed, "Menu binding did not fire");
        MenuInput.ConsumeEscape(menu, true);
        Check(!menu.WasPressed && !menu.IsPressed, "Workshop Escape also paused the game");
        menu.CommitWithState(true, 2, .016f);
        Check(!menu.WasPressed, "Holding Escape reopened the pause menu");
        menu.CommitWithState(false, 3, .016f);
        menu.CommitWithState(true, 4, .016f);
        MenuInput.ConsumeEscape(menu, false);
        Check(menu.WasPressed, "Next menu press was lost");
        Console.WriteLine("InControl Escape, held key and next menu press passed.");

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
        Dictionary<string, List<Survey.Source>> Scan(int percent, params ItemStackGrid[] boxes) =>
            boxes.SelectMany(b => Survey.Supplies(null, b, percent))
                .GroupBy(s => s.Grid[s.Index].itemValue.ItemClass.GetItemName())
                .ToDictionary(g => g.Key, g => g.ToList());
        var explicitJob = new Dictionary<string, List<Survey.Source>>();
        Survey.IncludeBackpack(explicitJob, grid, new HashSet<string> { "resourceWood" });
        Check(explicitJob.Count == 1 && new Survey.ForgeTransfer(explicitJob).Move("resourceWood", 2,
            new[] { ItemStack.Empty }) == 0, "Backpack ingredient was also available as fuel");
        var bins = Scan(0, grid);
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
        var first = new ItemStackGrid { items = new[] {
            Stack(1, 1000), Stack(1, 480), Stack(1, 100), Stack(2, 1502), Stack(3, 1499) } };
        first.SetSlotLocks(new PackedBoolArray(5));
        first.SetLocked(2, true);
        var second = new ItemStackGrid { items = new[] { Stack(1, 1510), Stack(3, 1501) } };
        second.SetSlotLocks(new PackedBoolArray(2));
        ForgeStock Stock()
        {
            var stock = new ForgeStock();
            foreach (var box in new[] { first, second })
                Survey.Supplies(null, box, 25, stock).ToList();
            return stock;
        }
        var before = Stock();
        Check(before.Unlocked[MaterialKind.Iron] == 2990 && before.Auto[MaterialKind.Iron] == 90,
            "Count unlocked iron across boxes and apply each reserve separately");
        var surplus = Scan(25, first, second);
        Check(surplus[names[1]].Sum(s => s.Available) == 90, "Preview must protect each box separately");
        foreach (int expected in new[] { 50, 40, 0 })
        {
            var draw = new Survey.ForgeTransfer(surplus);
            Check(draw.Move(names[1], 50, new[] { ItemStack.Empty }, 0) == expected, "Shared reserve across forges");
            Transfers.Commit(draw.SlotChanges());
        }
        var burn = new Survey.ForgeTransfer(surplus);
        Check(burn.Move(names[2], 20, fuel) == 2 && burn.Move(names[3], 20, fuel) == 1, "Fuel reserves");
        Transfers.Commit(burn.SlotChanges());
        Check(first[0].count + first[1].count == 1400 && first[2].count == 100 && second[0].count == 1500 &&
            first[3].count == 1500 && first[4].count == 1499 && second[1].count == 1500 &&
            Scan(25, first, second).Count == 0, "Repeated passes must leave the floor intact");
        var after = Stock();
        Check(after.Unlocked[MaterialKind.Iron] == 2900 && after.Auto[MaterialKind.Iron] == 0,
            "Keep showing reserved stock after Auto uses the surplus");
        second[0] = Stack(1, 6000);
        second[1] = Stack(1, 12);
        foreach (int percent in new[] { 0, 25, 50, 75, 100 })
            Check(Scan(percent, second)[names[1]].Sum(s => s.Available) == 6012 - percent * 60,
                "Only one reserve per material per box");
        Console.WriteLine("Game grid transfers, per-box reserves, locked slots, mixed fuels and rollback passed.");
    }
}
