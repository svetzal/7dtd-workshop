using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using Workshop;
using WorkshopObserver;

class Checks
{
    static void Set(object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    static void Main()
    {
        if (Session.Allowed(true, true, false, false) || Session.Allowed(false, true, false, true) ||
            Session.Allowed(false, true, true, false) || Session.Allowed(true, false, true, false) ||
            Session.Allowed(true, true, true, true) || !Session.Allowed(true, true, false, true) ||
            !Session.Allowed(true, true, true, false)) throw new Exception("Solo recording gate failed");
        var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
        item.pName = "private-item";
        item.Stacknumber = new DataItem<int>(6000);
        ItemClass.list = new[] { null, item };
        ItemClass.MaxStackSizeModifier = 1;
        ItemStackGrid Grid(int count)
        {
            var grid = new ItemStackGrid { items = new[] { new ItemStack(new ItemValue(0, false) {type = 1}, count) } };
            grid.SetSlotLocks(new PackedBoolArray(1));
            return grid;
        }
        var bag = Grid(20);
        var box = Grid(3);
        var host = (Overlay)FormatterServices.GetUninitializedObject(typeof(Overlay));
        var loader = new ReloadableView();
        Set(host, "view", loader);
        Set(host, "open", true);
        Set(host, "tab", WorkshopTabs.Inventory);
        var view = new Diagnostics();
        Set(loader, "<Current>k__BackingField", view);
        Set(view, "navigation", new Navigation { Inventory = InventoryPage.Stash });
        Set(view, "inventoryNeedsScan", false);
        InventoryPlan Plan() => new InventoryPlan(new StorageGrid(bag, "Bag"),
            new List<StorageGrid> { new StorageGrid(box, "private-box") }, false, StashMode.TopUp, true);
        var record = new Session(Console.Out, 10);
        Set(view, "transfer", Plan());
        record.Sample(10, bag, null, host);
        record.Sample(11, bag, null, host);
        Set(view, "inventoryWarning", true);
        Set(view, "transfer", Plan());
        record.Sample(12, bag, null, host);
        Set(view, "inventoryWarning", false);
        var transfer = Plan();
        transfer.Apply();
        Set(view, "transfer", transfer);
        Set(view, "showingReceipt", true);
        record.Sample(13, bag, null, host);
        Set(host, "open", false);
        Set(loader, "<Revision>k__BackingField", 2);
        record.Sample(14, bag, box, host);
        record.Bookmark(15);
        record.Sample(16, bag, null, null);
        record.Finish(17);
    }
}
