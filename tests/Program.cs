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

static Forge EmptyForge(int n) => new Forge
{
    Name = $"Forge {n}",
    Iron = new Feed { Room = 30000, SecondsEach = .5 },
    Clay = new Feed { Room = 6000, SecondsEach = 2 }
};

foreach (int count in new[] { 1, 3, 4, 5, 7, 19 })
{
    var group = Enumerable.Range(1, count).Select(EmptyForge);
    var plan = ForgePlan.Distribute(group, 6000, 6001, 6000, 6000);
    Check(plan.Length == count && plan.Sum(r => r.Iron) == 6000 &&
        plan.Sum(r => r.Clay) == Math.Min(6001, 6000 * count), "Conserve both materials");
    Check(plan.Max(r => r.Iron) - plan.Min(r => r.Iron) <= 1 &&
        plan.Max(r => r.Clay) - plan.Min(r => r.Clay) <= 1, "Even shares with remainders");
}

var five = Enumerable.Range(1, 5).Select(EmptyForge).ToList();
var preview = ForgePlan.Preview(five, 6000, 10000, 25, 6000, 6000, 50, 100);
Check(preview.Lines.Count == 18 && preview.Lines.Count(l =>
    l.Contains("Iron 0 + 1,200") && l.Contains("Clay 0 + 1,500")) == 5, "Five forges fit on one page");
Check(preview.Lines[0].Contains("50:00") && preview.Lines[1].Contains("2,500 left") &&
    preview.Lines[2].Contains("300 wood or 150 coal"), "Parallel finish and total fuel");
var loaded = EmptyForge(1);
loaded.Slots[0] = "Iron x1000";
loaded.Iron.Loaded = 1000;
loaded.Iron.Remaining = 499.5;
loaded.Queue = 600;
loaded.Fuel = 510;
var pair = ForgePlan.Distribute(new[] { loaded, EmptyForge(2) }, 1200, 40, 1500, 1500);
Check(pair[0].Iron == 100 && pair[1].Iron == 1100 && pair.All(r => r.Clay == 20),
    "Catch up the emptier forge without moving existing stock");
Check(pair[0].Finish == 549.5 && pair[0].Shortfall == 90, "Partial melt, longer queue and fuel on hand");
loaded.Slots[1] = "Lead x50";
loaded.Iron.Room = 3;
var busy = new Forge { Name = "Busy", Unavailable = "In use" };
var blocked = ForgePlan.Preview(new() { loaded, busy, EmptyForge(3) }, 3000, 2100, 25, 6000, 6000, 50, 100);
Check(blocked.Lines.Any(l => l.Contains("1,000 + 3 (cap)") && l.Contains("Clay 0 + 0 (no slot)")) &&
    blocked.Lines.Any(l => l.Contains("In use")) && blocked.Lines[1].Contains("1,497 left"),
    "Reserve capacity and exclude busy or blocked slots");
var single = EmptyForge(1);
single.Slots[0] = "Lead x50";
single.Melt = 780;
var limited = ForgePlan.Distribute(new[] { single }, 100, 200, 1500, 1500).Single();
Check(limited.Clay == 200 && limited.Iron == 0 && limited.Finish == 780, "One empty slot never takes both resources");
Check(ForgePlan.Preview(new(), 4, 8, 100, 6000, 6000, 0, 0).Lines[0].StartsWith("0 forges"),
    "Empty area");
Check(ForgePlan.RawCapacity(30000, 29989, 5) == 2 && ForgePlan.RawCapacity(30000, 30004, 1) == 0,
    "Clay weight, indivisible items and overfilled reserves");
foreach (int target in new[] { 25, 50, 75, 100 })
{
    var view = ForgePlan.Preview(new() { EmptyForge(1) }, 9000, 9000, target, 6000, 4000, 50, 100);
    Check(view.Lines[4].Contains($"Iron 0 + {60 * target:N0} (target)") &&
        view.Lines[4].Contains($"Clay 0 + {40 * target:N0} (target)"), "Independent stack sizes");
}

static Forge BatchForge(int n)
{
    var f = EmptyForge(n);
    foreach (var m in SmallBatches.Materials)
        f.Feeds[m] = new Feed { Room = 6000, SecondsEach = m == MaterialKind.Clay ? 5 : 1 };
    return f;
}

var supply = SmallBatches.Materials.ToDictionary(m => m, m => 1000L);
var bank = Enumerable.Range(1, 5).Select(BatchForge).ToList();
var batches = SmallBatches.Plan(bank, supply);
Check(batches.Count == 10 && batches.Select(b => b.Material).Distinct().Count() == 6 &&
    batches.GroupBy(b => b.Material).All(g => g.Count() <= 2), "Cover all six, share ten slots evenly");
Check(batches.All(b => b.Seconds <= 120 && b.Count == (b.Material == MaterialKind.Clay ? 24 : 50)),
    "Stop at either limit");
