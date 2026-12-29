using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly string[] sourceChoices = { "Storage first", "Backpack first", "Storage only" };
        static readonly string[] deliveryChoices = { "Leave in tray", "At base", "Remote" };

        int Choice(int y, string[] choices, int selectedIndex)
        {
            for (int i = 0; i < choices.Length; i++)
                if (Button(new Rect(302 + i * 207, y, 201, 44), choices[i], selectedIndex == i)) return i;
            return selectedIndex;
        }

        void DrawSettings()
        {
            for (int y = 96; y < 566; y += 158) Fill(new Rect(2, y, 936, 153), Slate);
            Text(new Rect(20, 108, 270, 44), "Workshop radius", 20, Gold, TextAnchor.MiddleLeft, true);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !WorkshopBase.Pinned;
            for (int i = 1; i <= 6; i++)
            {
                int radius = i * 5;
                if (Button(new Rect(302 + (i - 1) * 104, 108, 98, 44), $"{radius} m", Radius == radius) && radius != Radius)
                {
                    Settings.Save(radius, Settings.Pickup, Settings.Sources);
                    Changed = true;
                }
            }
            GUI.enabled = enabled;
            Text(new Rect(20, 162, 900, 34), "Includes workstations and storage around you or the pinned base.", 17);
            Text(new Rect(20, 196, 900, 36), WorkshopBase.Pinned ? "Stop the base on Craft to change its radius." :
                "A larger radius keeps more chunks active when you pin the base.", 16, Gold);

            Text(new Rect(20, 266, 270, 44), "Job ingredients", 20, Gold, TextAnchor.MiddleLeft, true);
            var sources = (Ingredients)Choice(266, sourceChoices, (int)Settings.Sources);
            if (sources != Settings.Sources) Settings.Save(Radius, Settings.Pickup, sources);
            Text(new Rect(20, 320, 900, 34), "Submitted jobs skip locked slots and the toolbelt. Forge Auto only uses storage.", 17);
            Text(new Rect(20, 354, 900, 36), "Fuel comes from boxes. Forge recipes use the forge's smelted materials.", 16, Gold);

            Text(new Rect(20, 424, 270, 44), "Finished items", 20, Gold, TextAnchor.MiddleLeft, true);
            var pickup = (Delivery)Choice(424, deliveryChoices, (int)Settings.Pickup);
            if (pickup != Settings.Pickup) Settings.Save(Radius, pickup, Settings.Sources);
            Text(new Rect(20, 478, 900, 34), pickup == Delivery.Manual ? "Pick up finished items yourself at each station." :
                pickup == Delivery.Remote ? "Deliver nearby jobs and jobs at the pinned base, even while you're away." :
                "Deliver nearby jobs. With a base pinned, wait until you're inside its radius.", 17);
            Text(new Rect(20, 512, 900, 36), "Each station delivers its batch when finished. Overflow stays in the tray.", 16, Gold);
        }
    }
}
