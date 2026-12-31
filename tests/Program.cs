using System;
using System.Linq;
using Workshop;

static void Check(bool pass, string scenario)
{
    if (!pass) throw new Exception(scenario);
}

foreach (bool restockKey in new[] { false, true })
{
    Check(InventoryShortcut.Choose(restockKey, false, false, false, true) == InventoryAction.Preview,
        "Craft permission must not enable immediate transfers");
    Check(InventoryShortcut.Choose(restockKey, true, true, true, true) == InventoryAction.Preview,
        "Shift must force a preview");
    Check(InventoryShortcut.Choose(restockKey, false, restockKey, !restockKey, false) == InventoryAction.Preview,
        "The other shortcut's setting must not change this one");
}
Check(InventoryShortcut.Choose(false, false, true, false, true) == InventoryAction.Stash &&
    InventoryShortcut.Choose(true, false, false, true, false) == InventoryAction.Restock &&
    InventoryShortcut.Choose(true, false, false, true, true) == InventoryAction.RestockAndCraft,
    "Immediate Restock needs separate crafting permission");

Check(InventoryShortcut.ChoosePrepare(false, false, true) == InventoryAction.Preview &&
    InventoryShortcut.ChoosePrepare(true, true, true) == InventoryAction.Preview &&
    InventoryShortcut.ChoosePrepare(false, true, false) == InventoryAction.Prepare &&
    InventoryShortcut.ChoosePrepare(false, true, true) == InventoryAction.PrepareAndSpend,
    "Prepare must honour preview and spending permissions");
var delayed = new InventoryShortcut(InventoryAction.Stash, 20);
int transfers = 0;
string ApplyShortcut(InventoryAction action) { transfers++; return action.ToString(); }
Check(delayed.Advance(21, false, true, () => false, ApplyShortcut, "Home") == null && transfers == 0,
    "A loading base must wait without moving items");
Check(delayed.Advance(22, false, true, () => true, ApplyShortcut, "Home") == "Stash" && transfers == 1,
    "The loaded base must apply the requested transfer");
foreach (var (now, interrupted, inReach, expected) in new[] {
    (22f, true, true, ""), (22f, false, false, "Outside Home"), (30f, false, true, "Storage took too long") })
{
    var request = new InventoryShortcut(InventoryAction.Restock, 20);
    Check(request.Advance(now, interrupted, inReach, () => true, ApplyShortcut, "Home").StartsWith(expected),
        "Wrong cancellation reason");
    request.Advance(31, false, true, () => true, ApplyShortcut, "Home");
}
delayed.Advance(23, false, true, () => true, ApplyShortcut, "Home");
Check(transfers == 1, "Cancelled or completed shortcuts must not fire again");

var rides = new[] { "Truck #3", "Truck #7" };
(int Vehicle, bool Both) cargoChoice = (-1, false);
void SelectCargo(int vehicle, bool both) => cargoChoice = (vehicle, both);
var sources = InventoryPicker.Cargo(false, rides, -1, false, SelectCargo);
sources.Filter("Truck #7");
sources.Choose(1);
Check(cargoChoice == (1, true), "Search must preserve the chosen vehicle for a combined stash");
var combinedSources = InventoryPicker.Cargo(false, rides, 1, true, SelectCargo);
Check(combinedSources.Labels[combinedSources.Selected] == "Backpack + Truck #7", "Wrong selected source");
combinedSources.Step(-1);
Check(cargoChoice == (1, false), "Back from combined must select just that vehicle");
combinedSources.Step(1);
Check(cargoChoice == (-1, false), "Wrap from combined to backpack only");
var destinations = InventoryPicker.Cargo(true, rides, 0, false, SelectCargo);
Check(destinations.Labels.SequenceEqual(new[] { "Backpack", "Truck #3", "Truck #7" }),
    "Restock must use one destination");
destinations.Step(1);
Check(cargoChoice == (1, false), "Vehicle-only restock changed targets");
var noVehicles = InventoryPicker.Cargo(false, Array.Empty<string>(), -1, false, SelectCargo);
noVehicles.Step(1);
Check(noVehicles.Labels.Single() == "Backpack" && cargoChoice == (-1, false),
    "Without eligible vehicles only backpack transfers are available");

