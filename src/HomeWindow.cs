using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        LoadoutReadiness readiness;

        void HomeRow(int y, string title, string summary, string detail, bool attention)
        {
            Fill(new Rect(2, y, 936, 150), Slate);
            Text(new Rect(17, y + 5, 695, 40), title, 19, Color.white, bold: true);
            Text(new Rect(17, y + 45, 695, 40), summary, 17, Color.white);
            Fill(new Rect(8, y + 90, 710, 53), attention ? Blocked : Ink);
            Text(new Rect(17, y + 90, 694, 53), detail, 15, attention ? Color.white : Secondary, wrap: true);
        }

        void DrawHome()
        {
            if (GUI.enabled) stationFrame = Time.frameCount;
            var site = Bases.Selected;
            var warning = history.Warning ?? XUiC_WorkshopPlan.DraftWarning;
            if (refreshFailed) warning = "Refresh failed. Information may be out of date.";
            Text(new Rect(375, 44, 548, 48), $"{jobs.Count} planned    /    {history.ActiveOrders} active    /    {history.StoppedOrders} stopped",
                16, Secondary, TextAnchor.MiddleRight);

            HomeRow(97, "Loadout",
                readiness?.Summary ?? "Save what you carry to set backpack quantities and toolbelt slots.",
                history.Expedition?.Status ?? readiness?.Gaps.FirstOrDefault() ?? (readiness == null ? "Select a saved loadout or create one in Manage > Loadouts." :
                    "Prepare loadout shows what will change before you apply it."), history.Expedition == null && readiness != null && !readiness.Ready);
            if (Button(new Rect(731, history.Expedition == null ? 149 : 120, 194, 45), readiness == null ? "Create loadout" : "Prepare loadout"))
                OpenInventory(InventoryPage.Loadouts);

            if (loadouts != null && loadouts.All.Count > 0 &&
                Selector(new Rect(138, 102, 465, 37), loadouts.Active?.Name ?? "No loadout", () => LoadoutPicker(true))) return;
            if (history.Expedition != null && Button(new Rect(731, 174, 194, 45), "Stop tracking"))
            {
                history.Expedition = null;
                history.Save();
            }

            var stopped = history.Jobs.FirstOrDefault(j => j.Stopped);
            var order = stopped ?? history.Jobs.FirstOrDefault(j => j.InTray) ?? history.Jobs.FirstOrDefault(j => j.Done < j.Total);
            int trays = history.OrdersInTray;
            HomeRow(252, "Submitted orders    /    All bases",
                $"{history.ActiveOrders} active    /    {history.StoppedOrders} stopped    /    {trays} awaiting pickup",
                stopped != null ? stopped.Name + " at " + stopped.Site.Name + "    /    " + (stopped.Status ?? "Check this order in Progress.") :
                order != null ? order.Name + " at " + order.Site.Name + "    /    " + (order.Status ?? TimeLeft(order)) :
                Settings.Pickup == Delivery.Manual && history.Jobs.Count > 0 ? "Manual pickup. Collect finished items at their stations." :
                "Use the hammer beside a recipe in Crafting to add a job to your plan.", stopped != null || trays > 0);
            if (Button(new Rect(731, 279, 194, 45), "Craft plan")) RequestedTab = WorkshopTabs.Craft;
            if (Button(new Rect(731, 332, 194, 45), "Progress"))
            {
                if (order != null)
                {
                    Watch(history.Jobs.IndexOf(order));
                    PageStep = watched / WorkshopLayout.Rows;
                }
                RequestedTab = WorkshopTabs.Progress;
            }

            int paused = stationRows.Count(s => s.Paused);
            HomeRow(407, $"Workstations    /    {site.Name}    /    {site.Radius} m",
                loadingStations ? "Loading base..." :
                $"{stationRows.Count} stations    /    {stationRows.Count(s => s.Working)} working    /    {paused} paused",
                paused > 0 ? "Fire off with work waiting. Check fuel and ignition in Workstations." :
                "Automatic forge loading is " + (site.Automatic ? "on." : "off."), paused > 0);
            if (Button(new Rect(731, 416, 194, 40), "Storage")) OpenInventory(InventoryPage.Homes);
            if (Button(new Rect(731, 462, 194, 40), "Bases")) OpenLocations();
            if (Button(new Rect(731, 508, 194, 40), paused > 0 ? "Workstations" : "Forges"))
            {
                if (paused == 0) RequestedTab = WorkshopTabs.Forges;
                else
                {
                    navigation.Stations = true;
                    RequestedTab = WorkshopTabs.Bases;
                }
            }
            if (warning != null) Fill(new Rect(2, 562, 805, 50), Blocked);
            Text(new Rect(16, 562, 785, 50), warning ?? $"Stash   {InventoryKeys.Label(false)}       Restock   {InventoryKeys.Label(true)}       Prepare loadout   {InventoryKeys.PrepareLabel}",
                15, warning == null ? Secondary : Color.white, wrap: true);
            Text(new Rect(810, 574, 114, 32), "Esc close", 16, Secondary, TextAnchor.MiddleRight);
        }
    }
}
