using System.Runtime.CompilerServices;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        // The host creates a fresh view after a submission or a manual refresh.
        static readonly ConditionalWeakTable<World, Navigation> selections = new ConditionalWeakTable<World, Navigation>();
        internal static Navigation SelectionFor(World world) => selections.GetValue(world, _ => new Navigation());
        Navigation navigation;
        static readonly string[] settingsPages = { "Crafting", "Inventory", "Shortcuts" };
        int? requested;
        public int? RequestedTab
        {
            get
            {
                if (requested == null)
                {
                    requested = navigation.Arrow(Typing, Input.GetKeyDown(KeyCode.LeftArrow), Input.GetKeyDown(KeyCode.RightArrow));
                    if (requested == WorkshopTabs.Inventory)
                        SelectInventory(InventoryPage.Homes);
                }
                return requested;
            }
            set => requested = value;
        }

        void OpenLocations()
        {
            navigation.Stations = false;
            RequestedTab = WorkshopTabs.Bases;
        }

        string PanelTitle(int tab) => tab switch
        {
            WorkshopTabs.Home => "Workshop overview",
            WorkshopTabs.Craft => $"Craft plan   /   {jobs.Count}",
            WorkshopTabs.Progress => "Craft progress",
            WorkshopTabs.Forges => "Forge plan",
            WorkshopTabs.Inventory => inventoryPages[(int)navigation.Inventory],
            WorkshopTabs.Bases => navigation.Stations ? "Workstations" : "Locations",
            _ => settingsPages[(int)navigation.Settings] + " settings"
        };

        void TaskButton(int x, InventoryPage page, int width = 131)
        {
            if (Button(new Rect(x, 9, width, 31), inventoryPages[(int)page],
                navigation.Current == WorkshopTabs.Inventory && navigation.Inventory == page))
            {
                OpenInventory(page);
                loadoutView = LoadoutView.Supplies;
            }
        }

        void DrawNavigation(int tab, string status)
        {
            navigation.Visit(tab);
            Fill(new Rect(0, -30, 940, 644), Ink);
            Text(new Rect(9, -29, 116, 34), "WORKSHOP", 16, Color.white, bold: true);
            for (int i = 0; i < Navigation.Titles.Length; i++)
            {
                var section = (Section)i;
                if (Button(new Rect(126 + i * 139, -27, 135, 32), Navigation.Titles[i], navigation.Active == section))
                {
                    if (section == Section.Manage) OpenInventory(InventoryPage.Homes);
                    else RequestedTab = navigation.Destination(section);
                    return;
                }
            }
            var header = Header(status);
            Text(new Rect(700, -28, 229, 33), header.Indicator, header.Indicator.Length > 27 ? 12 : 14, Secondary, TextAnchor.MiddleRight);
            Text(new Rect(570, 8, 359, 32), header.Context.Length > 0 ? header.Context :
                tab == WorkshopTabs.Inventory && navigation.Inventory == InventoryPage.Find ? "All accessible storage" : "Base   /   " + Bases.Selected.Name,
                15, Color.white, TextAnchor.MiddleRight);
            switch (navigation.Active)
            {
                case Section.Home:
                    if (Button(new Rect(8, 9, 131, 31), "Overview", tab == WorkshopTabs.Home)) RequestedTab = WorkshopTabs.Home;
                    TaskButton(143, InventoryPage.Stash);
                    TaskButton(278, InventoryPage.Restock);
                    TaskButton(413, InventoryPage.Find);
                    break;
                case Section.Crafting:
                    int active = history.ActiveOrders;
                    for (int i = 0; i < Navigation.CraftPanels.Length; i++)
                    {
                        int panel = Navigation.CraftPanels[i];
                        string title = panel == WorkshopTabs.Craft ? "Plan" : panel == WorkshopTabs.Forges ? "Forges" :
                            active == 0 ? "Progress" : $"Progress ({active})";
                        if (Button(new Rect(8 + i * 156, 9, 152, 31), title, tab == panel)) RequestedTab = panel;
                    }
                    break;
                case Section.Manage:
                    TaskButton(8, InventoryPage.Homes, 108);
                    TaskButton(120, InventoryPage.Organize, 108);
                    TaskButton(232, InventoryPage.Loadouts, 108);
                    if (Button(new Rect(344, 9, 86, 31), "Bases", tab == WorkshopTabs.Bases && !navigation.Stations)) OpenLocations();
                    if (Button(new Rect(434, 9, 130, 31), "Workstations", tab == WorkshopTabs.Bases && navigation.Stations))
                    {
                        navigation.Stations = true;
                        RequestedTab = WorkshopTabs.Bases;
                    }
                    break;
                case Section.Settings:
                    for (int i = 0; i < settingsPages.Length; i++)
                        if (Button(new Rect(8 + i * 156, 9, 152, 31), settingsPages[i], (int)navigation.Settings == i))
                        {
                            GUI.FocusControl(null);
                            navigation.Settings = (SettingsPage)i;
                        }
                    break;
            }
        }
    }
}
