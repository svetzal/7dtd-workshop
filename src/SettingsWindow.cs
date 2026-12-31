using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly string[] recipeChoices = { "As selected", "Fewer inputs", "Fastest" };
        static readonly string[] sourceChoices = { "Storage first", "Backpack first", "Storage only" };
        static readonly string[] deliveryChoices = { "Leave in Output", "At base", "Remote" };

        int Choice(int y, string[] choices, int selectedIndex)
        {
            for (int i = 0; i < choices.Length; i++)
                if (Button(new Rect(302 + i * 207, y, 201, 44), choices[i], selectedIndex == i)) return i;
            return selectedIndex;
        }

        void DrawSettings()
        {
            for (int y = 96; y < 566; y += 118) Fill(new Rect(2, y, 936, 113), Slate);
            Text(new Rect(20, 108, 270, 44), "Workshop radius", 20, Color.white, TextAnchor.MiddleLeft, true);
            for (int i = 1; i <= 6; i++)
            {
                int radius = i * 5;
                if (Button(new Rect(302 + (i - 1) * 104, 108, 98, 44), $"{radius} m", Radius == radius) && radius != Radius)
                {
                    Settings.Save(radius, Settings.Pickup, Settings.Sources, Settings.Preference);
                    Changed = true;
                }
            }
            Text(new Rect(20, 161, 900, 36), "Nearby scans and new bases use this radius. Edit saved locations in Bases.", 16);

            Text(new Rect(20, 226, 270, 44), "Job ingredients", 20, Color.white, TextAnchor.MiddleLeft, true);
            var sources = (Ingredients)Choice(226, sourceChoices, (int)Settings.Sources);
            Text(new Rect(20, 279, 900, 36), "Locked slots and the toolbelt stay protected. Fuel and forge Auto-load use storage only.", 16);

            Text(new Rect(20, 344, 270, 44), "Recipe preference", 20, Color.white, TextAnchor.MiddleLeft, true);
            var preference = (RecipePreference)Choice(344, recipeChoices, (int)Settings.Preference);
            Text(new Rect(20, 397, 900, 36), preference == RecipePreference.Selected ? "Use the recipe you added with the crafting hammer." :
                preference == RecipePreference.Fastest ? "Choose the earliest finish for the same output, including current station queues." :
                "Minimize ingredient units for the same output. Fuel is checked separately.", 16);

            Text(new Rect(20, 462, 270, 44), "Finished items", 20, Color.white, TextAnchor.MiddleLeft, true);
            var pickup = (Delivery)Choice(462, deliveryChoices, (int)Settings.Pickup);
            Text(new Rect(20, 515, 900, 36), pickup == Delivery.Manual ? "Collect finished items from Output at each workstation." :
                pickup == Delivery.Remote ? "Deliver nearby jobs and jobs at saved bases, even while you're away." :
                "Deliver nearby jobs. For a named base, enter its radius to collect each stage.", 16);
            if (sources != Settings.Sources || preference != Settings.Preference || pickup != Settings.Pickup)
            {
                Changed = sources != Settings.Sources || preference != Settings.Preference;
                if (Changed) { results = null; detailPage = 0; }
                Settings.Save(Radius, pickup, sources, preference);
            }
        }
    }
}
