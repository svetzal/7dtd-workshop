using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        LoadoutReadiness readiness;

        void HomeAction(int x, InventoryPage page, string icon, string title, string description, string shortcut = null)
        {
            var area = new Rect(x, 48, 304, 132);
            bool over = GUI.enabled && area.Contains(Event.current.mousePosition);
            Fill(area, over ? Selected : Slate);
            Fill(new Rect(x, 48, 304, 3), over ? Gold : Cell);
            Icon(new Rect(x + 14, 66, 52, 52), ItemClass.GetItemClass(icon, false)?.GetIconName());
            Text(new Rect(x + 78, 61, 222, 38), title, 21, Color.white, bold: true);
            if (shortcut != null && shortcut != "Off")
                Text(new Rect(x + 78, 98, 210, 24), shortcut, 15, Gold, bold: true);
            Text(new Rect(x + 14, 127, 280, 40), description, 16, Color.white, wrap: true);
            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) OpenInventory(page);
        }

        SubmittedJob HomeOrder => history.Jobs.FirstOrDefault(j => j.Stopped) ??
            history.Jobs.FirstOrDefault(j => j.InTray) ?? history.Jobs.FirstOrDefault(j => j.Done < j.Total);

        void ReviewOrder(SubmittedJob order)
        {
            Watch(history.Jobs.IndexOf(order));
            PageStep = (watched + PlayerRows) / WorkshopLayout.Rows;
            RequestedTab = WorkshopTabs.Progress;
        }

        internal static string FirstBaseAction => Bases.Locations.Count == 1 ? "Pin my first base" : null;

        void DrawHome()
        {
            if (GUI.enabled) stationFrame = Time.frameCount;
            var site = Bases.Selected;
            Text(new Rect(16, 6, FirstBaseAction == null ? 440 : 224, 36), $"{site.Name}    /    {site.Radius} m", 18, Gold, bold: true);
            if (FirstBaseAction != null && Button(new Rect(244, 4, 219, 39), FirstBaseAction))
            {
                BeginEdit(true);
                OpenLocations();
                return;
            }
            int stopped = history.StoppedOrders, trays = history.OrdersInTray;
            if (stopped + trays > 0)
                Text(new Rect(470, 6, 445, 36), (stopped > 0 ? $"{stopped} stopped    " : "") +
                    (trays > 0 ? $"{trays} awaiting pickup" : ""), 16, Warn, TextAnchor.MiddleRight);
            HomeAction(6, InventoryPage.Stash, "cntWoodWritableCrate", "Stash loot", "Put loot away in your boxes.", InventoryKeys.Label(false));
            HomeAction(318, InventoryPage.Restock, "backpackSmall", "Restock supplies", "Refill your backpack.", InventoryKeys.Label(true));
            HomeAction(630, InventoryPage.Find, "meleeToolFlashlight02", "Find an item", "Search your storage.");

            Fill(new Rect(6, 190, 928, 147), Slate);
            Text(new Rect(21, 198, 205, 37), "YOUR NEXT TRIP", 17, Gold, bold: true);
            bool saved = loadouts?.All.Count > 0;
            if (ReviewButton(new Rect(491, 198, 178, 39))) return;
            if (saved && Selector(new Rect(221, 198, suggestions?.Offers.Count > 0 ? 262 : 448, 39), loadouts.Active?.Name ?? "No loadout", () => LoadoutPicker(true))) return;
            var expedition = history.Expedition;
            string detail = expedition?.Status ?? readiness?.Gaps.FirstOrDefault();
            if (readiness == null)
            {
                Text(new Rect(21, 242, 655, 36), saved ? "Choose a loadout above or create another one." :
                    "Want to carry the same gear every trip?", 19, Color.white, bold: true);
                Text(new Rect(21, 279, 655, 43), "Save your backpack quantities and toolbelt positions as a loadout.", 16);
            }
            else
            {
                bool packed = readiness.Ready && loadouts.Active.Configured;
                Text(new Rect(21, 241, 655, 37), readiness.Summary, 18, packed ? Complete : Color.white, bold: true);
                if (detail != null)
                {
                    Fill(new Rect(16, 281, 660, 48), Ink);
                    Text(new Rect(23, 281, 646, 48), detail, 16, expedition == null ? Warn : Color.white, wrap: true);
                }
            }
            if (Button(new Rect(690, 211, 229, 48), readiness == null ?
                (saved ? "Create loadout" : "Save my first loadout") : "Prepare"))
                OpenInventory(InventoryPage.Loadouts);
            if (expedition != null)
            {
                if (Button(new Rect(690, 270, 229, 45), "Stop tracking"))
                {
                    history.Expedition = null;
                    history.Save();
                }
            }
            else if (readiness != null && InventoryKeys.PrepareLabel != "Off")
                Text(new Rect(690, 266, 229, 32), InventoryKeys.PrepareLabel, 15, Gold, TextAnchor.MiddleCenter);

            bool showCrafting = PlayerRows > 0 || history.Jobs.Count > 0 || jobs.Count > 0 || !saved;
            if (showCrafting) DrawHomeCrafting();
            int paused = stationRows.Count(s => s.Paused);
            if (loadingStations || stationRows.Count > 0)
            {
                int top = showCrafting ? 494 : 347;
                Fill(new Rect(6, top, 928, 63), paused > 0 ? Blocked : Slate);
                Text(new Rect(21, top + 2, 650, 58), loadingStations ? "Loading workstations..." :
                    paused > 0 ? $"Work waiting at {paused} unlit {(paused == 1 ? "station" : "stations")}. Check Fuel and select Turn On." :
                    $"{stationRows.Count} {(stationRows.Count == 1 ? "workstation" : "workstations")}    /    {stationRows.Count(s => s.Working)} working", 17, Color.white, wrap: true);
                if (Button(new Rect(690, top + 9, 229, 45), "Workstations"))
                {
                    navigation.Stations = true;
                    RequestedTab = WorkshopTabs.Bases;
                }
            }
            var warning = history.Warning ?? XUiC_WorkshopPlan.DraftWarning;
            if (refreshFailed) warning = "Refresh failed. Information may be out of date.";
            if (warning != null)
            {
                Fill(new Rect(2, 562, 805, 50), Blocked);
                Text(new Rect(16, 562, 785, 50), warning, 15, Color.white, wrap: true);
            }
            Text(new Rect(810, 574, 114, 32), "Esc close", 16, Secondary, TextAnchor.MiddleRight);
        }

        void DrawHomeCrafting()
        {
            var order = HomeOrder;
            bool manual = Settings.Pickup == Delivery.Manual && history.Jobs.Count > 0;
            Fill(new Rect(6, 347, 928, 137), Slate);
            Text(new Rect(21, 352, 185, 33), "CRAFTING", 17, Gold, bold: true);
            if (PlayerRows > 0 && (order == null || (!order.Stopped && !order.InTray)))
            {
                Text(new Rect(180, 352, 495, 33), "Player   /   " + personal.Activity, 17, Color.white, bold: true);
                Text(new Rect(21, 390, 650, 45), personal.Current, 19, Color.white, wrap: true);
                Text(new Rect(21, 437, 650, 35), $"Player queue   /   {personal.BatchCount}   /   ~{personal.Time} left", 16, Secondary);
                if (Button(new Rect(690, 363, 229, 46), "Progress"))
                {
                    Watch(-1);
                    RequestedTab = WorkshopTabs.Progress;
                }
            }
            else if (order != null)
            {
                Text(new Rect(180, 352, 495, 33), $"{order.Name} x{order.Total:N0}    /    {order.Site.Name}", 17, Color.white, bold: true);
                Fill(new Rect(16, 390, 660, 55), order.Stopped ? Blocked : Ink);
                string status = order.Stopped ? "Stopped. " + (order.Status ?? "Check the station queue.") :
                    order.InTray ? "Awaiting pickup" : order.Status ?? TimeLeft(order);
                Text(new Rect(23, 390, 645, 55), status, 16, Color.white, wrap: true);
                Meter(21, 459, 649, order.FinishedWork, order.PlannedWork);
                if (Button(new Rect(690, 363, 229, 46), order.Stopped ? "Review order" : "Progress")) ReviewOrder(order);
            }
            else
            {
                Text(new Rect(21, 392, 647, 66), manual ? "Collect finished items from Output at each workstation." :
                    jobs.Count > 0 ? "Review your plan before you spend materials." :
                    history.Jobs.Count > 0 ? "Crafting complete. Check Progress for details." :
                    "To start a batch, select a recipe in the game's Crafting window and click the hammer beside its name.", 17, Color.white, wrap: true);
                if (history.Jobs.Count > 0 && Button(new Rect(690, 363, 229, 46), "Progress")) RequestedTab = WorkshopTabs.Progress;
            }
            if (jobs.Count > 0 && Button(new Rect(690, 420, 229, 46), $"Craft plan ({jobs.Count})")) RequestedTab = WorkshopTabs.Craft;
        }
    }
}
