using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    // Only the active loadout and carried items participate. No base access is needed.
    internal sealed class BeltUpgrades
    {
        internal sealed class Offer
        {
            public int Slot, Source;
            public SavedItem Saved, Candidate;
            public bool Equipped => Source < 0;
        }

        readonly Loadout target;
        readonly StorageGrid belt, bag;
        public readonly List<Offer> Offers = new List<Offer>();

        internal static string Identity(ItemValue item, bool equipped = false) =>
            $"{(equipped ? "belt" : "bag")}/{item.Quality}/{item.Seed}/{SavedItem.Parts(item)}";

        internal static bool Better(Loadout target, SavedItem saved, ItemStack item) =>
            saved.Quality > 0 && !item.IsEmpty() && item.count == 1 && item.itemValue.HasQuality &&
            !item.itemValue.ItemClass.IsQuestItem && item.itemValue.ItemClass.GetItemName() == saved.Name &&
            item.itemValue.Quality > saved.Quality &&
            !target.Belt.Any(s => s != null && LoadoutExchange.Exact(item, s));

        public BeltUpgrades(Loadout target, ItemStackGrid toolbelt, ItemStackGrid backpack)
            : this(target, new StorageGrid(toolbelt, "Toolbelt"), new StorageGrid(backpack, "Backpack")) {}

        internal BeltUpgrades(Loadout target, StorageGrid belt, StorageGrid bag)
        {
            this.target = target;
            this.belt = belt;
            this.bag = bag;
            if (target.Belt.Length != belt.Before.Length) return;
            var used = new HashSet<int>();
            foreach (var pair in target.Equipment)
                foreach (var match in pair.Value.Select(pair.Key, bag.Before, bag.Locked))
                    used.Add(match.Slot);
            for (int i = 0; i < target.Belt.Length; i++)
            {
                var saved = target.Belt[i];
                var current = belt.Before[i];
                if (saved == null || saved.Quality == 0 || current.IsEmpty() || belt.Locked[i] ||
                    current.itemValue.ItemClass.IsQuestItem || current.itemValue.ItemClass.GetItemName() != saved.Name) continue;
                int source = -1;
                var next = current;
                if (!Better(target, saved, current))
                {
                    if (!LoadoutExchange.Exact(current, saved)) continue;
                    source = Enumerable.Range(0, bag.Before.Length)
                        .Where(j => !used.Contains(j) && !bag.Locked[j] && Better(target, saved, bag.Before[j]) &&
                            LoadoutExchange.Fits(bag.Before[j], belt, i) && LoadoutExchange.Fits(current, bag, j) &&
                            LoadoutExchange.CanTransferParts(current.itemValue, bag.Before[j].itemValue))
                        .OrderByDescending(j => bag.Before[j].itemValue.Quality)
                        .ThenBy(j => bag.Before[j].itemValue.UseTimes).DefaultIfEmpty(-1).First();
                    if (source < 0) continue;
                    next = bag.Before[source];
                    used.Add(source);
                }
                if (saved.Declined == Identity(next.itemValue, source < 0)) continue;
                Offers.Add(new Offer { Slot = i, Source = source, Saved = saved, Candidate = SavedItem.Capture(next) });
            }
        }

        public void Apply(BeltUpgrades fresh, Action save, Offer only = null, bool decline = false)
        {
            if (fresh == null || target != fresh.target || belt.Grid != fresh.belt.Grid || bag.Grid != fresh.bag.Grid ||
                Offers.Count != fresh.Offers.Count || (only != null && !Offers.Contains(only)) ||
                !Offers.Zip(fresh.Offers, (a, b) => a.Saved == b.Saved && a.Slot == b.Slot && a.Source == b.Source &&
                    StorageGrid.Same(belt.Before[a.Slot], fresh.belt.Before[b.Slot]) &&
                    (a.Equipped || StorageGrid.Same(bag.Before[a.Source], fresh.bag.Before[b.Source]))).All(same => same))
                throw new InvalidOperationException("Gear changed. Review the upgrades again.");

            var previous = target.Belt;
            var updated = (SavedItem[])previous.Clone();
            foreach (var offer in fresh.Offers.Where(o => only == null || only.Slot == o.Slot))
            {
                var current = fresh.belt.After[offer.Slot];
                var next = offer.Equipped ? current : fresh.bag.After[offer.Source];
                if (decline)
                {
                    updated[offer.Slot] = offer.Saved.Decline(Identity(next.itemValue, offer.Equipped));
                    continue;
                }
                if (!offer.Equipped)
                {
                    LoadoutExchange.TransferParts(current.itemValue, next.itemValue);
                    fresh.bag.After[offer.Source] = current;
                    fresh.belt.After[offer.Slot] = next;
                }
                updated[offer.Slot] = SavedItem.Capture(next);
            }
            var writes = new List<(Action, Action)>();
            fresh.bag.Prepare(writes);
            fresh.belt.Prepare(writes);
            writes.Add((() => { target.Belt = updated; save(); }, () => target.Belt = previous));
            Transfers.Commit(writes);
        }
    }
}
