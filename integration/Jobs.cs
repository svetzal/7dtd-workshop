using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Workshop;

class Jobs
{
    static void Check(bool ok, string failure)
    {
        if (!ok) throw new Exception(failure);
    }

    static Recipe Make(float seconds)
    {
        var recipe = (Recipe)FormatterServices.GetUninitializedObject(typeof(Recipe));
        recipe.craftingTime = seconds;
        return recipe;
    }

    static void Main()
    {
        var mix = Make(2);
        var dinner = Make(5);
        var jobs = XUiC_WorkshopPlan.Jobs;
        XUiC_WorkshopPlan.Edit(false, false, mix, 6, 0);
        XUiC_WorkshopPlan.Edit(true, false, null, 1, 0);
        XUiC_WorkshopPlan.Edit(true, false, mix, 0, 0);
        Check(jobs.Count == 0, "Accepted multiplayer or missing selection");
        XUiC_WorkshopPlan.Edit(true, false, mix, 6, 0);
        XUiC_WorkshopPlan.Edit(true, false, dinner, 3, 1);
        Check(jobs.Count == 2 && jobs[0].Recipe == mix && jobs[1].Tier == 1, "Lost selection");
        var stations = new List<CraftStation> {
            new CraftStation { Name = "Mixer A", Seconds = 4, FreeSlots = 1, Accepts = r => r == mix },
            new CraftStation { Name = "Mixer B", FreeSlots = 1, Accepts = r => r == mix },
            new CraftStation { Name = "Grill", FreeSlots = 1, Accepts = r => r == dinner },
            new CraftStation { Name = "Full", FreeSlots = 0, Accepts = r => true }
        };
        string[] Plan(int i) => CraftPlan.Assign(stations, jobs[i].Recipe, jobs[i].Count).ToArray();
        Check(Plan(0).SequenceEqual(new[] { "Mixer A    x2", "Mixer B    x4" }), "Uneven mixer finish times");
        Check(Plan(0).Single().StartsWith("No matching"), "Overbooked mixer");
        Check(Plan(1).Single() == "Grill    x3", "Mixers blocked cooking");
        XUiC_WorkshopPlan.Edit(true, true, null, 0, 0);
        Check(jobs.Count == 1 && jobs[0].Recipe == mix, "Undo removed wrong job");
        var shutdown = new ModEvents.SWorldShuttingDownData();
        XUiC_WorkshopPlan.ResetPlan(ref shutdown);
        Check(jobs.Count == 0, "Jobs crossed worlds");
        Console.WriteLine("Craft plans passed selection, access, mixer split, independent cooking, undo and world reset.");
    }
}
