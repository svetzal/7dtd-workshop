using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    // The game owns these orders, including cancellation and delivery. Read them
    // directly so they follow the player between bases and survive a planner reload.
    internal sealed class PlayerCrafting
    {
        internal readonly List<(string Name, long Remaining, double Seconds, bool Active)> Jobs =
            new List<(string, long, double, bool)>();
        public string Time => Report.Duration(Jobs.Sum(job => job.Seconds));
        public string BatchCount => Jobs.Count == 1 ? "1 job" : $"{Jobs.Count} jobs";
        public string Activity => Jobs.Count == 0 ? "Idle" : Jobs[0].Active ? "Crafting" : "Waiting";
        public string Current => $"{Jobs[0].Name}   /   {Jobs[0].Remaining:N0} left";

        public void Read(XUiC_CraftingQueue queue)
        {
            Jobs.Clear();
            if (queue == null) return;
            // AddRecipeToCraft fills from the last slot toward the first.
            foreach (var slot in queue.GetRecipesToCraft().Reverse())
            {
                var recipe = slot?.GetRecipe();
                if (recipe == null || slot.GetRecipeCount() <= 0) continue;
                var item = recipe.GetOutputItemClass();
                string name = item == null ? "Unknown item" : SupplyNames.Display(item);
                if (slot.AmountToRepair > 0) name = "Repair " + name;
                Jobs.Add((name, (long)slot.GetRecipeCount() * recipe.count,
                    Math.Max(0, slot.GetTotalRecipeCraftingTimeLeft()), slot.IsCrafting));
            }
        }

        public StationRow Station => new StationRow {
            Name = Jobs.Count == 0 ? "Player" : "Player   /   " + Jobs[0].Name,
            Working = Jobs.Count > 0 && Jobs[0].Active, Activity = Activity,
            Queue = Jobs.Count == 0 ? "Empty" : $"{Jobs.Count}   /   {Time}"
        };
    }

    public sealed partial class Diagnostics
    {
        readonly PlayerCrafting personal = new PlayerCrafting();
        int PlayerRows => personal.Jobs.Count == 0 ? 0 : 1;

        void DrawPlayerQueue(int rows)
        {
            Text(new Rect(340, 44, 580, 38), $"Player    /    {personal.BatchCount}    /    ~{personal.Time} left",
                18, Color.white, TextAnchor.MiddleRight, true);
            Text(new Rect(350, 99, 336, 42), "PLAYER QUEUE", 17, Gold, bold: true);
            int pages = (personal.Jobs.Count + rows - 1) / rows;
            stationPage = Math.Min(stationPage, pages - 1);
            if (stationPage > 0 && Button(new Rect(775, 105, 38, 30), "<")) stationPage--;
            if (pages > 1) Text(new Rect(814, 105, 76, 30), $"{stationPage + 1} / {pages}", 15, Secondary, TextAnchor.MiddleCenter);
            if (stationPage + 1 < pages && Button(new Rect(891, 105, 38, 30), ">")) stationPage++;
            for (int i = 0; i < rows && stationPage * rows + i < personal.Jobs.Count; i++)
            {
                var job = personal.Jobs[stationPage * rows + i];
                int y = 145 + i * 68;
                Fill(new Rect(340, y, 593, 65), job.Active ? Selected : Cell);
                Text(new Rect(352, y, 405, 33), job.Name, 17, Color.white, bold: true);
                Text(new Rect(757, y, 162, 33), $"{job.Remaining:N0} left", 16, Color.white, TextAnchor.MiddleRight);
                Text(new Rect(352, y + 31, 335, 30), job.Active ? "Crafting" : "Queued", 15, job.Active ? Complete : Secondary);
                Text(new Rect(710, y + 31, 209, 30), "~" + Report.Duration(job.Seconds), 15, Color.white, TextAnchor.MiddleRight);
            }
        }
    }
}
