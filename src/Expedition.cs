using System;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    internal sealed class Expedition
    {
        public readonly string Loadout;
        public readonly int Plan;
        public string Status { get; private set; }
        public bool Finished { get; private set; }
        int lastMinutes = int.MaxValue;
        bool started;
        string lastAlert;
        float nextReminder;

        public Expedition(string loadout, int plan)
        {
            Loadout = loadout;
            Plan = plan;
            Status = $"Preparing {loadout}   /   Plan {plan}";
        }

        public string Update(float now, CraftHistory history, LoadoutReadiness carried)
        {
            if (Finished) return null;
            if (carried.Ready)
            {
                Finished = true;
                return Status = Loadout + " ready.";
            }
            var orders = history.Jobs.Where(j => j.Plan == Plan).ToList();
            var stopped = orders.FirstOrDefault(j => j.Stopped);
            if (stopped != null)
                return Alert($"{Loadout}: {stopped.Name} stopped. " + (stopped.Status ?? "Check Progress."));
            var running = orders.Where(j => j.Done < j.Total).ToList();
            if (running.Count == 0)
            {
                if (orders.Any(j => j.InTray || j.BeltOrder != null) || Settings.Pickup == Delivery.Manual)
                    return Alert($"{Loadout}: waiting for pickup. Check Progress.");
                Finished = true;
                return Status = $"{Loadout}: {carried.Gaps.First()}";
            }

            var station = running.SelectMany(j => j.Components.Append(j)).SelectMany(j => j.Stations)
                .FirstOrDefault(s => s.State == "Fire off" || s.State == "Unconfirmed");
            if (station != null)
                return Alert($"{Loadout}: {station.State} at {station.Name}. Check Progress.");
            lastAlert = null;
            var times = running.Select(j => j.Estimate).ToArray();
            if (times.Any(t => !t.HasValue))
            {
                Status = $"{Loadout}: waiting for station updates. Check Progress.";
                return null;
            }
            double seconds = times.Max().Value;
            int minutes = Math.Max(1, (int)Math.Ceiling(seconds / 60));
            Status = seconds < 30 ? $"{Loadout}: finishing crafting." : $"{Loadout}: about {minutes}m of crafting left.";
            // Announce each five-minute boundary once, even after a queue estimate increases.
            int boundary = minutes == 1 ? 1 : ((minutes + 4) / 5) * 5;
            if (!started)
            {
                started = true;
                nextReminder = now + 6;
                return null;
            }
            if (boundary >= lastMinutes || now < nextReminder || seconds < 30) return null;
            lastMinutes = boundary;
            nextReminder = now + 30;
            return Status;
        }

        string Alert(string message)
        {
            Status = message;
            if (lastAlert == message) return null;
            return lastAlert = message;
        }
    }

    public sealed partial class Diagnostics
    {
        void CheckExpedition(EntityPlayerLocal player, float now)
        {
            EnsureLoadouts();
            var active = loadouts.Active;
            var watch = history.Expedition;
            if (active?.Name == watch.Loadout && (active.Belt.Length > 0 || active.Keep.Count > 0))
            {
                var message = watch.Update(now, history, Readiness(player, active));
                if (message != null && InventoryKeys.Notify)
                    GameManager.ShowTooltip(player, message, false, false, 4f);
                if (!watch.Finished) return;
            }
            history.Expedition = null;
            history.Save();
        }
    }
}