Check(batches.Where(b => b.Forge == bank[0]).Select(b => b.Material)
    .SequenceEqual(new[] { MaterialKind.Iron, MaterialKind.Clay }), "Pair iron and clay on equal balances");
var small = SmallBatches.Preview(bank, supply, 50, 100);
Check(small.Lines.Count == 18 && small.Lines[0].Contains("2:00") &&
    small.Lines[4].Contains("Clay +24 (~2:00)") && small.Lines[5].Contains("3 wood or 2 coal"),
    "Show per-slot times and shared fire");
Check(supply.Values.All(x => x == 1000) && bank.All(f => f.Slots.All(s => s == null)),
    "Preview leaves stock and forge slots untouched");

var rotating = BatchForge(1);
rotating.Slots[0] = "Iron x200";
rotating.Iron.Committed = 200;
rotating.Melt = 200;
rotating.Queue = 230;
rotating.Fuel = 170;
rotating.Clay.SecondsEach = 121;
rotating.Feeds[MaterialKind.Brass].Room = 0;
rotating.Feeds[MaterialKind.Lead].Committed = 20;
var next = SmallBatches.Plan(new() { rotating, busy }, supply).Single();
Check(next.Slot == 1 && next.Material == MaterialKind.Sand, "Skip occupied, busy, capped and too slow");
var partial = SmallBatches.Preview(new() { rotating, busy }, supply, 50, 100);
Check(partial.Lines[4].Contains("Iron x200 (in place)") && partial.Lines[5].Contains("Extra 1:00")
    && partial.Lines.Last().Contains("In use"), "Keep current loads and fuel the longer queue");
rotating.Slots[1] = "Sand x10";
Check(!SmallBatches.Plan(new() { rotating }, supply).Any(), "Wait for a free slot");

var scarce = SmallBatches.Materials.ToDictionary(m => m, m => m == MaterialKind.Iron ? 17L : 0L);
var shared = SmallBatches.Plan(bank, scarce);
Check(shared.Sum(b => b.Count) == 17 && shared.All(b => b.Count == 1 || b.Count == 2),
    "Share scarce supply without overspending");
var nearCap = BatchForge(1);
nearCap.Iron.Room = 3;
Check(SmallBatches.Plan(new() { nearCap }, scarce).Sum(b => b.Count) == 3, "Slots share the forge cap");
nearCap.Iron.SecondsEach = 2.41;
nearCap.Iron.Room = 6000;
scarce[MaterialKind.Iron] = 200;
Check(SmallBatches.Plan(new() { nearCap }, scarce).All(b => b.Count == 49), "Round fractional loads down");
scarce[MaterialKind.Iron] = 0;
Check(SmallBatches.Preview(bank, scarce, 50, 100).Lines[4].Contains("No eligible stock"),
    "Empty boxes leave slots unassigned");

var liveStock = SmallBatches.Materials.ToDictionary(m => m, m => 1000L);
var liveBank = Enumerable.Range(1, 5).Select(BatchForge).ToList();
var loads = LoadOrder.Plan(liveBank, liveStock, null, 6000, 6000);
Check(loads.Count == 5 && loads.Values.All(o => o.Inputs.Count == 2) &&
    loads.Values.SelectMany(o => o.Inputs.Values).Select(i => i.Material).Distinct().Count() == 6,
    "Small batches load both visible slots across the bank");
var hearth = liveBank[0];
hearth.Slots[0] = "Iron x30";
hearth.Slots[1] = "Clay x10";
hearth.Iron.Loaded = 30;
hearth.Iron.Slot = 0;
hearth.Clay.Loaded = 10;
hearth.Clay.Slot = 1;
hearth.Melt = 50;
hearth.Queue = 130;
hearth.Fuel = 20;
var running = LoadOrder.Plan(new() { hearth, busy }, liveStock, null, 6000, 6000);
Check(running.Count == 1 && running[hearth].Inputs.Count == 0 && running[hearth].FuelNeeded(hearth) == 110,
    "Pause new batches while slots melt, still cover the queue and skip the busy forge");
hearth.Slots[1] = null;
hearth.Clay.Loaded = 0;
hearth.Clay.Slot = -1;
var refill = LoadOrder.Plan(new() { hearth }, liveStock, null, 6000, 6000)[hearth];
Check(refill.Inputs.Count == 1 && refill.Inputs.ContainsKey(1), "Return to a newly free slot");
var topUp = LoadOrder.Plan(new() { hearth }, liveStock, 25, 600, 800)[hearth];
Check(topUp.Inputs[0] == (MaterialKind.Iron, 120) && topUp.Inputs[1] == (MaterialKind.Clay, 200),
    "Top up an existing stack and start a second material");
hearth.Iron.Loaded = 150;
hearth.Clay.Loaded = 200;
hearth.Clay.Slot = 1;
hearth.Slots[1] = "Clay x200";
Check(LoadOrder.Plan(new() { hearth }, liveStock, 25, 600, 800)[hearth].Inputs.Count == 0,
    "Do not keep adding above the selected floor");
