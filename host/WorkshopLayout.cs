using System;

namespace Workshop
{
    public static class WorkshopTabs
    {
        public const int Craft = 0, Forges = 1, Progress = 2, Bases = 3, Inventory = 4, Settings = 5, Home = 6, Dew = 7;

        // The loader cycles through these indices with the arrow keys.
        static readonly (string Label, int Width)[] tabs =
        {
            ("CRAFT", 78), ("FORGES", 88), ("PROGRESS", 109),
            ("BASES", 75), ("INVENTORY", 121), ("SETTINGS", 103), ("HOME", 75), ("DEW", 75)
        };

        public static int Opening(bool inventoryShortcut, bool hasDraft) =>
            inventoryShortcut ? Inventory : hasDraft ? Craft : Home;

        public static int Count => tabs.Length;
        public static (string Label, int Width) At(int index) => tabs[index];
    }

    public static class WorkshopLayout
    {
        public const int Rows = 6;

        internal static int TurnPage(int offset, int step, int count) =>
            ClampPage(Math.Max(0, offset + step * Rows), Rows, count);

        // Leave room around the frame on large screens. Keep the original fit on small ones.
        public static float Scale(int width, int height)
        {
            float fit = Math.Min(width / 1000f, height / 680f);
            return Math.Min(fit, Math.Max(1.2f, fit * .82f));
        }

        internal static int ClampPage(int offset, int rows, int count) =>
            Math.Min(offset, Math.Max(0, count - 1) / rows * rows);
    }
}
