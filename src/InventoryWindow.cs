using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly string[] inventoryPages = { "Stash", "Restock", "Storage", "Loadouts", "Find", "Organize" };
        static readonly string[] stashModes = { "Existing stacks only", "Allow new stacks", "Overflow" };
        InventoryOptions inventoryOptions;
        InventorySurvey inventory;
        InventoryPlan transfer;
        BoxChoice[] generalChoices = Array.Empty<BoxChoice>();
        StorageOrganization organization;
        WorkshopBase inventorySite;
        EntityVehicle cargoVehicle;
        bool withBackpack;
        string inventoryMessage, editOverflow;
        (string Before, string After)? inventoryChange;
        BoxChoice[] boxChoices;
        int boxIndex;
        bool boxDetail, transferOptions;
        readonly TransferPreview preview = new TransferPreview();
        string BoxPreference => BoxChoice.Preference(loadoutDirectory, inventorySite.Name);
        bool inventoryNeedsScan = true, inventoryWarning, loadingStorage, showingReceipt;
        readonly List<StorageRow> homeItems = new List<StorageRow>();
        int InventoryCount => backpackUpdate != null ? backpackUpdate.Rows.Count :
            navigation.Inventory == InventoryPage.Organize ? organization?.Moves.Count ?? 0 :
            navigation.Inventory == InventoryPage.Find ? matches.Count :
            navigation.Inventory == InventoryPage.Loadouts ? LoadoutCount :
            navigation.Inventory == InventoryPage.Homes ? (!boxDetail ? boxChoices?.Length ?? 0 :
                storageView == StorageView.Rules ? ruleNames.Length : homeItems.Count) : transfer == null ? 0 : preview.Rows.Count;

        public bool CanLoadStorage(EntityPlayerLocal player) =>
            navigation.Inventory != InventoryPage.Find && InventorySurvey.InReach(player.position, Bases.Selected, inventoryOptions.Remote);

        public void PreviewInventory(bool restock, bool prepare)
        {
            transferOptions = false;
            preview.Reset();
            RefreshInventory();
            cargoVehicle = null;
            withBackpack = false;
            navigation.Inventory = prepare ? InventoryPage.Loadouts : restock ? InventoryPage.Restock : InventoryPage.Stash;
            if (prepare) loadoutView = LoadoutView.Preview;
            filters.Remove(navigation.Inventory);
            inventoryNeedsScan = true;
        }

        public string ApplyBackpack(InventoryAction action)
        {
            var world = GameManager.Instance.World;
            var player = world.GetPrimaryPlayer();
            CheckInventoryAccess(player);
            EnsureLoadouts();
            inventorySite = Bases.Selected;
            if (action == InventoryAction.Prepare || action == InventoryAction.PrepareAndSpend)
                return PrepareExpedition(world, player, action == InventoryAction.PrepareAndSpend);
            inventory = new InventorySurvey(world, player, inventorySite, inventoryOptions, categories);
            supplyInputs.Clear();
            supplyCrafts.Clear();
            return TransferBackpack(action, inventory.Bag, inventory.Boxes, inventoryOptions.Mode, loadouts.Active,
                ItemLabel, (name, count) => PreviewSupply(player, name, count), QueueSupplies);
        }

        internal static string TransferBackpack(InventoryAction action, StorageGrid bag, List<StorageGrid> boxes,
            StashMode mode, Loadout active, Func<string, string> label, Action<string, int> prepare,
            Func<string, string> queue)
        {
            if (action != InventoryAction.Stash && action != InventoryAction.Restock && action != InventoryAction.RestockAndCraft)
                throw new InvalidOperationException("Review the preview first.");
            bool restock = action != InventoryAction.Stash;
            var move = new InventoryPlan(bag, boxes, restock, mode, true, active);
            move.Apply();
            if (!restock) return move.StashReceipt();
            string message = move.Total > 0 ? $"Restocked {move.Total:N0} items." : "Nothing to restock.";
            if (active == null) return message;

            var gaps = move.Lines.Where(line => line.Held + line.Moved < active.Keep[line.Name]).ToList();
            if (gaps.Count == 0) return message;
            var first = gaps[0];
            string detail = first.Missing > 0 ? $"Missing {first.Missing} {label(first.Name)}." : first.Note;
            if (gaps.Count > 1) detail += $" +{gaps.Count - 1} more.";
            if (action == InventoryAction.RestockAndCraft && active.CraftMissing)
            {
                foreach (var gap in gaps.Where(line => line.Missing > 0)) prepare(gap.Name, gap.Missing);
                detail = queue(detail);
            }
            return (move.Total > 0 ? message + " " : "") + detail;
        }

        public void RefreshInventory()
        {
            backpackUpdate = null;
            outcome = null;
            editingNumber = null;
            commitNumber = null;
            pinLines.Clear();
            destination = null; pinChoices = null;
            picker = null;
            inventoryChange = null;
            inventoryMessage = null;
            inventoryNeedsScan = true;
            inventoryWarning = false;
        }

        void ResetInventory()
        {
            RequestedTab = WorkshopTabs.Inventory;
            RefreshInventory();
            GUI.FocusControl(null);
        }

        static void CheckInventoryAccess(EntityPlayerLocal player)
        {
            if (player == null || player.IsDead() || !ConnectionManager.Instance.IsSinglePlayer ||
                !Application.isFocused || GameManager.Instance.IsPaused() || LocalPlayerUI.AnyCursorWindowOpen())
                throw new InvalidOperationException("Close other windows and return to solo play.");
        }

        void EnsureLoadouts()
        {
            string directory = GameIO.GetSaveGameDir();
            if (loadoutDirectory != directory || loadouts == null)
            {
                categories = new ItemCategories(directory);
                filters.Clear();
                loadouts = Loadouts.Read(directory);
                loadoutDirectory = directory;
                loadoutName = "";
            }
        }

        void OpenInventory(InventoryPage page)
        {
            SelectInventory(page);
            ResetInventory();
        }

        void SelectInventory(InventoryPage page)
        {
            transferOptions = boxDetail = false;
            storageView = StorageView.Contents;
            preview.Reset();
            RefreshInventory();
            navigation.Inventory = page;
            filters.Remove(page);
            cargoVehicle = null;
            withBackpack = false;
            loadoutView = page == InventoryPage.Loadouts ? LoadoutView.Preview : LoadoutView.Supplies;
        }

        void ScanInventory(bool apply, bool spend = true)
        {
            inventoryChange = null;
            inventoryNeedsScan = false;
            loadingStorage = showingReceipt = false;
            var earlierOrganization = organization;
            organization = null;
            var previous = transfer;
            var earlierOrders = supplyCrafts.Select(o => (o.Name, o.Recipe, o.Crafts, o.Summary)).ToList();
            supplyInputs.Clear();
            supplyCrafts.Clear();
            exchange = null;
            inventory = null;
            transfer = null;
            boxChoices = null;
            homeItems.Clear();
            ruleNames = Array.Empty<string>();
            filter = null;
            inventorySite = Bases.Selected;
            var world = GameManager.Instance.World;
            var player = world.GetPrimaryPlayer();
            CheckInventoryAccess(player);
            EnsureLoadouts();
            filters.TryGetValue(navigation.Inventory, out var selected);
            var selection = selected != null && categories.Names.Contains(selected) ? selected : ItemCategories.All;
            if (navigation.Inventory == InventoryPage.Find)
            {
                filter = new CategoryFilter(categories, selection);
                ScanStock(world, player);
                return;
            }
            if (CanLoadStorage(player) && !inventorySite.Ready(world))
            {
                inventoryNeedsScan = true;
                loadingStorage = true;
                return;
            }
            inventory = new InventorySurvey(world, player, inventorySite, inventoryOptions, categories);
            filter = new CategoryFilter(categories, selection);
            if (navigation.Inventory == InventoryPage.Organize)
            {
                var plan = new StorageOrganization(inventory.Boxes, filter);
                if (apply)
                {
                    showingReceipt = plan.Apply(earlierOrganization);
                    inventoryMessage = null;
                    RequestedTab = WorkshopTabs.Inventory;
                }
                organization = plan;
                return;
            }
            if (navigation.Inventory == InventoryPage.Loadouts)
            {
                ScanLoadout(player, spend);
                return;
            }
            if (navigation.Inventory == InventoryPage.Homes)
            {
                if (inventory.Boxes.Count == 0) return;
                boxChoices = BoxChoice.Sorted(inventory.Containers);
                boxIndex = BoxChoice.Restore(boxChoices, PlayerPrefs.GetString(BoxPreference, ""));
                var box = inventory.Boxes[boxChoices[boxIndex].Index];
                if (!boxDetail || box.Overflow) return;
                if (storageView == StorageView.Rules)
                {
                    ruleNames = categories.Names.ToArray();
                    return;
                }
                homeItems.AddRange(StorageRow.For(box, inventory.Boxes, inventory.Bag, storageView)
                    .Where(row => filter.Include(row.Name)).OrderBy(row => categories.For(row.Name)).ThenBy(row => ItemLabel(row.Name)));
                return;
            }
            if (!ReferenceEquals(cargoVehicle, null) &&
                !InventorySurvey.Vehicles(world, player, Radius).Any(v => ReferenceEquals(v, cargoVehicle)))
                throw new InvalidOperationException("Vehicle unavailable. Choose another source or destination.");
            transfer = inventory.Plan(cargoVehicle, navigation.Inventory == InventoryPage.Restock, inventoryOptions.Mode, loadouts.Active, filter, withBackpack);
            if (loadouts.Active?.CraftMissing == true)
                foreach (var line in transfer.Lines.Where(l => l.Missing > 0))
                    line.Note = PreviewSupply(player, line.Name, line.Missing).Summary;
            generalChoices = navigation.Inventory == InventoryPage.Stash && !apply ?
                BoxChoice.Sorted(inventory.Containers.Where(c => transfer.CanUseGeneral(inventory.Boxes[c.Index]))) :
                Array.Empty<BoxChoice>();
            SortTransfers();
            if (!apply) return;
            if (previous == null || !previous.Matches(transfer) ||
                !earlierOrders.SequenceEqual(supplyCrafts.Select(o => (o.Name, o.Recipe, o.Crafts, o.Summary))))
            {
                inventoryChange = previous?.ChangeTo(transfer);
                inventoryMessage = "Inventory or requirements changed. Nothing moved. Review before applying again.";
                inventoryWarning = true;
                return;
            }
            ApplyTransfer();
            inventoryMessage = QueueSupplies(inventoryMessage);
            RequestedTab = WorkshopTabs.Inventory;
        }

        void ApplyTransfer()
        {
            int count = transfer.Total;
            transfer.Apply();
            inventoryMessage = navigation.Inventory == InventoryPage.Restock ?
                $"Moved {count:N0} items. Review the containers above or refresh for a new preview." :
                transfer.StashReceipt();
            showingReceipt = true;
            transfer.Lines.RemoveAll(line => line.Moved == 0 && line.Combined == 0 && line.Missing == 0);
            preview.Refresh(transfer.Lines);
            inventoryWarning = false;
        }

        void SortTransfers()
        {
            var sorted = transfer.Lines.OrderBy(l => categories.For(l.Name)).ThenBy(l => ItemLabel(l.Name)).ToList();
            transfer.Lines.Clear();
            transfer.Lines.AddRange(sorted);
            preview.Refresh(sorted);
        }

        static string ItemLabel(string name) => ItemClass.GetItemClass(name, false) is ItemClass item ? SupplyNames.Display(item) : name;

        void DrawInventory(int offset, int rows)
        {
            try
            {
                FinishQuantity();
                bool finding = navigation.Inventory == InventoryPage.Find;
                if (finding && GUI.enabled) stockFrame = Time.frameCount;
                if (picker != null) { DrawPicker(); return; }
                if (backpackUpdate != null) { DrawBackpackUpdate(offset, rows); return; }
                if (inventorySite != Bases.Selected && GUI.enabled) ResetInventory();
                if (finding && GUI.enabled && Time.unscaledTime >= nextStockScan) inventoryNeedsScan = true;
                if (inventoryNeedsScan && GUI.enabled) ScanInventory(false);
                if (Button(new Rect(775, 49, 155, 38), "Refresh")) ResetInventory();
                bool task = navigation.Inventory == InventoryPage.Stash || navigation.Inventory == InventoryPage.Restock;
                bool compact = task && !transferOptions;
                if (task && Button(new Rect(567, 49, 201, 38), compact ? "Change options" : "Hide options"))
                {
                    transferOptions = compact;
                    return;
                }
                if (loadouts?.Active != null && outcome == null && !showingReceipt &&
                    (navigation.Inventory == InventoryPage.Loadouts ||
                     (compact && navigation.Inventory == InventoryPage.Restock && ReferenceEquals(cargoVehicle, null))) &&
                    Button(new Rect(navigation.Inventory == InventoryPage.Loadouts && loadoutView == LoadoutView.Supplies ? 414 : 346, 49, 214, 38), "Update from backpack"))
                {
                    ReviewBackpack(CurrentBackpack());
                    return;
                }
                if (!compact && DrawCategoryFilter()) return;
                if (finding)
                {
                    if (inventoryWarning) Text(new Rect(15, 150, 900, 60), inventoryMessage, 16, Warn);
                    else if (filter != null) DrawStock(offset, rows);
                    return;
                }
                bool noBase = Bases.Locations.Count == 1;
                if (!task && navigation.Inventory != InventoryPage.Homes &&
                    !(navigation.Inventory == InventoryPage.Loadouts && loadoutView == LoadoutView.Supplies) && inventoryOptions.Remote && Bases.Selected == Bases.Nearby)
                    Text(new Rect(568, 49, 203, 38), noBase ? "Remote needs a saved base" : "Nearby is local only", 14, Warn, TextAnchor.MiddleCenter, true, true);
                var baseArea = new Rect(8, 100, 305, 41);
                if (!compact && noBase)
                {
                    if (Button(baseArea, "Nearby   /   Pin a base   >"))
                    {
                        BeginEdit(true);
                        OpenLocations();
                        return;
                    }
                }
                else if (!compact && Selector(baseArea, "Base   /   " + Bases.Selected.Name, () =>
                {
                    var sites = Bases.Locations.ToList();
                    return new InventoryPicker("Select base", sites.Select(site => site.Name), sites.IndexOf(Bases.Selected), i =>
                    {
                        Bases.Select(sites[i]);
                        Changed = true;
                        ResetInventory();
                    });
                })) return;
                if (navigation.Inventory == InventoryPage.Loadouts) DrawLoadouts(offset, rows);
                else if (navigation.Inventory == InventoryPage.Homes) DrawHomes(offset, rows);
                else if (navigation.Inventory == InventoryPage.Organize) DrawOrganization(offset, rows);
                else DrawTransfers(offset, rows);
            }
            catch (Exception error)
            {
                if (navigation.Inventory == InventoryPage.Find)
                {
                    stockSites.Clear();
                    matches.Clear();
                    nextStockScan = float.PositiveInfinity;
                }
                if (!(error is InvalidOperationException)) Debug.LogException(error);
                if (backpackUpdate != null)
                {
                    backpackWarning = error is InvalidOperationException ? error.Message : "Save failed. No changes saved. Check the log or cancel.";
                    return;
                }
                transfer = null;
                inventoryNeedsScan = false;
                inventoryMessage = error is InvalidOperationException ? error.Message : "Inventory unavailable. Refresh or check the log.";
                inventoryWarning = true;
            }
            if (loadingStorage) Text(new Rect(15, 515, 680, 49), "Loading base storage...", 16, Secondary);
            else if (!string.IsNullOrEmpty(inventoryMessage))
            {
                if (inventoryChange.HasValue && inventoryWarning)
                    ChangedPreview(inventoryChange.Value, "Nothing moved. Review the updated preview before applying again.");
                else ResultPanel(inventoryMessage, inventoryWarning);
            }
        }

        void DrawTransfers(int offset, int rows)
        {
            bool restock = navigation.Inventory == InventoryPage.Restock;
            var world = GameManager.Instance.World;
            var player = world.GetPrimaryPlayer();

            string cargo = withBackpack && transfer?.CombinedVehicle != null ? "Backpack + " + transfer.CombinedVehicle :
                ReferenceEquals(cargoVehicle, null) ? "Backpack" :
                cargoVehicle == null ? "Unavailable" : VehicleLabel(cargoVehicle);
            if (!transferOptions)
            {
                string route = restock ? inventorySite.Name + "  >  " + cargo : cargo + "  >  " + inventorySite.Name;
                string carry = loadouts?.Active != null && (withBackpack || ReferenceEquals(cargoVehicle, null)) ?
                    "    /    Carry " + loadouts.Active.Name : "";
                string category = filter?.Selected == null || filter.Selected == ItemCategories.All ? "" : "    /    " + filter.Selected;
                Text(new Rect(15, 98, 910, 45), route + carry + category, 16, Secondary, wrap: true);
            }
            else
            {
                if (Selector(new Rect(320, 100, 323, 41), (restock ? "To   " : "From   ") + cargo, () =>
                {
                    var vehicles = InventorySurvey.Vehicles(world, player, Radius).ToList();
                    int selectedVehicle = vehicles.FindIndex(v => ReferenceEquals(v, cargoVehicle));
                    return InventoryPicker.Cargo(restock, vehicles.Select(VehicleLabel), selectedVehicle,
                        withBackpack, (index, both) =>
                        {
                            cargoVehicle = index < 0 ? null : vehicles[index];
                            withBackpack = both;
                            ResetInventory();
                            if (vehicles.Count == 0) inventoryMessage = "No available owned vehicles nearby.";
                        });
                })) return;
                if (loadouts?.Active != null && !withBackpack && ReferenceEquals(cargoVehicle, null))
                {
                    if (Button(new Rect(650, 100, 280, 41), "Prepare loadout"))
                    { OpenInventory(InventoryPage.Loadouts); return; }
                }
                else if (restock) Text(new Rect(655, 100, 275, 41), "Fill existing stacks", 16, Secondary);
                else if (Button(new Rect(650, 100, 280, 41), stashModes[(int)inventoryOptions.Mode] + "   >"))
                {
                    inventoryOptions.Mode = (StashMode)(((int)inventoryOptions.Mode + 1) % 3);
                    inventoryOptions.Save();
                    ResetInventory();
                    return;
                }
            }
            Text(new Rect(16, 145, 282, 32), "ITEM", 15, Color.white, bold: true);
            Text(new Rect(300, 145, 180, 32), showingReceipt ? "BEFORE    MOVED" : "HELD       MOVING", 15, Color.white, bold: true);
            Text(new Rect(492, 145, 240, 32), restock ? "SOURCE / NEXT STEP" : showingReceipt ? "DESTINATION" : "SELECT TO CHOOSE A BOX", 15, Color.white, bold: true);
            if (transfer == null) return;
            if (!restock && !showingReceipt)
            {
                var unmatched = transfer.Lines.Where(l => l.NeedsBox && l.PinItem != null).ToArray();
                if ((pinLines.Count > 0 || unmatched.Length > 0) &&
                    Button(new Rect(731, 145, 198, 31), pinLines.Count > 0 ? "Clear selection" : "Select all unmatched"))
                {
                    if (pinLines.Count > 0) pinLines.Clear();
                    else foreach (var line in unmatched) pinLines[line.Name] = line;
                    destination = null; pinChoices = null;
                    inventoryMessage = null;
                    return;
                }
            }
            for (int i = offset; i < Math.Min(preview.Rows.Count, offset + rows); i++)
            {
                var row = preview.Rows[i];
                var line = row.Line;
                int y = 179 + (i - offset) * 55;
                if (line == null)
                {
                    if (Button(new Rect(5, y + 4, 929, 44), row.Title(showingReceipt)))
                    {
                        preview.Toggle(row.Group, transfer.Lines);
                        return;
                    }
                    continue;
                }
                Fill(new Rect(5, y, 929, 52), i % 2 == 0 ? Slate : Ink);
                var item = ItemClass.GetItemClass(line.Name, false);
                Icon(new Rect(10, y + 2, 48, 48), item?.GetIconName());
                if (ItemWithCategory(new Rect(65, y, 222, 52), line.Name, line.SlotDetail)) return;
                Text(new Rect(285, y, 74, withBackpack ? 30 : 52), $"{line.Held:N0}", 16, Secondary, TextAnchor.MiddleRight);
                if (withBackpack)
                    Text(new Rect(280, y + 28, 79, 22), line.FromVehicle ? "Vehicle" : "Backpack", 13, Secondary, TextAnchor.MiddleRight);
                int moving = line.Moved + line.Combined;
                Text(new Rect(368, y, 88, 52), $"{moving:N0}", 17, moving > 0 ? Complete : Color.white, TextAnchor.MiddleRight, true);
                bool canPin = !showingReceipt && line.PinItem != null && inventory.Boxes.Any(box => box.CanPin(line));
                if (canPin && Button(new Rect(744, y + 5, 124, 42), pinLines.ContainsKey(line.Name) ? "Selected" : "Select",
                    pinLines.ContainsKey(line.Name)))
                {
                    if (!pinLines.Remove(line.Name)) pinLines.Add(line.Name, line);
                    destination = null; pinChoices = null;
                    inventoryMessage = null;
                    return;
                }
                if (!showingReceipt && line.NeedsBox && !canPin && moving == 0)
                {
                    Text(new Rect(490, y, 430, 52), inventory.Containers.Count == 0 ?
                        "No boxes in range. Check the base or move closer." :
                        "Free a compatible slot in a regular box, then refresh.", 15, Warn, wrap: true);
                    continue;
                }
                Text(new Rect(490, y, canPin ? 250 : 380, 52), line.Routes.Count == 0 ? line.Note :
                    line.Routes[0] + (line.Note == null ? "" : "   /   " + line.Note), 15, line.Note == null ? Color.white : Warn, wrap: true);
                if (line.Routes.Count > 1 && Button(new Rect(874, y + 5, 54, 42), $"{line.Routes.Count} >"))
                {
                    line.Routes.Add(line.Routes[0]);
                    line.Routes.RemoveAt(0);
                }
            }
            if (pinLines.Count > 0)
            {
                DrawDestination();
                return;
            }
            if (transfer.Lines.Count == 0) Text(new Rect(18, 198, 888, 45),
                filter.Selected != ItemCategories.All ? "No matches. Select All categories to see other items." :
                restock && loadouts.Active != null && ReferenceEquals(cargoVehicle, null) ?
                    "Set Carry quantities in Loadouts to restock supplies." :
                restock && ReferenceEquals(cargoVehicle, null) ? "Backpack empty. Set Carry in Loadouts to restock from zero." :
                withBackpack ? "Backpack and vehicle are empty." : cargo + " is empty.", 18, Secondary);
            if (inventoryMessage == null && !showingReceipt && generalChoices.Length > 0)
            {
                bool one = generalChoices.Length == 1;
                Text(new Rect(14, 515, 425, 49), one ?
                    "General storage for unmatched loot: " + generalChoices[0].Label :
                    "Choose general storage for unmatched loot.", 16, Secondary, wrap: true);
                if (Button(new Rect(445, 515, 252, 49), one ? "Use this box" : "Choose a box..."))
                {
                    if (one) UseGeneral(0);
                    else
                    {
                        picker = new InventoryPicker("General storage", generalChoices.Select(c => c.Label), -1, UseGeneral);
                        GUI.FocusControl(null);
                        focusSearch = Typing = true;
                    }
                    return;
                }
            }
            else if (inventoryMessage == null && CanCraft)
                Text(new Rect(14, 515, 685, 49), $"Move {transfer.Total:N0} items and queue {supplyCrafts.Count(o => o.Recipe != null)} craft jobs", 17);
            else if (inventoryMessage == null && withBackpack && (inventory.Boxes.Count > 0 || transfer.Combined > 0))
            {
                int vehicleCount = transfer.Lines.Where(l => l.FromVehicle).Sum(l => l.Moved);
                string combine = transfer.Combined > 0 ? $"    /    Combine {transfer.Combined:N0}" : "";
                Text(new Rect(14, 515, 685, 49),
                    $"Stash {transfer.Total:N0}    /    Backpack {transfer.Total - vehicleCount:N0}    /    Vehicle {vehicleCount:N0}" + combine, 17, Secondary);
            }
            else if (inventoryMessage == null && transfer.Combined > 0)
                Text(new Rect(14, 515, 685, 49), $"Stash {transfer.Total:N0}   /   Combine {transfer.Combined:N0} in backpack", 17, Secondary);
            else if (inventoryMessage == null && inventoryOptions.Remote && Bases.Selected == Bases.Nearby && inventory.Boxes.Count == 0)
                Text(new Rect(14, 515, 685, 49), Bases.Locations.Count == 1 ?
                    "No nearby storage. Pin a base at your crates before you travel." :
                    "No nearby storage. Use Change options to choose a saved base.", 16, Warn, wrap: true);
            else if (inventoryMessage == null && restock && transfer.Total == 0 && transfer.Lines.Any(l => l.Missing > 0))
                Text(new Rect(14, 515, 910, 49), $"Checked {inventory.Boxes.Count} containers. Resolve a shortage above, then refresh.", 16, Warn);
            else if (inventoryMessage == null)
                Text(new Rect(14, 515, 685, 49), $"{inventory.Boxes.Count} containers    /    {transfer.Total:N0} items to move", 17, Secondary);
            if (showingReceipt)
            {
                if (FooterAction("New preview")) ResetInventory();
                return;
            }
            if (!CanCraft && transfer.Total == 0 && transfer.Combined == 0) return;
            string action = transfer.Total == 0 ? "Combine stacks" : $"Stash {transfer.Total:N0} item" + (transfer.Total == 1 ? "" : "s");
            if (restock) action = !CanCraft ? $"Restock {transfer.Total:N0}" : transfer.Total == 0 ? "Queue crafts" : "Restock + craft";
            if (FooterAction(action)) ScanInventory(true);
        }

        void UseGeneral(int index)
        {
            var choice = generalChoices[index];
            var box = CheckBox(inventory.Boxes[choice.Index], choice.Key);
            if (!transfer.CanUseGeneral(box)) throw new InvalidOperationException("Box unavailable. Refresh to review.");
            categories.SetGeneral(choice.Key, true);
            preview.Reset();
            ResetInventory();
        }

        readonly Dictionary<string, InventoryLine> pinLines = new Dictionary<string, InventoryLine>();
        BoxChoice destination;
        BoxChoice[] pinChoices;

        IEnumerable<string> PreviousPins(string name) => inventory.Containers.Where(c =>
            inventory.Boxes[c.Index].Homes.TryGetValue(name, out var home) && home.Pinned).Select(c => c.Key);

        BoxChoice[] Destinations() => BoxChoice.Sorted(inventory.Containers)
            .Where(c => inventory.Boxes[c.Index].FitsRules(pinLines.Values.ToArray())).ToArray();

        InventoryPicker PinDestination(BoxChoice[] choices) =>
            new InventoryPicker("Choose a box", choices.Select(c => c.Label),
                Array.FindIndex(choices, c => c.Key == destination?.Key), i => destination = choices[i])
            { Hint = "Choose a destination, then save the rule in Stash. Nothing moves yet." };

        void DrawDestination()
        {
            if (inventoryMessage != null) return;
            var choices = pinChoices ??= Destinations();
            if (choices.Length == 0)
            {
                Text(new Rect(14, 515, 910, 49), "No box fits all selected types. Select fewer or free space and refresh.", 16, Warn);
                return;
            }
            int replaced = pinLines.Keys.SelectMany(PreviousPins).Count(k => k != destination?.Key);
            Text(new Rect(12, 515, 197, 49), $"Destination ({pinLines.Count})" +
                (replaced > 0 ? $"\nReplaces {replaced} pins" : ""), 15, replaced > 0 ? Warn : Secondary);
            if (Selector(new Rect(211, 518, 462, 43), destination?.Label ?? "Choose a box", () => PinDestination(choices))) return;
            if (destination == null) Text(new Rect(682, 515, 240, 49), "Choose before saving", 15, Secondary);
            else if (Button(new Rect(679, 518, 250, 43), $"Save rule for {pinLines.Count} type" + (pinLines.Count == 1 ? "" : "s")))
            {
                var box = CheckBox(inventory.Boxes[destination.Index], destination.Key);
                box.PinForStash(inventory.Memory, destination.Key, pinLines.Values.ToArray(), PreviousPins);
                string saved = destination.Label;
                preview.Reset();
                ResetInventory();
                inventoryMessage = "Saved destination: " + saved + ". Review before moving items.";
            }
        }

        void DrawOrganization(int offset, int rows)
        {
            if (organization == null) return;
            var moves = organization.Moves;
            Text(new Rect(326, 100, 604, 41), organization.Changed ? "Storage changed. Nothing moved. Review the updated moves." :
                showingReceipt ? "Completed moves" :
                "Preview only. Locked slots and overflow boxes stay untouched.", 16);
            Text(new Rect(14, 145, 290, 32), "ITEM", 15, bold: true);
            Text(new Rect(270, 145, 90, 32), "QTY", 15, bold: true);
            Text(new Rect(355, 145, 570, 32), "BOX AND SLOT", 15, bold: true);
            if (moves.Count == 0)
                Text(new Rect(14, 187, 910, 55), inventory.Boxes.Count == 0 ? "No accessible boxes here." :
                    organization.Waiting > 0 ? "Free an unlocked slot in a destination box, then refresh." :
                    "No moves available. Set pins or accepted categories in Storage to move items between boxes.", 16);
            for (int i = offset; i < Math.Min(moves.Count, offset + rows); i++)
            {
                var move = moves[i];
                int y = 179 + (i - offset) * 55;
                Fill(new Rect(5, y, 929, 52), i % 2 == 0 ? Slate : Ink);
                Icon(new Rect(10, y + 2, 48, 48), ItemClass.GetItemClass(move.Item, false)?.GetIconName());
                Text(new Rect(65, y, 202, 32), ItemLabel(move.Item), 15, wrap: true);
                Text(new Rect(65, y + 31, 202, 20), move.Reason, 14, Secondary);
                Text(new Rect(270, y, 84, 52), move.Count.ToString("N0"), 16);
                Text(new Rect(355, y, 575, 26), "From   " + move.From, 15);
                if (organization.PreviousDestinations.TryGetValue(i, out string previous))
                {
                    Replacement(new Rect(355, y + 26, 247, 26), previous, move.To);
                }
                else Text(new Rect(355, y + 26, 575, 26), "To        " + move.To, 15, Complete);
            }
            string summary = $"{moves.Count} moves across all pages   /   {organization.Freed} slots " +
                (showingReceipt ? "freed" : "to free");
            if (organization.Waiting > 0) summary += $"   /   No room for {organization.Waiting} stacks";
            Text(new Rect(14, 515, organization.Changed ? 565 : 685, 49), summary, 16, organization.Waiting > 0 ? Warn : Secondary, wrap: true);
            if (showingReceipt)
            {
                if (FooterAction("New preview")) ResetInventory();
            }
            else
            {
                if (organization.Changed && Button(new Rect(585, 515, 118, 49), "Cancel"))
                { OpenInventory(InventoryPage.Homes); return; }
                if (moves.Count > 0 && FooterAction($"Apply {moves.Count} move" + (moves.Count == 1 ? "" : "s")))
                    ScanInventory(true);
            }
        }

        void DrawHomes(int offset, int rows)
        {
            if (inventory == null) return;
            if (inventory.Boxes.Count == 0) { Text(new Rect(330, 100, 575, 41), "No accessible storage here."); return; }
            if (!boxDetail)
            {
                DrawBoxList(offset, rows);
                return;
            }
            if (Button(new Rect(567, 49, 201, 38), "< All boxes"))
            {
                boxDetail = false;
                ResetInventory();
                return;
            }
            var selectedBox = boxChoices[boxIndex];
            var box = inventory.Boxes[selectedBox.Index];
            string storageKey = selectedBox.Key;
            if (Selector(new Rect(320, 100, 610, 41), $"{boxIndex + 1}/{boxChoices.Length}    {box.Label}", () =>
                new InventoryPicker("Select storage", boxChoices.Select(b => b.Label), boxIndex, i =>
                {
                    PlayerPrefs.SetString(BoxPreference, boxChoices[i].Key);
                    ResetInventory();
                }))) return;
            if (box.Overflow) { Text(new Rect(14, 156, 907, 34), "Overflow storage skips stash rules, pins and learned locations.", 17, Secondary); return; }
            if (DrawStorageControls(box, storageKey)) return;
            if (storageView == StorageView.Rules) { DrawRules(box, storageKey, offset, rows); return; }
            for (int i = offset; i < Math.Min(homeItems.Count, offset + rows); i++)
            {
                int y = 179 + (i - offset) * 55;
                var row = homeItems[i];
                string name = row.Name;
                var home = row.Local;
                Fill(new Rect(5, y, 929, 52), i % 2 == 0 ? Slate : Ink);
                Icon(new Rect(12, y + 2, 48, 48), ItemClass.GetItemClass(name, false)?.GetIconName());
                if (ItemWithCategory(new Rect(67, y, 255, 52), name)) return;
                bool multiple = row.Pins.Length > 1;
                Text(new Rect(327, y, multiple ? 246 : 324, 52), row.Status, 15,
                    row.Pins.Length > 0 ? Color.white : Secondary, wrap: true);
                if (multiple && Button(new Rect(578, y + 5, 78, 42), $"{row.Index + 1}/{row.Pins.Length} >"))
                    row.Index = (row.Index + 1) % row.Pins.Length;
                bool pin = home?.Pinned != true && Button(new Rect(661, y + 5, 123, 42), "Pin here");
                if (pin || ((home?.Pinned == true || home?.EmptySince != null) && Button(new Rect(791, y + 5, 135, 42), "Forget here")))
                {
                    CheckInventoryAccess(GameManager.Instance.World.GetPrimaryPlayer());
                    if (pin) inventory.Memory.Pin(storageKey, name);
                    else inventory.Memory.Forget(storageKey, name);
                    inventory.Memory.Save();
                    RefreshInventory();
                    return;
                }
            }
        }

        void DrawInventoryOptions()
        {
            Fill(new Rect(5, 98, 929, 466), Slate);
            Text(new Rect(22, 112, 292, 44), "Stash mode", 19, Color.white, bold: true);
            var mode = (StashMode)Choice(112, stashModes, (int)inventoryOptions.Mode);
            if (mode != inventoryOptions.Mode) { inventoryOptions.Mode = mode; inventoryOptions.Save(); }
            Text(new Rect(22, 160, 886, 40), "Allow new stacks uses free slots in matching boxes. Overflow also uses the named box as a last resort.", 16);
            Text(new Rect(22, 210, 271, 44), "Overflow box name", 18, Color.white);
            GUI.SetNextControlName("OverflowName");
            baseField ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            editOverflow = GUI.TextField(new Rect(302, 210, 324, 44), editOverflow ?? inventoryOptions.Overflow, 40, baseField);
            Typing = GUI.GetNameOfFocusedControl() == "OverflowName";
            if (editOverflow != inventoryOptions.Overflow)
            {
                if (Button(new Rect(632, 210, 127, 44), "Discard")) { editOverflow = inventoryOptions.Overflow; GUI.FocusControl(null); }
                if (Button(new Rect(765, 210, 150, 44), "Save name"))
                {
                    inventoryOptions.Overflow = editOverflow = editOverflow.Trim();
                    inventoryOptions.Save();
                    GUI.FocusControl(null);
                }
            }
            else SaveStatus(new Rect(640, 210, 262, 44), false);
            Text(new Rect(22, 275, 275, 44), "Forget empty homes after", 18, Color.white);
            QuantityInput(new Rect(357, 275, 124, 44), "MemoryDays", inventoryOptions.Days, 1, 99, days =>
            {
                inventoryOptions.Days = days;
                inventoryOptions.Save();
            });
            Text(new Rect(547, 275, 300, 44), "game days (1–99)", 17, Secondary);
            Text(new Rect(22, 337, 272, 44), "Remote transfers", 18, Color.white);
            if (Button(new Rect(302, 337, 162, 44), inventoryOptions.Remote ? "ON" : "OFF", inventoryOptions.Remote))
            {
                inventoryOptions.Remote = !inventoryOptions.Remote;
                inventoryOptions.Save();
            }
            Text(new Rect(478, 337, 438, 44), Bases.Locations.Count == 1 ?
                "Pin a base near your crates first. Nearby follows you." :
                "Choose a saved base in Stash or Restock to use its storage while away.", 15, wrap: true);
            Text(new Rect(22, 430, 882, 82), "Restock fills locked backpack stacks. Stash leaves all locked slots alone. Prepare can rearrange the toolbelt.", 16, wrap: true);
        }

        void DrawShortcuts()
        {
            Fill(new Rect(5, 98, 929, 466), Slate);
            void Shortcut(int y, bool restock)
            {
                bool immediate = InventoryKeys.Immediate(restock);
                Text(new Rect(22, y, 162, 42), restock ? "Restock" : "Stash", 18, Color.white, bold: true);
                if (Button(new Rect(190, y, 214, 42), InventoryKeys.Label(restock))) InventoryKeys.Cycle(restock);
                bool preview = Button(new Rect(416, y, 244, 42), "Preview", !immediate);
                bool apply = Button(new Rect(670, y, 244, 42), "Immediate", immediate);
                if (immediate ? preview : apply) InventoryKeys.ToggleImmediate(restock);
            }
            Shortcut(108, false);
            Shortcut(157, true);
            Text(new Rect(22, 206, 162, 42), "Prepare loadout", 18, Color.white, bold: true);
            if (Button(new Rect(190, 206, 214, 42), InventoryKeys.PrepareLabel)) InventoryKeys.Cycle(null);
            bool immediate = InventoryKeys.ImmediatePrepare;
            bool preview = Button(new Rect(416, 206, 244, 42), "Preview", !immediate);
            bool apply = Button(new Rect(670, 206, 244, 42), "Immediate", immediate);
            if (immediate ? preview : apply) InventoryKeys.TogglePrepare();
            Text(new Rect(22, 250, 897, 30), "Click a key to change it or turn it off. Hold Shift to preview. On Mac, use Option for Alt.", 16);
            Text(new Rect(22, 280, 897, 30), "Shortcuts use all categories at the selected base. Prepare uses your active loadout.", 16);
            void Option(int y, string title, bool enabled, Action toggle)
            {
                Text(new Rect(22, y, 633, 40), title, 17, Color.white, bold: true);
                if (Button(new Rect(670, y, 244, 40), enabled ? "On" : "Off", enabled)) toggle();
            }
            Option(315, "Craft missing supplies on immediate Restock", InventoryKeys.CraftShortage, InventoryKeys.ToggleCraft);
            Option(362, "Immediate Prepare: allow crafting, upgrades and repairs", InventoryKeys.Spend, InventoryKeys.ToggleSpend);
            Option(409, "Immediate Prepare: unload one nearby vehicle", InventoryKeys.Vehicle, InventoryKeys.ToggleVehicle);
            Option(456, "Prepare progress and ready messages", InventoryKeys.Notify, InventoryKeys.ToggleNotify);
            Text(new Rect(22, 498, 895, 30), "Crafting and repairs also require permission in your loadout.", 16);
            Text(new Rect(22, 529, 895, 30), @"Alt+J   Workshop      Esc   Close      Alt+Down   Refresh      Alt+Up   Reserve      Alt+\   Auto-load", 15);
        }
    }
}
