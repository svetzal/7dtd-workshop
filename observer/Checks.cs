using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using Workshop;
using HarmonyLib;
using UnityEngine;
using WorkshopObserver;

class Checks
{
    static void Set(object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    // Stand in for Unity input while exercising the patched button helper.
    static bool Input(string value, ref bool __result)
    {
        __result = value == "Apply loadout" || value == "";
        return false;
    }

    // The integration runner has no world. Supply the game boundary's responses.
    static bool Accepted() => false;
    static bool Rejected() => throw new InvalidOperationException("Inventory changed. Preview again.");

    static void Observed() {}

    // Run the station survey with no Unity world, under the same Harmony
    // rewrite and duplicate planner type names as a live reload.
    static object StationSurvey()
    {
        var stock = new BaseStock(null);
        stock.AddStation(new CraftStation { Name = "Lab" });
        return stock.Stations;
    }

    static void CheckStations(Harmony game, Assembly assembly)
    {
        var scan = AccessTools.DeclaredMethod(assembly.GetType("Checks", true), nameof(StationSurvey));
        game.Patch(scan, postfix: new HarmonyMethod(typeof(Checks), nameof(Observed)));
        var stations = (System.Collections.IList)scan.Invoke(null, null);
        if (stations.Count != 1 || stations[0].GetType().Assembly != assembly)
            throw new Exception("Station belongs to another planner revision");
    }

    static object ProgressView()
    {
        var view = new Diagnostics();
        var history = new CraftHistory();
        var site = new WorkshopBase("Home", default, 15);
        var recipe = (Recipe)FormatterServices.GetUninitializedObject(typeof(Recipe));
        recipe.itemValueType = 1;
        foreach (int count in new[] { 4, 2 })
            history.Jobs.Add(new SubmittedJob(1, recipe, new Dictionary<CraftStation, int>(), count) { Site = site });
        history.Jobs.Add(new SubmittedJob(2, recipe, new Dictionary<CraftStation, int>(), 1) { Site = site });
        Set(view, "history", history);
        Set(view, "watched", 0);
        Set(view, "showStations", true);
        return view;
    }

    static string heading;
    static bool Label(string value)
    {
        if (value.StartsWith("Plan ")) heading = value;
        return false;
    }

    // Supply only the Unity drawing primitives that are unavailable in standalone Mono.
    static bool NoClick(Rect rect, GUIContent content, GUIStyle style) => false;
    static IEnumerable<CodeInstruction> NoGui(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var code in instructions)
        {
            if (code.operand is MethodInfo call)
            {
                if (call.Name == "get_none" && (call.DeclaringType == typeof(GUIContent) || call.DeclaringType == typeof(GUIStyle)))
                {
                    code.opcode = System.Reflection.Emit.OpCodes.Ldnull;
                    code.operand = null;
                }
                if (call.DeclaringType == typeof(GUI) && call.Name == "Button")
                    code.operand = AccessTools.Method(typeof(Checks), nameof(NoClick));
            }
            yield return code;
        }
    }

    static void CheckProgress(Harmony game, Type view)
    {
        var instance = AccessTools.DeclaredMethod(view.Assembly.GetType("Checks"), nameof(ProgressView)).Invoke(null, null);
        foreach (string method in new[] { "Fill", "Icon", "Text" })
            game.Patch(AccessTools.DeclaredMethod(view, method), prefix: new HarmonyMethod(typeof(Checks),
                method == "Text" ? nameof(Label) : nameof(Accepted)));
        var draw = AccessTools.DeclaredMethod(view, "DrawProgress");
        game.Patch(draw, transpiler: new HarmonyMethod(typeof(Checks), nameof(NoGui)) { priority = Priority.Last });
        heading = null;
        draw.Invoke(instance, new object[] { 0, 1 });
        if (heading == null || !heading.Contains("0 / 2 orders")) throw new Exception("Lost plan total: " + heading);
    }