Check(LoadOrder.FuelItems(101, 100, 10) == 2 && LoadOrder.FuelItems(101, 100, 1) == 1 &&
    LoadOrder.FuelItems(0, 100, 10) == 0 && LoadOrder.FuelItems(10, 0, 1) == 0, "Fuel rounding and limits");

var auto = new ForgeRun();
var session = new object();
int passes = 0;
string Pass() => (++passes).ToString();
auto.Tick(session, true, false, 0);
Check(passes == 0 && !auto.Active, "No transfers before opt-in");
auto.Start(session, Pass);
auto.Tick(session, true, false, 0);
auto.Tick(session, true, false, 1);
auto.Tick(session, true, true, 2);
Check(passes == 1 && auto.Active, "Throttle and pause during manual access");
auto.Tick(session, true, false, 3);
Check(passes == 2, "Resume after access ends");
auto.Tick(session, false, false, 5);
auto.Tick(session, true, false, 7);
Check(passes == 2 && !auto.Active, "A visitor ends the run until re-enabled");
auto.Start(session, Pass);
auto.Tick(new object(), true, false, 9);
Check(!auto.Active && passes == 2, "Never carry an active run into another world");
auto.Start(session, Pass);
auto.Stop();
auto.Tick(session, true, false, 10);
Check(passes == 2, "Stop survives the next pass");
auto.Start(session, () => throw new InvalidOperationException());
try { auto.Tick(session, true, false, 11); }
catch (InvalidOperationException) {}
Check(!auto.Active && auto.Status.Contains("Stopped"), "Stop on a transfer error");

// A large iron reserve elsewhere must not make this forge keep taking lead.
var local = BatchForge(1);
var distant = BatchForge(2);
distant.Slots[0] = "Iron";
distant.Slots[1] = "Clay";
foreach (var material in SmallBatches.Materials)
    if (material != MaterialKind.Lead) distant.Feeds[material].Committed = 9000;
local.Feeds[MaterialKind.Lead].Committed = 800;
local.Slots[0] = "Stone";
local.Feeds[MaterialKind.Stone].Loaded = 10;
local.Feeds[MaterialKind.Stone].Committed = 50;
var refills = new System.Collections.Generic.List<MaterialKind>();
for (int pass = 0; pass < 16; pass++)
{
    var batch = SmallBatches.Plan(new() { local, distant }, supply).Single();
    refills.Add(batch.Material);
    local.Feeds[batch.Material].Committed += batch.Count;
}
Check(!refills.Contains(MaterialKind.Lead) && !refills.Contains(MaterialKind.Stone)
    && refills.Distinct().Count() == 4, "Balance repeated single-slot refills locally without duplicating the occupied material");
var lowLead = BatchForge(3);
foreach (var feed in lowLead.Feeds.Values) feed.Committed = 300;
lowLead.Feeds[MaterialKind.Lead].Committed = 0;
var mixed = SmallBatches.Plan(new() { lowLead, local }, supply);
Check(mixed.Any(b => b.Forge == lowLead && b.Material == MaterialKind.Lead) &&
    !mixed.Any(b => b.Forge == local && b.Material == MaterialKind.Lead),
    "Send lead to the forge that is low on it");

var button = new ForgeRun();
var factory = new SelectedStrategy();
Check(button.ButtonLabel == "Auto OFF", "Start with a visible off state");
button.Select(3);
button.Toggle(session, factory, true);
Check(!button.Active, "Stale scans cannot start a run");
button.Toggle(session, null, false);
Check(!button.Active, "A view without automation cannot start a run");
button.Toggle(session, factory, false);
button.Tick(session, true, false, 20);
Check(button.ButtonLabel == "Auto ON" && button.Status == "On   75%", "Click starts selected stockpile");
button.Toggle(session, factory, false);
button.Tick(session, true, false, 25);
Check(button.ButtonLabel == "Auto OFF" && button.Status == "Off", "Second click stops replenishment");
button.Select(0);
button.Toggle(session, factory, false);
button.Tick(session, true, false, 30);
Check(button.Status == "On   Small batches", "Restart with the newly selected strategy");

foreach (var (index, expected) in new[] { (4, "100%"), (1, "25%"), (3, "75%"), (2, "50%"), (0, "Small batches") })
{
    button.Select(index);
    Check(!button.Active, "Changing strategy stops automatic loading");
    button.Toggle(session, factory, false);
    button.Select(index);
    button.Tick(session, true, false, 40);
    Check(button.Active && button.Status == "On   " + expected,
        "A direct choice starts the requested strategy and reselecting it keeps it running");
}

sealed class SelectedStrategy : IForgeAutomation
{
    public Func<string> CreatePass(int? percent) => () => percent.HasValue ? $"{percent}%" : "Small batches";
}