var surveyed = new[]
{
    new BoxChoice(0, "west", "Tools", "1, 2, 3"),
    new BoxChoice(1, "north", null, "4, 5, 6"),
    new BoxChoice(2, "east", "tools", "7, 8, 9"),
    new BoxChoice(3, "south", " Ammo ", "10, 11, 12")
};
var boxes = BoxChoice.Sorted(surveyed);
Check(boxes.Select(b => b.Label).SequenceEqual(new[] { "Ammo", "tools (7, 8, 9)", "Tools (1, 2, 3)", "Box (4, 5, 6)" }),
    "Show duplicate coordinates and sort unnamed storage last");
Check(boxes[0].Index == 3 && surveyed[0].Key == "west", "Picker sort changed routing or selected the wrong grid");
int chosen = -1;
var storageMenu = new InventoryPicker("Storage", boxes.Select(b => b.Label), 0, i => chosen = boxes[i].Index);
storageMenu.Step(-1);
Check(chosen == 1, "Previous from first must wrap to last");
storageMenu.Filter(" TOOLS ");
storageMenu.Choose(1);
Check(chosen == 0, "Filtered cell targeted the wrong box");
storageMenu.Filter("8, 9");
storageMenu.Choose(0);
Check(chosen == 2, "Coordinate search lost the physical destination");
storageMenu.Filter("missing");
Check(storageMenu.Matches.Length == 0 && chosen == 2, "Empty search changed the selected box");
Check(BoxChoice.Preference("A", "Home") != BoxChoice.Preference("A", "Mine") &&
    BoxChoice.Preference("A", "Home") != BoxChoice.Preference("B", "Home"), "Last box must be scoped by base and save");
var rescanned = BoxChoice.Sorted(surveyed.Reverse().Skip(1));
Check(rescanned[BoxChoice.Restore(rescanned, "west")].Key == "west" && BoxChoice.Restore(rescanned, "south") == 0,
    "Remember the box by identity and fall back when it disappears");
var fullBase = new InventoryPicker("Storage", Enumerable.Range(1, 24).Select(n => $"Box {n}"), 23, i => chosen = i);
Check(fullBase.Pages == 1 && fullBase.Page == 0 && fullBase.Columns * fullBase.Rows == 24,
    "All 24 storage boxes should fit on one page");
fullBase.Choose(23);
Check(chosen == 23, "Last box unreachable on first page");
var menu = new InventoryPicker("Loadouts", Enumerable.Range(1, 49).Select(n => $"Kit {n}"), 48, i => chosen = i);
Check(menu.Pages == 3 && menu.Page == 2, "Picker did not open at selection");
menu.Step(1);
Check(chosen == 0, "Next from last did not wrap");
menu.Turn(-1);
menu.Choose(2);
Check(chosen == 26, "Second page did not select the displayed item");
menu.Filter("Kit 38");
menu.Choose(0);
Check(chosen == 37 && menu.Page == 0, "Filtering on last page did not reset to first result");
menu.Filter("");
Check(menu.Page == 2 && menu.Matches.Length == 49, "Clearing search lost selection");
var unavailable = new InventoryPicker("Vehicle", new[] { "Backpack", "Bike" }, -1, i => chosen = i);
unavailable.Step(1);
Check(chosen == 0, "Unable to return to backpack after vehicle left range");
unavailable.Step(-1);
Check(chosen == 1, "Previous did not select the last available vehicle");

Check(Report.InRange(-9, 12, 0, 15) && !Report.InRange(9, 12, .5f, 15), "Spherical scan boundary");
Check(!Report.InRange(6, 0, 0, 5) && Report.InRange(18, 24, 0, 30), "Configured scan range");
Check(WorkshopTabs.Opening(false, false) == WorkshopTabs.Home && WorkshopTabs.Opening(false, true) == WorkshopTabs.Craft &&
    WorkshopTabs.Opening(true, true) == WorkshopTabs.Inventory, "Preserve draft and shortcut entry points");
