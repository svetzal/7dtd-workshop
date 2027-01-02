using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    // Construct only after the exchange commits. Queued output is not carried yet.
    internal sealed class LoadoutOutcome
    {
        public readonly List<string> Packed = new List<string>();
        public readonly List<string> Details = new List<string>();
        public readonly string Summary, Message;

        public LoadoutOutcome(Loadout active, LoadoutExchange exchange, LoadoutReadiness current,
            string crafting, IEnumerable<SupplyCraft> orders, Func<string, string> label)
        {
            bool ready = current.Ready && active.Configured;
            Summary = ready ? active.Name + " ready." : active.Name + "   /   " +
                (current.Ready ? current.Summary : $"Applied   /   {current.Gaps.Count} still to fix");
            Packed.Add(exchange.TransferSummary);
            var skipped = orders.Where(o => o.Recipe == null).Select(o => label(o.Name) + "   /   " + o.Summary).ToList();
            Packed.AddRange(skipped.Take(2));
            Packed.AddRange(exchange.Restocked.Select(item => "Restocked   /   " + item));
            Packed.AddRange(exchange.EquipmentChanges);
            if (crafting.Length > 0) Packed.Add(crafting);
            if (exchange.RepairIssue != null) Details.Add(exchange.RepairIssue);
            Details.AddRange(current.Gaps);
            Details.AddRange(skipped);
            Message = Summary + " " + (exchange.Restocked.Count == 0 ? exchange.TransferSummary :
                "Restocked " + string.Join(", ", exchange.Restocked.Take(2)) +
                (exchange.Restocked.Count > 2 ? $" +{exchange.Restocked.Count - 2} more." : "."));
            if (crafting.Length > 0) Message += " " + crafting;
            if (skipped.Count > 0) Message += " " + skipped[0];
        }
    }

    // Count the items the player has now. A planned move or a queued recipe
    // cannot satisfy a target until its output reaches the correct inventory.
    internal sealed class LoadoutReadiness
    {
        public readonly List<string> Gaps = new List<string>();
        public readonly string Summary;
        public bool Ready => Gaps.Count == 0;

        public LoadoutReadiness(Loadout target, ItemStack[] bag, ItemStack[] belt, Func<string, string> label,
            Func<ItemValue, int> durability = null, bool[] locked = null)
        {
            if (!target.Configured)
            {
                Summary = "No supplies or toolbelt slots configured";
                return;
            }
            int supplies = 0, slots = 0;
            foreach (var pair in target.Keep.OrderBy(p => label(p.Key)))
            {
                int held = InventoryPlan.Available(bag, pair.Key);
                if (target.Limits.Contains(pair.Key))
                {
                    if (held <= pair.Value) supplies++;
                    else Gaps.Add($"Backpack   /   {label(pair.Key)}   {held:N0}   /   Up to {pair.Value:N0}   /   Stash {held - pair.Value:N0}");
                }
                else if (held >= pair.Value) supplies++;
                else Gaps.Add($"Backpack   /   {label(pair.Key)}   {held:N0} of {pair.Value:N0}   /   Need {pair.Value - held:N0}");
            }
            foreach (var pair in target.Equipment)
            {
                var matches = pair.Value.Select(pair.Key, bag, locked).ToList();
                int missing = pair.Value.Count - matches.Count;
                int pins = pair.Value.Specific.Count - matches.Count(m => m.Pin >= 0);
                int repairs = target.Upgrades ? matches.Count(m => LoadoutExchange.NeedsRepair(bag[m.Slot].itemValue, durability)) : 0;
                string title = "Backpack   /   " + label(pair.Key);
                if (missing > 0) Gaps.Add($"{title}   {matches.Count} of {pair.Value.Count}   /   Need {missing}" +
                    (pins > 0 ? $" ({pins} chosen)" : ""));
                if (repairs > 0) Gaps.Insert(0, $"{title}   /   Repair {repairs}");
                if (missing == 0 && repairs == 0) supplies++;
            }
            if (target.Belt.Length > 0 && target.Belt.Length != belt.Length)
                Gaps.Add("Toolbelt size changed. Capture the current toolbelt in Manage.");
            else for (int i = 0; i < target.Belt.Length; i++)
            {
                var wanted = target.Belt[i];
                var stack = belt[i];
                if (wanted == null)
                {
                    if (stack.IsEmpty()) slots++;
                    else Gaps.Add($"Toolbelt #{i + 1}   /   Clear this slot");
                    continue;
                }
                int held = LoadoutExchange.Exact(stack, wanted) || BeltUpgrades.Better(target, wanted, stack)
                    ? stack.count : 0;
                if (held == wanted.Count && target.Upgrades && LoadoutExchange.NeedsRepair(stack.itemValue, durability))
                    Gaps.Insert(0, $"Toolbelt #{i + 1}   /   Repair {label(wanted.Name)}");
                else if (held == wanted.Count) slots++;
                else
                {
                    string item = label(wanted.Name) + (wanted.Quality > 0 ? $" Q{wanted.Quality} (saved item)" : "");
                    Gaps.Add($"Toolbelt #{i + 1}   /   {item}   {held:N0} of {wanted.Count:N0}");
                }
            }
            string state = Ready ? "Ready" : $"{Gaps.Count} to fix";
            Summary = $"{state}    /    Supplies {supplies}/{target.SupplyCount}" +
                (target.Belt.Length == 0 ? "" : $"    /    Belt {slots}/{target.Belt.Length}");
        }
    }
}
