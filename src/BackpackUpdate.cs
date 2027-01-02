using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    // Capture supplies by type. An existing target describes what to carry on future
    // trips, even when the player has used some of it or is carrying a different tool.
    internal sealed class BackpackUpdate
    {
        readonly Loadout active, next;
        readonly StorageGrid bag;
        public readonly List<(string Action, string Name, string Rule)> Rows = new List<(string, string, string)>();
        public readonly int Added, Removed;
        public bool Changed => Added + Removed > 0;
        public string Title => active.Name;

        public BackpackUpdate(Loadout target, StorageGrid backpack, Func<string, string> label)
        {
            active = target;
            bag = backpack;
            next = Loadout.CaptureSupplies(bag, false);
            var saved = new HashSet<string>(active.Keep.Keys.Concat(active.Equipment.Keys));
            var carried = new HashSet<string>(next.Keep.Keys.Concat(next.Equipment.Keys));
            foreach (var name in saved.Except(carried).OrderBy(label))
            {
                Rows.Add(("Remove", name, Rule(active, name)));
                Removed++;
            }
            foreach (var name in carried.Except(saved).OrderBy(label))
            {
                Rows.Add(("Add", name, Rule(next, name)));
                Added++;
            }
            foreach (var name in saved.Intersect(carried).OrderBy(label))
            {
                next.Keep.Remove(name);
                next.Equipment.Remove(name);
                if (active.Equipment.TryGetValue(name, out var gear)) next.Equipment[name] = gear;
                else
                {
                    next.Keep[name] = active.Keep[name];
                    if (active.Limits.Contains(name)) next.Limits.Add(name);
                }
                Rows.Add(("Keep", name, Rule(active, name)));
            }
        }

        static string Rule(Loadout source, string name)
        {
            if (source.Equipment.TryGetValue(name, out var gear))
                return $"Carry {gear.Count:N0}   /   {gear.Specific.Count} chosen";
            return (source.Limits.Contains(name) ? "Up to " : "Carry ") + source.Keep[name].ToString("N0");
        }

        public bool Apply(Loadout selected, StorageGrid current, Action save)
        {
            if (selected != active || bag.Grid != current.Grid || bag.Before.Length != current.Before.Length ||
                !bag.Before.Zip(current.Before, StorageGrid.Same).All(equal => equal)) return false;
            if (!Changed) return true;
            var previous = (active.Keep, active.Limits, active.Equipment);
            (active.Keep, active.Limits, active.Equipment) = (next.Keep, next.Limits, next.Equipment);
            try { save(); }
            catch
            {
                (active.Keep, active.Limits, active.Equipment) = previous;
                throw;
            }
            return true;
        }
    }
}