var nav = new Navigation();
Check(Navigation.Titles.SequenceEqual(new[] { "HOME", "CRAFTING", "MANAGE", "SETTINGS" }) &&
    Navigation.CraftPanels.SequenceEqual(new[] { WorkshopTabs.Craft, WorkshopTabs.Progress, WorkshopTabs.Forges }),
    "Plan, Progress and Forges belong together under Crafting");
nav.Visit(WorkshopTabs.Progress);
Check(nav.Arrow(false, false, true) == WorkshopTabs.Inventory && nav.Arrow(false, true, false) == WorkshopTabs.Home,
    "Arrows must leave the entire crafting section");
nav.Visit(WorkshopTabs.Inventory);
foreach (var task in new[] { InventoryPage.Stash, InventoryPage.Restock, InventoryPage.Find })
{
    nav.Inventory = task;
    Check(nav.Active == Section.Home && nav.Arrow(false, false, true) == WorkshopTabs.Progress, "Home tasks share Home navigation");
}
nav.Inventory = InventoryPage.Homes;
Check(nav.Arrow(false, true, false) == WorkshopTabs.Progress && nav.Arrow(false, false, true) == WorkshopTabs.Settings &&
    nav.Arrow(true, true, false) == null, "Remember the last crafting panel and leave search keys alone");
nav.Visit(WorkshopTabs.Bases);
Check(nav.Active == Section.Manage, "Bases belong to Manage");
nav.Stations = true;
nav.Visit(WorkshopTabs.Settings);
nav.Settings = SettingsPage.Shortcuts;
nav.Visit(WorkshopTabs.Forges);
nav.Visit(WorkshopTabs.Settings);
Check(nav.Settings == SettingsPage.Shortcuts && nav.Stations, "Switching sections lost station or shortcut selection");
Check(nav.Arrow(false, false, true) == WorkshopTabs.Home, "Settings should wrap to Home");
nav.Visit(WorkshopTabs.Home);
Check(nav.Arrow(false, true, false) == WorkshopTabs.Settings && nav.Arrow(false, false, true) == WorkshopTabs.Forges, "Wrapping from settings lost the forge panel");
Check(Navigation.AfterSubmission(2, 0) == WorkshopTabs.Progress && Navigation.AfterSubmission(2, 1) == null &&
    Navigation.AfterSubmission(0, 0) == null, "Show progress only after a fully successful submission");
var stationRefresh = new LiveRefresh();
Check(!stationRefresh.Due(WorkshopTabs.Bases, true, 1) && stationRefresh.Due(WorkshopTabs.Bases, true, 1, true) &&
    !stationRefresh.Due(WorkshopTabs.Bases, true, 1.5f, true) && stationRefresh.Due(WorkshopTabs.Bases, true, 2, true),
    "Only Workstations should poll stations in Bases");
Check(!new LiveRefresh().Due(WorkshopTabs.Settings, true, 0), "Settings should not poll workstations");
Check(Report.CanInspect(true, true, false), "Owned storage");
Check(!Report.CanInspect(true, false, false), "Someone else's box");
Check(!Report.CanInspect(false, true, false), "World loot");
Check(!Report.CanInspect(true, true, true), "Busy container");
Check(Report.Remaining(3, 4, 10) == 24 && Report.Remaining(0, 4, 10) == 0, "Partial first item");

var live = new LiveRefresh();
Check(live.Due(WorkshopTabs.Home, true, 0) && !live.Due(WorkshopTabs.Home, true, .5f) &&
    live.Due(WorkshopTabs.Home, true, 1), "Refresh Home once per second");
Check(!live.Due(0, true, 1) && live.Due(1, true, 1) && !live.Due(1, true, 1) &&
    !live.Due(1, true, 1.99f) && live.Due(1, true, 2), "Forge view must refresh once per second");
Check(live.Due(2, true, 2.1f) && !live.Due(2, true, 2.5f) && live.Due(1, true, 2.6f),
    "Switching between live panels should show current data immediately");
Check(!live.Due(1, false, 4) && live.Due(1, true, 5) && !live.Due(0, true, 7) &&
    live.Due(1, true, 7), "Suspend live reads outside the active panel and resume on return");
Check(WorkshopLayout.TurnPage(0, 3, 24) == 18 && WorkshopLayout.TurnPage(18, 1, 24) == 18 &&
    WorkshopLayout.TurnPage(18, -1, 24) == 12 && WorkshopLayout.TurnPage(0, -1, 24) == 0,
    "Jump to a later order and page within a 24-box list");
