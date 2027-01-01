namespace Workshop
{
    internal enum Section { Home, Crafting, Manage, Settings }
    internal enum InventoryPage { Stash, Restock, Homes, Loadouts, Find, Organize }
    internal enum SettingsPage { Crafting, Inventory, Shortcuts }

    // The loader still needs the exact panel for native submit and forge controls.
    internal sealed class Navigation
    {
        public static readonly string[] Titles = { "HOME", "CRAFTING", "MANAGE", "SETTINGS" };
        public static readonly int[] CraftPanels = { WorkshopTabs.Craft, WorkshopTabs.Progress, WorkshopTabs.Forges, WorkshopTabs.Dew };
        public int Current { get; private set; } = WorkshopTabs.Craft;
        int crafting = WorkshopTabs.Craft;
        public InventoryPage Inventory { get; set; }
        public bool Stations;
        public SettingsPage Settings;
        public Section Active => Current switch
        {
            WorkshopTabs.Home => Section.Home,
            WorkshopTabs.Inventory => Inventory == InventoryPage.Stash || Inventory == InventoryPage.Restock ||
                Inventory == InventoryPage.Find ? Section.Home : Section.Manage,
            WorkshopTabs.Bases => Section.Manage,
            WorkshopTabs.Settings => Section.Settings,
            _ => Section.Crafting
        };

        public void Visit(int tab)
        {
            Current = tab;
            if (Active == Section.Crafting) crafting = tab;
        }

        public int Destination(Section section) => section switch
        {
            Section.Home => WorkshopTabs.Home,
            Section.Manage => WorkshopTabs.Inventory,
            Section.Settings => WorkshopTabs.Settings,
            _ => crafting
        };

        public int? Arrow(bool typing, bool left, bool right)
        {
            if (typing || left == right) return null;
            int index = ((int)Active + (left ? -1 : 1) + Titles.Length) % Titles.Length;
            return Destination((Section)index);
        }

        public static int? AfterSubmission(int submitted, int remaining) =>
            submitted > 0 && remaining == 0 ? WorkshopTabs.Progress : (int?)null;
    }
}
