using System;
using System.Collections;
using System.IO;
using System.Reflection;

namespace WorkshopObserver
{
    internal sealed class SoloRecording
    {
        bool entered, requested;

        internal void Spawn(bool local, bool solo)
        {
            if (!local || !solo || entered) return;
            entered = requested = true;
        }

        internal bool Update(bool solo, bool ready, bool toggle)
        {
            if (!solo) Leave();
            if (!entered || !ready) return false;
            if (toggle) requested = !requested;
            return requested;
        }

        internal void Pause() => requested = false;
        internal void Leave() => entered = requested = false;
    }

    internal sealed partial class Session
    {
        readonly TextWriter output;
        readonly float start;
        int elapsed, revision = -1;
        string page;
        bool unavailable;
        object plan;
        ItemStackGrid box;
        (int slots, long units)? pack, contents;
        static readonly string[] Tabs = { "craft", "forges", "progress", "bases", "inventory", "settings", "home", "dew" };
        static readonly string[] Pages = { "stash", "restock", "storage", "loadouts", "find", "organize" };

        internal Session(TextWriter writer, float now)
        {
            output = writer;
            start = now;
        }

        void Emit(string name, string fields = "")
        {
            output.WriteLine($"{{\"ms\":{elapsed},\"event\":\"{name}\"{fields}}}");
            output.Flush();
        }

        internal void Bookmark(float now)
        {
            elapsed = (int)((now - start) * 1000);
            Emit("bookmark");
        }

        internal void Finish(float now)
        {
            elapsed = (int)((now - start) * 1000);
            Actions.Detach(this);
            try { Emit("stop"); }
            finally { output.Dispose(); }
        }

        void Inventory(string name, ItemStackGrid grid, ref (int slots, long units)? previous)
        {
            int slots = 0;
            long units = 0;
            for (int i = 0; i < grid.Length; i++)
            {
                var stack = grid[i];
                if (stack == null || stack.IsEmpty()) continue;
                slots++;
                units += stack.count;
            }
            if (previous == (slots, units)) return;
            Emit(name, $",\"slots\":{slots},\"units\":{units}");
            previous = (slots, units);
        }

        internal void Sample(float now, ItemStackGrid bag, ItemStackGrid storage, object overlay)
        {
            elapsed = (int)((now - start) * 1000);
            if (ActionFailure != null)
            {
                Emit("observer.gap", ",\"error\":\"" + ActionFailure + "\"");
                ActionFailure = null;
            }
            if (pack == null)
                Emit("start", $",\"observer\":\"{typeof(Session).Assembly.GetName().Version}\",\"game\":\"{Constants.cVersionMajor}.{Constants.cVersionMinor}.{Constants.cVersionBuild}\"");
            Inventory("backpack", bag, ref pack);
            if (box != storage)
            {
                if (box != null) Emit("container.close");
                box = storage;
                contents = null;
                if (box != null) Emit("container.open");
            }
            if (box != null) Inventory("container", box, ref contents);
            if (overlay == null) return;
            try { SampleWorkshop(overlay); inGap = false; }
            catch (Exception error) when (!(error is IOException))
            {
                // A planner revision can temporarily invalidate reflection and patch targets.
                if (!inGap) Emit("observer.gap", ",\"error\":\"" + error.GetType().Name + "\"");
                inGap = true;
            }
        }

        bool inGap;
        void SampleWorkshop(object overlay)
        {
            var loader = Read(overlay, "view");
            var current = Read(loader, "Current");
            int build = (int)Read(loader, "Revision");
            if (current != null && revision != build)
            {
                revision = build;
                Emit("planner", $",\"revision\":{build},\"version\":\"{current.GetType().Assembly.GetName().Version}\"");
            }
            if (current != null) Actions.Attach(this, current.GetType(), loader.GetType(), overlay.GetType());
            string panel = (bool)Read(overlay, "open") ? Tabs[(int)Read(overlay, "tab")] : null;
            if (panel == "inventory" && current != null)
                panel = Pages[Convert.ToInt32(Read(Read(current, "navigation"), "Inventory"))];
            if (panel != page)
            {
                page = panel;
                Emit(panel == null ? "workshop.close" : "panel." + panel);
            }
            if (current != null)
            {
                TrackOrders(current);
                if (panel == "craft") PlanShortages(current);
                else shortages.Clear();
            }
            if (panel != "stash" && panel != "restock") return;
            var transfer = Read(current, "transfer");
            if ((bool)Read(current, "inventoryNeedsScan")) return;
            bool error = transfer == null && (bool)Read(current, "inventoryWarning");
            if (error && !unavailable) Emit(panel + ".unavailable");
            unavailable = error;
            if (transfer == null || ReferenceEquals(transfer, plan)) return;
            plan = transfer;
            bool receipt = (bool)Read(current, "showingReceipt");
            int unmatched = 0;
            foreach (var line in (IEnumerable)Read(plan, "Lines"))
                if ((string)Read(line, "Note") == "No matching storage") unmatched++;
            string source = Read(plan, "CombinedVehicle") != null ? "both" :
                (bool)Read(plan, "backpackSource") ? "backpack" : "vehicle";
            string state = receipt ? "receipt" : (bool)Read(current, "inventoryWarning") ? "warning" : "preview";
            Emit(panel + "." + state, $",\"source\":\"{source}\",\"items\":{Read(plan, "Total")}" +
                (receipt ? "" : $",\"unmatched\":{unmatched}"));
        }

        static object Read(object value, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var type = value.GetType();
            var field = type.GetField(name, flags);
            if (field != null) return field.GetValue(value);
            return type.GetProperty(name, flags).GetValue(value);
        }
    }
}