Check(WorkshopLayout.ClampPage(12, 6, 13) == 12 && WorkshopLayout.ClampPage(12, 6, 12) == 6 &&
    WorkshopLayout.ClampPage(6, 6, 0) == 0, "Keep the current forge page until its last station leaves range");
float scale = WorkshopLayout.Scale(3456, 2234);
Check(940 * scale > 2500 && 940 * scale < 2540 && 614 * scale < 1660,
    "Compact frame at desktop resolution");
Check(WorkshopLayout.Scale(1280, 720) == 720 / 680f && WorkshopLayout.Scale(1200, 1080) == 1.2f,
    "Retain readable sizing on small or narrow displays");

var busy = new Forge { Name = "Busy", Unavailable = "In use" };
Check(ForgePlan.RawCapacity(30000, 29989, 5) == 2 && ForgePlan.RawCapacity(30000, 30004, 1) == 0,
    "Clay weight, indivisible items and overfilled reserves");
static Forge BatchForge(int n)
{
    var f = new Forge { Name = $"Forge {n}" };
    foreach (var m in SmallBatches.Materials)
        f.Feeds[m] = new Feed { Room = 6000, SecondsEach = m == MaterialKind.Clay ? 5 : 1 };
    return f;
}

var inventory = new ForgeStock();
var supply = inventory.Auto;
foreach (var material in SmallBatches.Materials)
{
    inventory.Unlocked[material] = 2500;
    supply[material] = 1000;
}
var bank = Enumerable.Range(1, 5).Select(BatchForge).ToList();
var batches = SmallBatches.Plan(bank, supply);
Check(batches.Count == 10 && batches.Select(b => b.Material).Distinct().Count() == 6 &&
    batches.GroupBy(b => b.Material).All(g => g.Count() <= 2), "Cover all six, share ten slots evenly");
Check(batches.All(b => b.Seconds <= 120 && b.Count == (b.Material == MaterialKind.Clay ? 24 : 50)),
    "Stop at either limit");
Check(batches.Where(b => b.Forge == bank[0]).Select(b => b.Material)
    .SequenceEqual(new[] { MaterialKind.Iron, MaterialKind.Clay }), "Pair iron and clay on equal balances");
var small = SmallBatches.Preview(bank, inventory, 50, 100, 3, 1);
Check(small.Stock.Unlocked.Values.All(n => n == 2500) && small.Stock.Auto.Values.All(n => n == 1000) &&
    small.Rows[0].Proposed[1] == MaterialKind.Clay, "Show base stock independently of proposed loads");
Check(small.Fuel.Contains("3 wood, 1 coal") && small.Rows.Count == 5 && small.Summary.Contains("2:00") &&
    small.Rows[0].Slots[1].Contains("Clay +24 (~2:00)") && small.Rows[0].Fuel.Contains("3 wood or 2 coal"),
    "Show per-slot times and shared fire");
Check(supply.Values.All(x => x == 1000) && bank.All(f => f.Slots.All(s => s == null)),
    "Preview leaves stock and forge slots untouched");

var rotating = BatchForge(1);
rotating.Slots[0] = "Iron x200";
rotating.Feeds[MaterialKind.Iron].Committed = 200;
rotating.Melt = 200;
rotating.Queue = 230;
rotating.Fuel = 170;
rotating.Feeds[MaterialKind.Clay].SecondsEach = 121;
rotating.Feeds[MaterialKind.Brass].Room = 0;
rotating.Feeds[MaterialKind.Lead].Committed = 20;
var next = SmallBatches.Plan(new() { rotating, busy }, supply).Single();
Check(next.Slot == 1 && next.Material == MaterialKind.Sand, "Skip occupied, busy, capped and too slow");
var partial = SmallBatches.Preview(new() { rotating, busy }, inventory, 50, 100, 3, 1);
Check(partial.Rows[0].Slots[0] == "Iron x200" && partial.Rows[0].Fuel.Contains("Extra 1:00")
    && partial.Rows.Last().Forge.Unavailable == "In use", "Keep current loads and fuel the longer queue");
