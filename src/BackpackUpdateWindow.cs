using System;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        BackpackUpdate backpackUpdate;
        string backpackWarning;

        StorageGrid CurrentBackpack()
        {
            var player = GameManager.Instance.World.GetPrimaryPlayer();
            CheckInventoryAccess(player);
            return new StorageGrid(player.bag.ItemGrid, "Backpack");
        }

        void ReviewBackpack(StorageGrid bag, string warning = null)
        {
            backpackUpdate = new BackpackUpdate(loadouts.Active, bag, ItemLabel);
            backpackWarning = warning;
            inventoryMessage = null;
            GUI.FocusControl(null);
            Typing = false;
            RequestedTab = WorkshopTabs.Inventory;
        }

        void DrawBackpackUpdate(int offset, int rows)
        {
            var plan = backpackUpdate;
            Text(new Rect(172, 44, 565, 48), "Update from backpack   /   " + plan.Title, 18, bold: true);
            if (Button(new Rect(775, 49, 155, 38), "Cancel")) { ResetInventory(); return; }
            Fill(new Rect(5, 100, 929, 41), Slate);
            Text(new Rect(16, 100, 912, 41),
                $"Remove {plan.Removed}     /     Add {plan.Added}     /     Keep {plan.Rows.Count - plan.Removed - plan.Added}     /     All categories, including locked slots", 16);
            Text(new Rect(16, 146, 910, 35), "Only saved supplies change. No items move. Your toolbelt stays the same.", 16);
            for (int i = offset; i < Math.Min(offset + rows, plan.Rows.Count); i++)
            {
                var row = plan.Rows[i];
                int y = 187 + (i - offset) * 54;
                Fill(new Rect(5, y, 929, 51), i % 2 == 0 ? Slate : Ink);
                Text(new Rect(16, y, 108, 51), row.Action, 17,
                    row.Action == "Remove" ? Warn : row.Action == "Add" ? Complete : Secondary, bold: true);
                Icon(new Rect(130, y + 2, 46, 46), ItemClass.GetItemClass(row.Name, false)?.GetIconName());
                Text(new Rect(185, y, 435, 51), ItemLabel(row.Name), 16, wrap: true);
                Text(new Rect(625, y, 300, 51), row.Rule, 16);
            }
            if (!plan.Changed)
            {
                ResultPanel(backpackWarning ?? "No changes. Existing quantities and choices stay the same.", backpackWarning != null);
                if (FooterAction("Back")) ResetInventory();
                return;
            }
            bool empty = plan.Removed == plan.Rows.Count;
            ResultPanel(backpackWarning ?? (empty ? "This removes every saved backpack supply." :
                "Check all pages. Supplies missing from your backpack will be removed."), empty || backpackWarning != null);
            if (!FooterAction(empty ? "Remove all supplies" : "Update supplies")) return;
            var current = CurrentBackpack();
            if (!plan.Apply(loadouts.Active, current, () => loadouts.Save(loadoutDirectory)))
            {
                ReviewBackpack(current, "Backpack or loadout changed. Nothing saved. Check the new list.");
                return;
            }
            undoRemoval = null;
            OpenInventory(InventoryPage.Loadouts);
            loadoutView = LoadoutView.Supplies;
            inventoryMessage = $"Updated {plan.Title}. Added {plan.Added}, removed {plan.Removed}. No items moved.";
        }
    }
}
