using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        enum LoadoutView { Supplies, Belt, Manage, Preview, Delete }
        LoadoutView loadoutView;
        Loadouts loadouts;
        string loadoutDirectory, loadoutName = "";
        StorageGrid toolbelt;
        LoadoutExchange exchange;
        LoadoutOutcome outcome;
        bool showDetails;
        string focusedSupply;
        readonly List<string> supplies = new List<string>();
        int LoadoutCount => outcome != null ? (showDetails ? outcome.Details : outcome.Packed).Count :
            loadoutView == LoadoutView.Preview ? exchange?.Preview.Count ?? 0 :
            loadoutView == LoadoutView.Belt ? loadouts?.Active?.Belt.Length ?? 0 :
            loadoutView == LoadoutView.Supplies && loadouts?.Active != null ? supplies.Count : 0;

        internal static string VehicleLabel(EntityVehicle vehicle) => $"{vehicle.LocalizedEntityName} #{vehicle.entityId}";

        string PrepareExpedition(World world, EntityPlayerLocal player, bool spend)
        {
            var active = loadouts.Active;
            if (active == null || !active.Configured)
                return "Choose a loadout with supplies or a toolbelt in Manage > Loadouts.";
            if (player.inventory.IsHoldingItemActionRunning()) return "Finish using your held item first.";
            var vehicles = InventoryKeys.Vehicle ? InventorySurvey.Vehicles(world, player, Radius).Take(2).ToArray() :
                Array.Empty<EntityVehicle>();
            if (vehicles.Length > 1) return "Multiple vehicles nearby. Choose one in Home > Prepare loadout.";
            cargoVehicle = vehicles.FirstOrDefault();
            try
            {
                ScanInventory(false, spend);
                if (exchange == null) return "Storage unavailable. Try Prepare again.";
                if (exchange.Blocker != null) return active.Name + ": " + exchange.Blocker;
                return ApplyPreparation(player, spend);
            }
            finally
            {
                cargoVehicle = null;
                RefreshInventory();
            }
        }

        string ApplyPreparation(EntityPlayerLocal player, bool spend)
        {
            var preview = exchange;
            if (player.inventory.IsHoldingItemActionRunning())
                throw new InvalidOperationException("Finish using your held item first.");
            ScanInventory(false, spend);
            if (exchange == null) return "Storage unavailable. Try Prepare again.";
            try { preview.Apply(exchange, () => loadouts.Save(loadoutDirectory)); }
            catch (LoadoutExchange.PreviewChanged)
            {
                // ScanInventory already replaced the preview. Preserve it for a new confirmation.
                if (navigation.Inventory == InventoryPage.Loadouts) RequestedTab = WorkshopTabs.Inventory;
                throw;
            }
            catch
            {
                exchange = null;
                throw;
            }
            inventoryMessage = null;
            var active = loadouts.Active;
            int number = history.NextPlan;
            inventoryWarning = false;
            string crafting = QueueSupplies("").TrimStart(' ', '/');
            var current = Readiness(player, active);
            if (history.NextPlan != number)
            {
                history.Expedition = new Expedition(active.Name, number);
                if (!history.Save()) { crafting += " " + history.Warning; inventoryWarning = true; }
            }
            else if (current.Ready && history.Expedition != null)
            {
                history.Expedition = null;
                history.Save();
            }
            else if (!current.Ready && crafting.Length == 0 && history.Expedition?.Loadout == active.Name)
                crafting = history.Expedition.Status;
            outcome = new LoadoutOutcome(active, exchange, current, crafting, supplyCrafts, ItemLabel);
            showDetails = false;
            return outcome.Message;
        }

        static LoadoutReadiness Readiness(EntityPlayerLocal player, Loadout active) =>
            new LoadoutReadiness(active, player.bag.ItemGrid.CloneItems(), player.inventory.ItemGrid.CloneItems(), ItemLabel,
                locked: Enumerable.Range(0, player.bag.ItemGrid.Length).Select(player.bag.ItemGrid.IsSlotLocked).ToArray());

        void ScanLoadout(EntityPlayerLocal player, bool spend)
        {
            toolbelt = new StorageGrid(player.inventory.ItemGrid, "Toolbelt");
            var active = loadouts.Active;
            if (active == null) { loadoutView = LoadoutView.Manage; return; }
            supplies.Clear();
            if (loadoutView == LoadoutView.Supplies)
                supplies.AddRange(active.Keep.Keys.Concat(active.Equipment.Keys).Where(filter.Include).OrderByDescending(n => n == focusedSupply)
                    .ThenBy(categories.For).ThenBy(ItemLabel));
            focusedSupply = null;
            if (loadoutView != LoadoutView.Preview) return;
            StorageGrid cargo = null;
            if (!ReferenceEquals(cargoVehicle, null))
            {
                if (!InventorySurvey.Vehicles(GameManager.Instance.World, player, Radius).Any(v => ReferenceEquals(v, cargoVehicle)))
                    throw new InvalidOperationException("Vehicle unavailable. Open Prepare again.");
                cargo = new StorageGrid(cargoVehicle.bag.ItemGrid, VehicleLabel(cargoVehicle), cargoVehicle.SetBagModified);
            }
            exchange = new LoadoutExchange(active, toolbelt, inventory.Bag, inventory.Boxes, inventoryOptions.Mode, ItemLabel, spend, cargo);
            DescribePreparation(new LoadoutReadiness(active, inventory.Bag.Before, toolbelt.Before, ItemLabel, locked: inventory.Bag.Locked));
            if (exchange.Blocker != null) return;
            foreach (var need in exchange.Missing)
            {
                var order = PreviewSupply(player, need.Key, need.Value);
                foreach (var slot in exchange.BeltNeeds.Where(p => active.Belt[p.Key].Name == need.Key))
                    order.Slots.Add(slot.Key, slot.Value);
                string destination = order.Slots.Count == 0 ? "Backpack" :
                    "Toolbelt " + string.Join(", ", order.Slots.Keys.Select(i => "#" + (i + 1)));
                if (order.HandRecipe != null && order.Slots.Count > 0) destination = "Backpack first, then apply again for " + destination;
                exchange.Preview.Add($"{destination}   /   {ItemLabel(need.Key)}   /   {order.Summary}");
            }
        }

        void DescribePreparation(LoadoutReadiness current)
        {
            exchange.Preview.Insert(0, "Carrying now   /   " + current.Summary);
            exchange.Preview.InsertRange(1, current.Gaps);
            if (exchange.Blocker == null && (exchange.Preview.Count > 1 + current.Gaps.Count || exchange.Missing.Count > 0))
                exchange.Preview.Insert(1 + current.Gaps.Count, "ON APPLY");
        }

        void SaveLoadout(LoadoutView view, bool reset = true)
        {
            if (undoOwner != loadouts.Active || (removedName != null && (undoOwner?.Keep.ContainsKey(removedName) == true ||
                undoOwner?.Equipment.ContainsKey(removedName) == true))) undoRemoval = null;
            try { loadouts.Save(loadoutDirectory); }
            catch { loadouts = null; throw; }
            loadoutName = "";
            loadoutView = view;
            if (reset) ResetInventory();
            // Preserve row positions while the player repeatedly adjusts a quantity.
            else inventoryMessage = null;
        }

        string editingNumber, numberText, supplyFeedback;
        Action undoRemoval;
        Loadout undoOwner;

        Action commitNumber;
        Rect editingField;

        void FinishQuantity()
        {
            if (commitNumber == null) return;
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (!enter && (e.type != EventType.MouseDown || editingField.Contains(e.mousePosition))) return;
            var commit = commitNumber;
            commitNumber = null;
            editingNumber = null;
            GUI.FocusControl(null);
            if (enter) e.Use();
            commit();
        }

        void QuantityField(string key, int y, int current, int minimum, int maximum, Action<int> update)
        {
            var field = new Rect(644, y + 4, 124, 43);
            void Set(int value)
            {
                if (value == current) return;
                update(value);
                SaveLoadout(loadoutView, false);
            }
            if (Button(new Rect(589, y + 4, 50, 43), "-")) Set(Math.Max(minimum, current - 1));
            number ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            GUI.SetNextControlName(key);
            string text = GUI.TextField(field, editingNumber == key ? numberText : current.ToString(), 10, number);
            if (GUI.GetNameOfFocusedControl() == key)
            {
                Typing = true;
                if (editingNumber != key)
                {
                    editingField = field;
                    editingNumber = key;
                    commitNumber = () => Set(Loadout.Quantity(numberText, current, minimum, maximum));
                }
                numberText = text;
            }
            if (Button(new Rect(773, y + 4, 50, 43), "+")) Set(current >= maximum ? maximum : current + 1);
        }

        bool Trash(int y, string name)
        {
            var rect = new Rect(876, y + 4, 49, 43);
            bool click = Button(rect, "");
            var color = rect.Contains(Event.current.mousePosition) ? Warn : Color.white;
            Fill(new Rect(896, y + 13, 9, 3), color);
            Fill(new Rect(889, y + 17, 23, 3), color);
            Fill(new Rect(892, y + 22, 17, 16), color);
            for (int i = 0; i < 3; i++) Fill(new Rect(895 + 5 * i, y + 24, 2, 11), Ink);
            if (rect.Contains(Event.current.mousePosition)) supplyFeedback = "Remove " + ItemLabel(name) + " from this loadout only.";
            return click;
        }

        InventoryPicker LoadoutPicker(bool home)
        {
            return new InventoryPicker("Select loadout", new[] { "No loadout" }.Concat(loadouts.All.Select(l => l.Name)),
                loadouts.All.IndexOf(loadouts.Active) + 1, index =>
                {
                    loadouts.Active = index == 0 ? null : loadouts.All[index - 1];
                    SaveLoadout(loadouts.Active == null ? LoadoutView.Manage : LoadoutView.Preview, !home);
                    if (home)
                        readiness = loadouts.Active == null ? null : Readiness(GameManager.Instance.World.GetPrimaryPlayer(), loadouts.Active);
                });
        }

        void FindSupply(Loadout active, string edit = null)
        {
            var carried = inventory.Bag.Before.Where(StorageGrid.Storable).Select(s => s.itemValue.ItemClass.GetItemName());
            var stored = inventory.Boxes.SelectMany(box => box.Before.Where((s, i) => !box.Locked[i] && StorageGrid.Storable(s)))
                .Select(s => s.itemValue.ItemClass.GetItemName());
            var equipment = new[] { inventory.Bag }.Concat(inventory.Boxes).SelectMany(grid =>
                grid.Before.Select((stack, i) => (Stack: stack, Index: i))
                    .Where(pair => grid == inventory.Bag || !grid.Locked[pair.Index])
                    .Select(pair => (pair.Stack, $"{grid.Label} #{pair.Index + 1}")));
            picker = active.FindSupply(carried.Concat(stored), ItemLabel, name =>
            {
                filters.Remove(InventoryPage.Loadouts);
                focusedSupply = name;
                SaveLoadout(LoadoutView.Supplies);
            }, equipment, edit);
            focusSearch = Typing = true;
        }

        void DrawLoadouts(int offset, int rows)
        {
            if (inventory == null || loadouts == null) return;
            var active = loadouts.Active;
            FinishQuantity();
            supplyFeedback = null;
            if (Selector(new Rect(320, 100, 307, 41), active?.Name ?? "No loadout", () => LoadoutPicker(false))) return;
            if (outcome != null)
            {
                if (Button(new Rect(635, 100, 295, 41), "Preview loadout")) { ResetInventory(); return; }
                Fill(new Rect(5, 147, 929, 34), Slate);
                Text(new Rect(16, 147, 905, 34), outcome.Summary, 17, Color.white, bold: true);
                var lines = showDetails ? outcome.Details : outcome.Packed;
                for (int i = offset; i < Math.Min(offset + rows, lines.Count); i++)
                {
                    int y = 187 + (i - offset) * 54;
                    Fill(new Rect(5, y, 929, 51), i % 2 == 0 ? Slate : Ink);
                    Text(new Rect(16, y, 907, 51), lines[i], 16, wrap: true);
                }
                Text(new Rect(16, 515, 675, 49), showDetails ? "Still missing when you applied this loadout." :
                    inventoryWarning ? "Check the crafting result above." : "Select Preview loadout to check what you carry now.",
                    16, inventoryWarning ? Warn : Secondary);
                if (outcome.Details.Count > 0 && Button(new Rect(707, 515, 223, 49), showDetails ? "Back to result" : "View details"))
                {
                    showDetails = !showDetails;
                    RequestedTab = WorkshopTabs.Inventory;
                }
                return;
            }
            if (active != null && loadoutView == LoadoutView.Preview)
            {
                string source = ReferenceEquals(cargoVehicle, null) ? "Backpack only" : "With " + VehicleLabel(cargoVehicle);
                if (Selector(new Rect(635, 100, 295, 41), source, () =>
                {
                    var world = GameManager.Instance.World;
                    var vehicles = InventorySurvey.Vehicles(world, world.GetPrimaryPlayer(), Radius).ToList();
                    return new InventoryPicker("Also unload a vehicle", new[] { "Backpack only" }.Concat(vehicles.Select(VehicleLabel)),
                        vehicles.FindIndex(v => ReferenceEquals(v, cargoVehicle)) + 1, index =>
                        {
                            cargoVehicle = index == 0 ? null : vehicles[index - 1];
                            ResetInventory();
                        });
                })) return;
            }
            else if (active != null && Button(new Rect(635, 100, 295, 41), "Preview loadout"))
            {
                cargoVehicle = null;
                loadoutView = LoadoutView.Preview;
                ResetInventory();
                return;
            }
            if (active != null)
            {
                if (Button(new Rect(8, 147, 154, 34), "Supplies", loadoutView == LoadoutView.Supplies))
                { loadoutView = LoadoutView.Supplies; ResetInventory(); return; }
                if (Button(new Rect(167, 147, 154, 34), "Toolbelt", loadoutView == LoadoutView.Belt))
                { loadoutView = LoadoutView.Belt; ResetInventory(); return; }
                if (Button(new Rect(326, 147, 154, 34), "Manage", loadoutView == LoadoutView.Manage))
                { loadoutView = LoadoutView.Manage; ResetInventory(); return; }
                if (Button(new Rect(486, 147, 218, 34), "Upgrade + repair   " + (active.Upgrades ? "On" : "Off"), active.Upgrades))
                { active.Upgrades = !active.Upgrades; SaveLoadout(loadoutView); return; }
                if (Button(new Rect(709, 147, 221, 34), "Craft missing   " + (active.CraftMissing ? "On" : "Off"), active.CraftMissing))
                { active.CraftMissing = !active.CraftMissing; SaveLoadout(loadoutView); return; }
            }
            if (loadoutView == LoadoutView.Manage || loadoutView == LoadoutView.Delete)
            { ManageLoadouts(active); return; }
            if (loadoutView == LoadoutView.Supplies)
            {
                if (Button(new Rect(568, 49, 200, 38), "Find / add...")) { FindSupply(active); return; }
                if (supplies.Count == 0)
                    Text(new Rect(16, 200, 900, 40), "No supplies in this view. Select Find / add... to search your loadout, backpack and storage.", 17, Secondary);
            }
            for (int i = offset; i < Math.Min(offset + rows, LoadoutCount); i++)
            {
                int y = 187 + (i - offset) * 54;
                Fill(new Rect(5, y, 929, 51), i % 2 == 0 ? Slate : Ink);
                if (loadoutView == LoadoutView.Preview)
                    Text(new Rect(16, y, 907, 51), exchange.Preview[i], 16, wrap: true);
                else if (loadoutView == LoadoutView.Belt)
                {
                    var item = active.Belt[i];
                    Text(new Rect(16, y, 76, 51), $"Slot {i + 1}", 16, Secondary);
                    if (item == null) { Text(new Rect(144, y, 300, 51), "Empty", 16, Secondary); continue; }
                    Icon(new Rect(92, y, 48, 48), ItemClass.GetItemClass(item.Name, false)?.GetIconName());
                    int limit = item.StackLimit;
                    Text(new Rect(144, y, limit > 1 ? 251 : 535, 51), ItemLabel(item.Name), 16, wrap: true);
                    if (limit <= 1)
                    {
                        if (item.Quality > 0) Text(new Rect(695, y, 226, 51), $"Quality {item.Quality}", 16, Secondary);
                        continue;
                    }
                    Text(new Rect(399, y, 154, 51), $"Carry {item.Count:N0}", 16, Color.white, bold: true);
                    int slot = i;
                    QuantityField("Belt" + slot, y, item.Count, 1, limit,
                        value => active.Belt[slot] = item.AdjustCount(value - item.Count));
                }
                else
                {
                    string name = supplies[i];
                    active.Keep.TryGetValue(name, out int keep);
                    Icon(new Rect(9, y, 48, 48), ItemClass.GetItemClass(name, false)?.GetIconName());
                    if (ItemWithCategory(new Rect(63, y, 253, 51), name)) return;
                    int held = active.Equipment.TryGetValue(name, out var saved) ?
                        inventory.Bag.Before.Count(s => StorageGrid.SingleSlot(s) && s.itemValue.ItemClass.GetItemName() == name) :
                        inventory.Bag.Before.Where(s => StorageGrid.Storable(s) && s.itemValue.ItemClass.GetItemName() == name).Sum(s => s.count);
                    Text(new Rect(316, y, 105, 51), $"Bag {held:N0}", 15, Secondary);
                    if (Trash(y, name))
                    {
                        undoOwner = active;
                        undoRemoval = active.RemoveSupply(name);
                        removedName = name;
                        SaveLoadout(loadoutView);
                        return;
                    }
                    bool limited = active.Limits.Contains(name);
                    if (saved != null)
                    {
                        keep = saved.Count;
                        if (Button(new Rect(420, y + 4, 162, 43), $"Carry   {saved.Specific.Count} chosen..."))
                        { FindSupply(active, name); return; }
                    }
                    else
                    {
                        bool carry = Button(new Rect(420, y + 4, 80, 43), "Carry", !limited);
                        bool cap = Button(new Rect(502, y + 4, 80, 43), "Up to", limited);
                        if ((carry || cap) && active.SetLimit(name, cap))
                        {
                            SaveLoadout(loadoutView, false);
                            limited = cap;
                        }
                        if (new Rect(420, y, 405, 51).Contains(Event.current.mousePosition) || editingNumber == "Bag" + name)
                            supplyFeedback = held > keep ? $"Stash {held - keep:N0} excess. Changes save immediately." :
                                limited ? $"Up to {keep:N0}. Keep {held:N0} without refilling." :
                                $"Carry {keep:N0}. Request {keep - held:N0} more on restock.";
                    }
                    int minimum = Math.Max(1, saved?.Specific.Count ?? 0);
                    QuantityField("Bag" + name, y, keep, minimum, int.MaxValue, value =>
                    {
                        if (saved != null) saved.Count = value;
                        else active.Keep[name] = value;
                    });
                }
            }
            if (loadoutView == LoadoutView.Preview && exchange != null)
            {
                if (exchange.Blocker != null)
                {
                    Fill(new Rect(5, 515, 929, 49), Blocked);
                    Text(new Rect(16, 515, 907, 49), exchange.Blocker, 16, wrap: true);
                }
                else
                {
                    Text(new Rect(16, 515, 675, 49), CanCraft ? "Apply to move items and queue the crafts shown above." :
                        exchange.Changes == 0 ? exchange.RepairIssue ?? "No items to move." :
                        $"{exchange.Changes} slot changes   /   Apply to move items and pay repair costs.", 16, wrap: true);
                    if ((CanCraft || exchange.Changes > 0) && Button(new Rect(707, 515, 223, 49), "Apply loadout"))
                    {
                        string result = ApplyPreparation(GameManager.Instance.World.GetPrimaryPlayer(), true);
                        cargoVehicle = null;
                        RequestedTab = WorkshopTabs.Inventory;
                        if (outcome == null) { inventoryMessage = result; inventoryWarning = true; }
                    }
                }
            }
            else if (inventoryMessage == null && loadoutView == LoadoutView.Supplies && undoRemoval != null && undoOwner == active)
            {
                Text(new Rect(16, 515, 680, 49), ItemLabel(removedName) + " removed. Inventory unchanged.", 16);
                if (Button(new Rect(710, 515, 220, 49), "Undo removal"))
                {
                    undoRemoval();
                    undoRemoval = null;
                    focusedSupply = removedName;
                    SaveLoadout(loadoutView);
                }
            }
            else if (inventoryMessage == null && loadoutView != LoadoutView.Preview)
                Text(new Rect(16, 515, 911, 49), loadoutView == LoadoutView.Belt && active.Belt.Length == 0 ?
                    "Capture your current toolbelt in Manage. Empty loadouts leave it alone." :
                    supplyFeedback ?? "Changes save immediately. Type a quantity and press Enter. Preview before moving items.", 16);
        }

        string removedName;

        void ManageLoadouts(Loadout active)
        {
            Fill(new Rect(5, 189, 929, 315), Slate);
            Text(new Rect(20, 200, 185, 41), "Loadout name", 18, bold: true);
            GUI.SetNextControlName("LoadoutName");
            baseField ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            loadoutName = GUI.TextField(new Rect(210, 200, 360, 41), loadoutName, 22, baseField);
            Typing = GUI.GetNameOfFocusedControl() == "LoadoutName";
            if (active != null && Button(new Rect(580, 200, 160, 41), "Rename"))
            { loadouts.Name(active, loadoutName); SaveLoadout(LoadoutView.Manage); return; }
            if (active != null && Button(new Rect(750, 200, 162, 41), "Duplicate"))
            { loadouts.Name(active.Copy(), loadoutName); SaveLoadout(LoadoutView.Supplies); return; }
            Text(new Rect(20, 251, 875, 36), "Create loadout   /   Both backpack choices include your toolbelt.", 17);
            bool full = Button(new Rect(20, 293, 345, 45), "From backpack");
            bool locked = Button(new Rect(375, 293, 340, 45), "From locked slots");
            if (full || locked || Button(new Rect(725, 293, 187, 45), "Empty"))
            {
                loadouts.Name(full || locked ? Loadout.Capture(inventory.Bag, toolbelt, locked) : new Loadout(), loadoutName);
                SaveLoadout(LoadoutView.Supplies);
                return;
            }
            Text(new Rect(20, 347, 895, 52), "Selecting a loadout sets Carry targets immediately. Preview before moving items. Choose No loadout to use normal Stash and Restock.", 16, wrap: true);
            if (active == null) return;
            if (Button(new Rect(20, 423, 405, 45), "Replace saved toolbelt with current"))
            { active.Belt = toolbelt.Before.Select(SavedItem.Capture).ToArray(); SaveLoadout(LoadoutView.Belt); }
            else if (Button(new Rect(635, 423, 277, 45), loadoutView == LoadoutView.Delete ? "Confirm deletion" : "Delete loadout"))
            {
                if (loadoutView != LoadoutView.Delete) { loadoutView = LoadoutView.Delete; return; }
                loadouts.All.Remove(active);
                loadouts.Active = null;
                SaveLoadout(LoadoutView.Manage);
            }
        }
    }
}