rotating.Slots[1] = "Sand x10";
Check(!SmallBatches.Plan(new() { rotating }, supply).Any(), "Wait for a free slot");

var scarce = SmallBatches.Materials.ToDictionary(m => m, m => m == MaterialKind.Iron ? 17L : 0L);
var shared = SmallBatches.Plan(bank, scarce);
Check(shared.Sum(b => b.Count) == 17 && shared.All(b => b.Count == 1 || b.Count == 2),
    "Share scarce supply without overspending");
var nearCap = BatchForge(1);
nearCap.Feeds[MaterialKind.Iron].Room = 3;
Check(SmallBatches.Plan(new() { nearCap }, scarce).Sum(b => b.Count) == 3, "Slots share the forge cap");
nearCap.Feeds[MaterialKind.Iron].SecondsEach = 2.41;
nearCap.Feeds[MaterialKind.Iron].Room = 6000;
scarce[MaterialKind.Iron] = 200;
Check(SmallBatches.Plan(new() { nearCap }, scarce).All(b => b.Count == 49), "Round fractional loads down");
var full = SmallBatches.Preview(new() { rotating }, inventory, 50, 100, 0, 0);
Check(full.Stock.Unlocked[MaterialKind.Iron] == 2500 && full.Stock.Auto[MaterialKind.Iron] == 1000,
    "Full forge slots still show stored iron and Auto surplus");
Check(SmallBatches.Preview(bank, new ForgeStock(), 50, 100, 0, 0).Rows[0].Slots[0] == "No eligible stock",
    "Empty boxes leave slots unassigned");

var liveStock = SmallBatches.Materials.ToDictionary(m => m, m => 1000L);
var liveBank = Enumerable.Range(1, 5).Select(BatchForge).ToList();
var loads = LoadOrder.Plan(liveBank, liveStock);
Check(loads.Count == 5 && loads.Values.All(o => o.Inputs.Count == 2) &&
    loads.Values.SelectMany(o => o.Inputs.Values).Select(i => i.Material).Distinct().Count() == 6,
    "0% load both visible slots across the bank");
var hearth = liveBank[0];
hearth.Slots[0] = "Iron x30";
hearth.Slots[1] = "Clay x10";
hearth.Feeds[MaterialKind.Iron].Loaded = 30;
hearth.Feeds[MaterialKind.Clay].Loaded = 10;
hearth.Melt = 50;
hearth.Queue = 130;
hearth.Fuel = 20;
var running = LoadOrder.Plan(new() { hearth, busy }, liveStock);
Check(running.Count == 1 && running[hearth].Inputs.Count == 0 && running[hearth].FuelNeeded(hearth) == 110,
    "Pause new batches while slots melt, still cover the queue and skip the busy forge");
hearth.Slots[1] = null;
hearth.Feeds[MaterialKind.Clay].Loaded = 0;
var refill = LoadOrder.Plan(new() { hearth }, liveStock)[hearth];
Check(refill.Inputs.Count == 1 && refill.Inputs.ContainsKey(1), "Return to a newly free slot");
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
Check(button.ButtonLabel == "Auto-load OFF", "Start with a visible off state");
Check(button.Reserve == 25, "Protect a quarter stack by default");
button.Select(3);
button.Toggle(session, factory, true);
Check(!button.Active, "Stale scans cannot start a run");
button.Toggle(session, null, false);
Check(!button.Active, "A view without automation cannot start a run");
button.Toggle(session, factory, false);
button.Tick(session, true, false, 20);
Check(button.ButtonLabel == "Auto-load ON" && button.Status == "On   75%", "Click starts selected reserve");
button.Toggle(session, factory, false);
button.Tick(session, true, false, 25);
Check(button.ButtonLabel == "Auto-load OFF" && button.Status == "Off", "Second click stops replenishment");
button.Select(0);
button.Toggle(session, factory, false);
button.Tick(session, true, false, 30);
Check(button.Status == "On   0%", "Restart with the newly selected strategy");

foreach (var (index, expected) in new[] { (4, "100%"), (1, "25%"), (3, "75%"), (2, "50%"), (0, "0%") })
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
    public Func<string> CreatePass(int percent) => () => $"{percent}%";
}
