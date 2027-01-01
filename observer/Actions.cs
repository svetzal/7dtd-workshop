using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace WorkshopObserver
{
    // Patch only Workshop methods. A new planner assembly can be loaded during a session.
    internal static class Actions
    {
        static readonly Harmony hooks = new Harmony("WorkshopObserver.Actions");
        static readonly HashSet<Type> installed = new HashSet<Type>();
        static Session active;

        internal static void Attach(Session session, Type view, Type loader, Type overlay)
        {
            bool starting = active != session;
            active = session;
            if (installed.Add(loader))
            {
                After(loader, "Refresh", nameof(Refresh));
                var run = loader.Assembly.GetType("Workshop.ForgeRun");
                if (run?.GetMethod("Transition", BindingFlags.NonPublic | BindingFlags.Instance) != null)
                    After(run, "Transition", nameof(AutoLoad));
                DirectButtons(overlay, "DrawSubmit", "DrawForgeControls");
            }
            Install(view);
            if (starting) Observe(s => s.ForgeState(loader.Assembly, null));
        }

        internal static void Detach(Session session)
        {
            if (active == session) active = null;
        }

        static void After(Type type, string method, string handler) =>
            hooks.Patch(AccessTools.DeclaredMethod(type, method), postfix: new HarmonyMethod(typeof(Actions), handler));

        static void Install(Type view)
        {
            if (!installed.Add(view)) return;
            Type Model(string name) => view.Assembly.GetType("Workshop." + name, true);
            After(view, "Button", nameof(Clicked));
            DirectButtons(view, "HomeAction", "DrawBases", "DrawProgress", "DrawBranches", "DrawBoxList", "DrawJobs", "ItemWithCategory");
            After(view, "ScanLoadout", nameof(Scanned));
            After(view, "SaveLoadout", nameof(Edited));
            hooks.Patch(AccessTools.DeclaredMethod(view, "ApplyPreparation"),
                prefix: new HarmonyMethod(typeof(Actions), nameof(Preparing)),
                postfix: new HarmonyMethod(typeof(Actions), nameof(Prepared)),
                finalizer: new HarmonyMethod(typeof(Actions), nameof(Interrupted)));
            After(Model("SupplyCraft"), "Preview", nameof(Decision));
            After(Model("Survey"), "Submit", nameof(Station));
            After(Model("HandCraft"), "Plan", nameof(Player));
            After(Model("LoadoutExchange"), "Apply", nameof(Applied));
            After(Model("InventoryPlan"), "Apply", nameof(Transferred));
        }

        // Never propagate an observation failure into a game transaction.
        static void Observe(Action<Session> write)
        {
            var session = active;
            if (session == null) return;
            try { write(session); }
            catch (Exception error) { session.ActionFailure = error.GetType().Name; }
        }

        static void Refresh(object __instance) =>
            Observe(s => Install(AccessTools.Property(__instance.GetType(), "Current").GetValue(__instance).GetType()));

        static void AutoLoad(object __instance) =>
            Observe(s => s.ForgeState(__instance.GetType().Assembly, __instance));

        static void Clicked(bool __result, Rect rect, string value)
        {
            if (!__result || active == null) return;
            Observe(s => s.Action("button", new {
                control = string.IsNullOrEmpty(value) ? (rect.x == 876 && rect.width == 49 ? "Remove supply" : rect.x == 289 && rect.width == 37 ? "Remove job" : "Selection")
                    : value.Split(new[] { "   /   " }, StringSplitOptions.None)[0],
                x = rect.x, y = rect.y
            }));
        }

        static void DirectButtons(Type type, params string[] methods)
        {
            foreach (var name in methods)
                hooks.Patch(AccessTools.DeclaredMethod(type, name), transpiler: new HarmonyMethod(typeof(Actions), nameof(Buttons)));
        }

        // Some Workshop tiles bypass the labelled button helper. Preserve the exact GUI return value.
        static IEnumerable<CodeInstruction> Buttons(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            int index = 0;
            foreach (var code in instructions)
            {
                yield return code;
                if (!(code.operand is MethodInfo call) || call.DeclaringType != typeof(GUI) || call.Name != "Button") continue;
                string label = original.Name switch {
                    "DrawSubmit" => "Submit plan",
                    "DrawForgeControls" => index == 0 ? "Forge option" : "Auto-load",
                    "DrawBases" => "Select base",
                    "DrawProgress" => index == 0 ? "Player queue" : "Workshop order",
                    "DrawBranches" => "Order ingredient",
                    "DrawBoxList" => "Open box",
                    "DrawJobs" => "Select job",
                    "ItemWithCategory" => "Item category",
                    _ => null
                };
                index++;
                yield return original.Name == "HomeAction"
                    ? new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_S, (byte)4) // title
                    : new CodeInstruction(System.Reflection.Emit.OpCodes.Ldstr, label);
                yield return CodeInstruction.Call(typeof(Actions), nameof(Tile));
            }
        }

        static bool Tile(bool clicked, string control)
        {
            if (clicked && active != null) Observe(s => s.Action("button", new { control }));
            return clicked;
        }

        static void Scanned(object __instance, bool spend) => Observe(s => s.Loadout(__instance, spend));
        static void Edited(object __instance) => Observe(s => s.Loadout(__instance, null));
        static void Preparing(bool spend) => Observe(s => s.Action("loadout.apply", new { spend }));
        static void Interrupted(Exception __exception)
        {
            if (__exception != null) Observe(s => s.Action("loadout.failed", new { error = __exception.Message }));
        }
        static void Prepared(string __result) => Observe(s => s.Action("loadout.result", new { message = __result }));
        static void Applied(object __instance) => Observe(s => s.Moved(__instance, true));
        static void Transferred(object __instance) => Observe(s => s.Moved(__instance, false));
        static void Decision(object __result, int shortage) => Observe(s => s.Decision(__result, shortage));

        static void Station(Recipe original, int count, int plan, object preview, bool byHand, object continuation, string __result) =>
            Observe(s => s.Attempt(original, count, byHand ? "Player" : "Station", preview != null, plan, __result, continuation != null));
        static void Player(Recipe recipe, int requested, object preview, string __result) =>
            Observe(s => s.Attempt(recipe, requested, "Player", preview != null, null, __result));
    }

    internal sealed partial class Session
    {
        internal string ActionFailure;

        internal void ForgeState(Assembly assembly, object changed)
        {
            var bases = assembly.GetType("Workshop.Bases");
            if (!(bases?.GetProperty("Locations")?.GetValue(null) is IEnumerable locations)) return;
            int index = -1;
            foreach (var site in locations)
            {
                index++;
                var run = Read(site, "Run");
                if (changed != null && run != changed) continue;
                var reason = run.GetType().GetProperty("Reason")?.GetValue(run) as string;
                if (reason == null) continue;
                Action("forge.auto", new {
                    location = index == 0 ? "Nearby" : "Base " + index,
                    state = (bool)Read(run, "Active") ? "on" : Read(run, "PauseReason") != null ? "paused" : "off",
                    reserve = Read(run, "Reserve"), reason, snapshot = changed == null
                });
            }
        }

        internal void Action(string name, object details)
        {
            int ms = Math.Max(elapsed, (int)((Time.realtimeSinceStartup - start) * 1000));
            output.WriteLine(JsonConvert.SerializeObject(new { ms, @event = name, panel = page, details }));
            output.Flush();
        }

        static IEnumerable<string> Preview(object exchange)
        {
            // Storage and vehicle labels can contain custom text and world coordinates.
            var labels = ((object[])Read(exchange, "grids")).Skip(2).Select(g => Read(g, "Label") + " #").ToArray();
            foreach (var line in (List<string>)Read(exchange, "Preview"))
            {
                var label = labels.FirstOrDefault(prefix => line.StartsWith(prefix, StringComparison.Ordinal));
                yield return label == null ? line : "Storage #" + line.Substring(label.Length);
            }
        }

        internal void Loadout(object view, bool? spend)
        {
            var target = Read(Read(view, "loadouts"), "Active");
            if (target == null) { Action("loadout.cleared", new {}); return; }
            var limits = (HashSet<string>)Read(target, "Limits");
            var supplies = ((Dictionary<string, int>)Read(target, "Keep")).Select(p => new {
                item = p.Key, quantity = p.Value, mode = limits.Contains(p.Key) ? "Up to" : "Carry"
            }).ToList();
            // Older planners have no backpack equipment field.
            if (target.GetType().GetField("Equipment")?.GetValue(target) is IDictionary equipment)
                foreach (DictionaryEntry pair in equipment)
                {
                    var pins = pair.Value.GetType().GetField("Specific")?.GetValue(pair.Value) as IList;
                    string mode = pins == null ? "Equipment Q" + Read(pair.Value, "Quality") :
                        "Equipment / " + pins.Count + " chosen";
                    supplies.Add(new { item = (string)pair.Key, quantity = (int)Read(pair.Value, "Count"), mode });
                }
            var belt = ((IEnumerable)Read(target, "Belt")).Cast<object>().Select((item, i) => item == null ? null :
                new { slot = i + 1, item = Read(item, "Name"), quantity = Read(item, "Count") }).Where(x => x != null);
            var settings = view.GetType().Assembly.GetType("Workshop.Settings");
            var exchange = spend.HasValue ? Read(view, "exchange") : null;
            Action(spend.HasValue ? "loadout.scan" : "loadout.saved", new {
                name = Read(target, "Name"), screen = Read(view, "loadoutView").ToString(),
                craftMissing = Read(target, "CraftMissing"), upgradeRepair = Read(target, "Upgrades"), spend,
                sources = settings.GetProperty("Sources").GetValue(null).ToString(),
                pickup = settings.GetProperty("Pickup").GetValue(null).ToString(),
                supplies, belt, blocked = exchange == null ? null : Read(exchange, "Blocker"),
                preview = exchange == null ? null : Preview(exchange)
            });
        }

        readonly HashSet<(string item, string ingredient)> shortages = new HashSet<(string, string)>();

        void PlanShortages(object view)
        {
            if (!(Read(view, "jobs") is IEnumerable jobs)) return;
            var visible = new HashSet<(string, string)>();
            foreach (var job in jobs)
            {
                if (!(Read(job, "Tree") is IEnumerable tree)) continue;
                string item = (string)Read(job, "Name");
                foreach (var row in tree)
                {
                    if (!(row.GetType().GetField("Shortage")?.GetValue(row) is true)) continue;
                    string ingredient = (string)Read(row, "Name");
                    visible.Add((item, ingredient));
                    if (shortages.Add((item, ingredient)))
                        Action("craft.shortage", new { item, ingredient });
                }
            }
            shortages.IntersectWith(visible);
        }

        sealed class OrderState
        {
            public int Number;
            public bool Complete, Delivered;
        }

        readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, OrderState> orders =
            new System.Runtime.CompilerServices.ConditionalWeakTable<object, OrderState>();
        int nextOrder;

        // Read the live history without patching station or inventory transactions.
        void TrackOrders(object view)
        {
            var history = Read(view, "history");
            if (history == null) return;
            foreach (object job in (IEnumerable)Read(history, "Jobs"))
            {
                var state = orders.GetValue(job, _ => new OrderState { Number = ++nextOrder });
                if (state.Delivered) continue;
                var parts = (IList)Read(job, "Stations");
                if (parts.Count == 0) continue;
                bool complete = !state.Complete && (int)Read(job, "Done") == (int)Read(job, "Total");
                if (!complete && !state.Complete) continue;
                bool delivered = parts.Cast<object>().All(part => (bool)Read(part, "Delivered"));
                if (!complete && !delivered) continue;
                var details = new { order = state.Number, plan = Read(job, "Plan"), item = Read(job, "Name"),
                    crafts = Read(job, "Total"), revision };
                if (complete) Action("craft.completed", details);
                if (delivered) Action("craft.delivered", details);
                state.Complete = true;
                state.Delivered = delivered;
            }
        }

        internal void Decision(object order, int shortage)
        {
            bool possible = Read(order, "Recipe") != null;
            Action(possible ? "craft.proposed" : "craft.skipped", new {
                item = Read(order, "Name"), shortage, crafts = Read(order, "Crafts"),
                reason = Read(order, "Summary")
            });
        }

        internal void Attempt(Recipe recipe, int crafts, string queue, bool preview, int? plan, string error, bool continuation = false)
        {
            Action(preview ? "craft.checked" : error != null ? "craft.failed" : continuation ? "craft.stage" : "craft.queued", new {
                item = recipe.GetOutputItemClass().GetItemName(), recipe.craftingArea, queue, crafts,
                plan = !preview && error == null && queue == "Station" ? plan : null, error,
                ingredients = recipe.ingredients?.Select(i => new {
                    item = i.itemValue.ItemClass.GetItemName(), quantity = i.count
                })
            });
        }

        internal void Moved(object transaction, bool loadout)
        {
            var changes = new List<object>();
            var grids = (object[])Read(transaction, "grids");
            for (int index = 0; index < grids.Length; index++)
            {
                var grid = grids[index];
                var before = (ItemStack[])Read(grid, "Before");
                var after = (ItemStack[])Read(grid, "After");
                string location = loadout && grid == Read(transaction, "belt") ? "belt" :
                    loadout && grid == Read(transaction, "bag") ? "backpack" : "storage";
                if (loadout && index >= 2 + ((IList)Read(transaction, "boxes")).Count) location = "vehicle";
                if (!loadout && index == 0) location = (bool)Read(transaction, "backpackSource") ? "backpack" : "vehicle";
                if (!loadout && index == 1 && Read(transaction, "CombinedVehicle") != null) location = "vehicle";
                object Stack(ItemStack stack) => stack.IsEmpty() ? null :
                    new { item = stack.itemValue.ItemClass.GetItemName(), quantity = stack.count, wear = stack.itemValue.UseTimes, quality = stack.itemValue.Quality };
                for (int i = 0; i < before.Length; i++)
                {
                    if (before[i].IsEmpty() && after[i].IsEmpty()) continue;
                    var from = Stack(before[i]);
                    var to = Stack(after[i]);
                    if (!Equals(from, to)) changes.Add(new { location, grid = index, slot = i + 1, before = from, after = to });
                }
            }
            Action(loadout ? "loadout.applied" : "inventory.applied", new { changes });
        }
    }
}
