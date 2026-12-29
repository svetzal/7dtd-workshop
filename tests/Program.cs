using System;
using System.Linq;
using Workshop;

static void Check(bool pass, string scenario)
{
    if (!pass) throw new Exception(scenario);
}

Check(Report.InRange(-9, 12, 0) && !Report.InRange(9, 12, .5f), "Spherical scan boundary");
Check(Report.CanInspect(true, true, false), "Owned storage");
Check(!Report.CanInspect(true, false, false), "Someone else's box");
Check(!Report.CanInspect(false, true, false), "World loot");
Check(!Report.CanInspect(true, true, true), "Busy container");
var totals = Report.Totals(new[] { ("Iron", 19), ("Clay", 2), ("Iron", 4) });
Check(totals.SequenceEqual(new[] { "Clay   x2", "Iron   x23" }), "Combine stacks across boxes");
Check(Report.Remaining(3, 4, 10) == 24 && Report.Remaining(0, 4, 10) == 0, "Partial first item");
Check(Report.Fuel(false, false, 0, 300, 0, 50) == "No fuel required", "Unfuelled workbench");
Check(Report.Fuel(true, false, 0, 0, 0, 50).EndsWith("Empty"), "Idle campfire");
Check(Report.Fuel(true, true, 2100, 1000, 2100, 50) == "Burning   35:00 fuel   Covered",
    "One fire covers the queue during a 6000 iron melt");
Check(Report.Fuel(true, false, 50, 0, 101, 50) == "Off   0:50 fuel   Short 0:51 (~2 wood)",
    "Round up for a forge with only smelting left");
Check(Report.Fuel(true, true, 10, 71.5, 7, 0).EndsWith("Short 1:02"), "No wood definition");
Check(Report.RecipeLine("Steel", false, "Crucible") == "Steel   [locked]   [needs Crucible]",
    "Tool and unlock are independent");
Check(Report.RecipeLine("Glue", true, null) == "Glue", "No known lock or missing tool");