    static void Main()
    {
        var control = new SoloRecording();
        void Expect(bool expected, bool toggle = false, bool ready = true, bool solo = true)
        {
            if (control.Update(solo, ready, toggle) != expected)
                throw new Exception("Unexpected solo recording state");
        }
        Expect(false);
        control.Spawn(false, true);
        Expect(false);
        control.Spawn(true, false);
        Expect(false, toggle: true, solo: false);
        control.Spawn(true, true);
        Expect(false, ready: false);
        Expect(true);
        Expect(true);
        Expect(false, toggle: true);
        control.Spawn(true, true);
        Expect(false);
        Expect(true, toggle: true);
        control.Pause();
        Expect(false);
        control.Leave();
        Expect(false, toggle: true);
        control.Spawn(true, true);
        Expect(true);
        Expect(false, solo: false);
        Expect(false);
        var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
        item.pName = "resourceWood";
        item.Stacknumber = new DataItem<int>(6000);
        ItemClass.list = new[] { null, item };
        ItemClass.MaxStackSizeModifier = 1;
        ItemStackGrid Grid(int count)
        {
            var grid = new ItemStackGrid { items = new[] { new ItemStack(new ItemValue(0, false) {type = 1}, count) } };
            grid.SetSlotLocks(new PackedBoolArray(1));
            return grid;
        }
        var bag = Grid(20);
        var box = Grid(3);
        var host = (Overlay)FormatterServices.GetUninitializedObject(typeof(Overlay));
        var loader = new ReloadableView();
        Set(host, "view", loader);
        Set(host, "open", true);
        Set(host, "tab", WorkshopTabs.Inventory);
        var view = new Diagnostics();
        Set(loader, "<Current>k__BackingField", view);
        Set(view, "navigation", new Navigation { Inventory = InventoryPage.Stash });
        Set(view, "inventoryNeedsScan", false);
        InventoryPlan Plan() => new InventoryPlan(new StorageGrid(bag, "Bag"),
            new List<StorageGrid> { new StorageGrid(box, "private-box") }, false, StashMode.TopUp, true);
        var record = new Session(new StreamWriter("session.jsonl"), 10);
        Set(view, "transfer", Plan());
        record.Sample(10, bag, null, host);
        record.Sample(11, bag, null, host);
        Set(view, "inventoryWarning", true);
        Set(view, "transfer", Plan());
        record.Sample(12, bag, null, host);
        Set(view, "inventoryWarning", false);
        var transfer = Plan();
        transfer.Apply();
        Set(view, "transfer", transfer);
        Set(view, "showingReceipt", true);
        record.Sample(13, bag, null, host);
        Set(host, "open", false);
        Set(loader, "<Revision>k__BackingField", 2);
        record.Sample(14, bag, box, host);
        record.Bookmark(15);
        var forgeWorld = (World)FormatterServices.GetUninitializedObject(typeof(World));
        Bases.Open(".", forgeWorld, 15);
        Bases.Add("private-box", default, 15);
        Bases.Toggle(view);
        Bases.SetReserve(3);
        Bases.PauseAll("Workshop error");
        Bases.Toggle(view);
        Bases.Close();
        record.Sample(16, bag, null, null);
        var button = AccessTools.Method(typeof(Diagnostics), "Button");
        var game = new Harmony("Observer.Checks");
        CheckStations(game, typeof(Diagnostics).Assembly);
        game.Patch(button, prefix: new HarmonyMethod(typeof(Checks), nameof(Input)));
        void Click(string label) => button.Invoke(view, new object[] { new Rect(876, 189, 49, 43), label, false });
        Set(host, "open", true);
        Set(view, "navigation", new Navigation { Inventory = InventoryPage.Loadouts });
        record.Sample(16, bag, null, host);
        Click("private-hover");
        Click("");
        button.Invoke(view, new object[] { new Rect(289, 149, 37, 38), "", false });
        Click("Apply loadout");
        var book = new Loadouts();
        var target = new Loadout { Keep = { ["resourceWood"] = 25, ["casinoCoin"] = 20000 }, Limits = { "casinoCoin" } };
        target.PinEquipment(new SavedItem { Name = "meleeToolPickT3Auger", Count = 1, Quality = 4 });
        book.Name(target, "Base <Repair>");
        Set(view, "loadouts", book);
        Set(view, "loadoutDirectory", ".");
        var save = AccessTools.Method(typeof(Diagnostics), "SaveLoadout");
        save.Invoke(view, new object[] { Enum.Parse(save.GetParameters()[0].ParameterType, "Supplies"), false });
        var belt = Grid(0);
        LoadoutExchange Exchange() => new LoadoutExchange(target, new StorageGrid(belt, "belt"),
            new StorageGrid(bag, "bag"), new List<StorageGrid> { new StorageGrid(box, "private-box") },
            StashMode.Expand, n => n);
        var move = Exchange();
        Set(view, "exchange", move);
        var scan = AccessTools.Method(typeof(Diagnostics), "ScanLoadout");
        game.Patch(scan, prefix: new HarmonyMethod(typeof(Checks), nameof(Accepted)));
        scan.Invoke(view, new object[] { null, true });
        var recipe = (Recipe)FormatterServices.GetUninitializedObject(typeof(Recipe));
        recipe.itemValueType = 1;
        recipe.count = 1;
        recipe.ingredients = new List<ItemStack> { Grid(1)[0] };
        SupplyCraft.Preview("resourceWood", 2, new[] { recipe }, new CraftHistory(), null, r => 1,
            (r, count, show) => "Missing station", n => n);
        SupplyCraft.Preview("resourceWood", 2, new[] { recipe }, new CraftHistory(), null, r => 1,
            (r, count, show) => { show(new RecipeOption(r, r, 1)); return null; }, n => n);
        HandCraft.Plan(null, recipe, 2, null, null);
        move.Apply(Exchange(), () => {});
        game.Patch(AccessTools.Method(typeof(Survey), "Submit"), prefix: new HarmonyMethod(typeof(Checks), nameof(Accepted)));
        Survey.Submit(null, null, recipe, 1, 1, 42, null, preview: _ => {});
        Survey.Submit(null, null, recipe, 1, 1, 42, null);
        Set(host, "tab", WorkshopTabs.Craft);
        Set(view, "jobs", new List<CraftRow> { new CraftRow { Name = "Glue", Tree = new List<IngredientRow> {
            new IngredientRow { Name = "Bone" }, new IngredientRow { Name = "Water", Shortage = true } } } });
        record.Sample(16, bag, null, host);
        record.Sample(16, bag, null, host);
        var tracking = new CraftHistory();
        var job = new SubmittedJob(42, recipe, new Dictionary<CraftStation, int>(), 1);
        tracking.Jobs.Add(job);
        Set(view, "history", tracking);
        record.Sample(16, bag, null, host);
        Survey.Submit(null, null, recipe, 1, 1, 42, null, new CraftContinuation(job, new Dictionary<int, long>()));
        var part = (StationProgress)FormatterServices.GetUninitializedObject(typeof(StationProgress));
        job.Stations.Add(part);
        Set(part, "<Done>k__BackingField", 1);
        record.Sample(16, bag, null, host);
        record.Sample(16, bag, null, host);
        Set(part, "<Delivered>k__BackingField", true);
        record.Sample(17, bag, null, host);
        var apply = AccessTools.Method(typeof(Diagnostics), "ApplyPreparation");
        game.Patch(apply, prefix: new HarmonyMethod(typeof(Checks), nameof(Rejected)) { priority = Priority.Last });
        try { apply.Invoke(view, new object[] { null, true }); throw new Exception("Swallowed game failure"); }
        catch (TargetInvocationException e) when (e.InnerException is InvalidOperationException) {}
        record.Sample(17, bag, null, host);
        // Load a second copy with the same type names, as the game does on planner reload.
        var replacement = Assembly.Load(File.ReadAllBytes("Replacement.exe")).GetType("Workshop.Diagnostics", true);
        CheckStations(game, replacement.Assembly);
        Actions.Attach(record, replacement, loader.GetType(), host.GetType());
        CheckProgress(game, typeof(Diagnostics));
        CheckProgress(game, replacement);
        var fresh = FormatterServices.GetUninitializedObject(replacement);
        var nextButton = AccessTools.DeclaredMethod(replacement, "Button");
        game.Patch(nextButton, prefix: new HarmonyMethod(typeof(Checks), nameof(Input)));
        nextButton.Invoke(fresh, new object[] { new Rect(), "Apply loadout", false });
        // An incompatible callback and a missing overlay field must not end the session.
        AccessTools.Method(typeof(Actions), "Edited").Invoke(null, new object[] { new object() });
        record.Sample(17, bag, null, new object());
        record.Sample(17, bag, null, host);
        nextButton.Invoke(fresh, new object[] { new Rect(), "Apply loadout", false });
        record.Finish(17);
        Click("Apply loadout");
        if (record.ActionFailure != null) throw new Exception("Action capture failed");
    }
}
