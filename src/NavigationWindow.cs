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
            get => requested ?? navigation.Arrow(Typing, Input.GetKeyDown(KeyCode.LeftArrow), Input.GetKeyDown(KeyCode.RightArrow));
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

        void DrawNavigation(int tab, string status)
        {
            navigation.Visit(tab);
            Fill(new Rect(0, -30, 940, 644), Ink);
            Text(new Rect(9, -29, 116, 34), "WORKSHOP", 16, Color.white, bold: true);
            for (int i = 0; i < Navigation.Titles.Length; i++)
            {
                var section = (Section)i;
                if (Button(new Rect(126 + i * 114, -27, 111, 32), Navigation.Titles[i], navigation.Active == section))
                    RequestedTab = navigation.Destination(section);
            }
            var header = Header(status);
            Text(new Rect(700, -28, 229, 33), header.Indicator, header.Indicator.Length > 27 ? 12 : 14, Secondary, TextAnchor.MiddleRight);
            Text(new Rect(557, 8, 372, 32), header.Context.Length > 0 ? header.Context :
                tab == WorkshopTabs.Inventory && navigation.Inventory == InventoryPage.Find ? "All accessible storage" : "Base   /   " + Bases.Selected.Name,
                15, Color.white, TextAnchor.MiddleRight);
            switch (navigation.Active)
            {
                case Section.Home:
                    if (Button(new Rect(8, 9, 131, 31), "Stash")) OpenInventory(InventoryPage.Stash);
                    if (Button(new Rect(143, 9, 131, 31), "Restock")) OpenInventory(InventoryPage.Restock);
                    if (Button(new Rect(278, 9, 131, 31), "Plan")) RequestedTab = WorkshopTabs.Craft;
                    if (Button(new Rect(413, 9, 131, 31), "Locations")) OpenLocations();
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
                case Section.Inventory:
                    for (int i = 0; i < inventoryPages.Length; i++)
                        if (Button(new Rect(8 + i * 91, 9, 88, 31), inventoryPages[i], (int)navigation.Inventory == i))
                        {
                            navigation.Inventory = (InventoryPage)i;
                            if (navigation.Inventory != InventoryPage.Stash && withBackpack)
                            {
                                cargoVehicle = null;
                                withBackpack = false;
                            }
                            loadoutView = LoadoutView.Supplies;
                            ResetInventory();
                        }
                    break;
                case Section.Bases:
                    if (Button(new Rect(8, 9, 152, 31), "Locations", !navigation.Stations)) OpenLocations();
                    if (Button(new Rect(164, 9, 152, 31), "Workstations", navigation.Stations))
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
