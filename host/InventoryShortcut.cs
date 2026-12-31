using System;

namespace Workshop
{
    public enum InventoryAction { Preview, Stash, Restock, RestockAndCraft, Prepare, PrepareAndSpend }

    internal sealed class InventoryShortcut
    {
        readonly InventoryAction action;
        readonly float deadline;
        bool finished;

        internal InventoryShortcut(InventoryAction action, float now)
        {
            this.action = action;
            deadline = now + 10;
        }

        // Only an uninterrupted request may survive a frame while chunks load.
        internal string Advance(float now, bool interrupted, bool inReach, Func<bool> ready,
            Func<InventoryAction, string> apply, string site)
        {
            if (finished) return "";
            finished = true;
            if (interrupted) return "";
            if (!inReach) return "Outside " + site + ". Choose Nearby or enable remote transfers.";
            if (now >= deadline) return "Storage took too long to load. Try again.";
            if (ready()) return apply(action);
            finished = false;
            return null;
        }

        internal static InventoryAction ChoosePrepare(bool shift, bool immediate, bool spend) =>
            shift || !immediate ? InventoryAction.Preview :
            spend ? InventoryAction.PrepareAndSpend : InventoryAction.Prepare;

        internal static InventoryAction Choose(bool restock, bool shift, bool immediateStash,
            bool immediateRestock, bool craft)
        {
            if (shift || !(restock ? immediateRestock : immediateStash)) return InventoryAction.Preview;
            if (!restock) return InventoryAction.Stash;
            return craft ? InventoryAction.RestockAndCraft : InventoryAction.Restock;
        }
    }
}
