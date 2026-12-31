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

            HomeRow(97, "Loadout    /    " + (loadouts?.Active?.Name ?? "None selected"),
                readiness?.Summary ?? "Save what you carry to set backpack quantities and toolbelt slots.",
                history.Expedition?.Status ?? readiness?.Gaps.FirstOrDefault() ?? (readiness == null ? "Open Loadouts to get started." :
                    "Prepare previews changes before you apply them."), history.Expedition == null && readiness != null && !readiness.Ready);
            if (Button(new Rect(731, history.Expedition == null ? 149 : 120, 194, 45), readiness == null ? "Loadouts" : "Prepare"))
                OpenInventory(InventoryPage.Loadouts);

            if (history.Expedition != null && Button(new Rect(731, 174, 194, 45), "Stop tracking"))
            {
                history.Expedition = null;
                history.Save();
            }

            var stopped = history.Jobs.FirstOrDefault(j => j.Stopped);
            int trays = history.OrdersInTray;
            HomeRow(252, "Submitted orders    /    All bases",
                $"{history.ActiveOrders} active    /    {history.StoppedOrders} stopped    /    {trays} awaiting pickup",
                stopped != null ? stopped.Name + " at " + stopped.Site.Name + "    /    " + (stopped.Status ?? "Check this order in Progress.") :
                trays > 0 ? "Finished items remain in station trays. Check Progress for locations." :
                Settings.Pickup == Delivery.Manual && history.Jobs.Count > 0 ? "Manual pickup. Collect finished items at their stations." :
                history.ActiveOrders > 0 ? "Open Progress to see ingredients and station queues." :
                "Use the hammer beside a recipe in Crafting to add a job to your plan.", stopped != null || trays > 0);
            if (Button(new Rect(731, 304, 194, 45), "Progress")) RequestedTab = WorkshopTabs.Progress;

            int paused = stationRows.Count(s => s.Paused);
            HomeRow(407, $"Workstations    /    {site.Name}    /    {site.Radius} m",
                loadingStations ? "Loading base..." :
                $"{stationRows.Count} stations    /    {stationRows.Count(s => s.Working)} working    /    {paused} paused",
                paused > 0 ? "Fire off with work waiting. Check fuel and ignition in Workstations." :
                "Automatic forge loading is " + (site.Automatic ? "on." : "off."), paused > 0);
            if (Button(new Rect(731, 434, 194, 45), "Workstations"))
            {
                navigation.Stations = true;
                RequestedTab = WorkshopTabs.Bases;
            }
            if (Button(new Rect(731, 487, 194, 45), "Forges")) RequestedTab = WorkshopTabs.Forges;
            if (warning != null) Fill(new Rect(2, 562, 805, 50), Blocked);
            Text(new Rect(16, 562, 785, 50), warning ?? $"Stash   {InventoryKeys.Label(false)}       Restock   {InventoryKeys.Label(true)}       Prepare   {InventoryKeys.PrepareLabel}",
                15, warning == null ? Secondary : Color.white, wrap: true);
            Text(new Rect(810, 574, 114, 32), "Esc close", 16, Secondary, TextAnchor.MiddleRight);
        }
    }
}
