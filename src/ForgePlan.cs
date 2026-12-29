using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class Feed
    {
        public int Loaded, Room, Committed;
        public int Slot = -1;
        public double Remaining, SecondsEach;
    }

    internal sealed class Forge
    {
        public string Name, Unavailable;
        public readonly Dictionary<MaterialKind, Feed> Feeds = new Dictionary<MaterialKind, Feed>();
        public Feed Iron { get => Feeds[MaterialKind.Iron]; set => Feeds[MaterialKind.Iron] = value; }
        public Feed Clay { get => Feeds[MaterialKind.Clay]; set => Feeds[MaterialKind.Clay] = value; }
        public readonly string[] Slots = new string[2];
        public int EmptySlots => Slots.Count(s => s == null);
        public double Melt, Queue, Fuel;
    }

    internal sealed class Allocation
    {
        public readonly Forge Forge;
        public int Iron, Clay;

        public Allocation(Forge forge) => Forge = forge;

        public double Finish => Math.Max(Forge.Melt, Math.Max(
            Forge.Iron.Remaining + Iron * Forge.Iron.SecondsEach,
            Forge.Clay.Remaining + Clay * Forge.Clay.SecondsEach));

        public double Shortfall => Math.Max(0, Math.Max(Finish, Forge.Queue) - Forge.Fuel);

        public bool HasSlot(Feed feed)
        {
            if (feed.Loaded > 0 || (feed == Forge.Iron ? Iron : Clay) > 0) return true;
            int free = Forge.EmptySlots;
            if (Forge.Iron.Loaded == 0 && Iron > 0) free--;
            if (Forge.Clay.Loaded == 0 && Clay > 0) free--;
            return free > 0;
        }
    }

    internal static class ForgePlan
    {
        public static string ExtraFuel(IEnumerable<double> deficits, int wood, int coal)
        {
            long Needed(int seconds) => deficits.Sum(d => (long)Math.Ceiling(d / seconds));
            return wood <= 0 || coal <= 0 ? "fuel equivalents unavailable" :
                $"{Needed(wood):N0} wood or {Needed(coal):N0} coal";
        }

        public static int RawCapacity(int cap, int committedUnits, int weight) =>
            Math.Max(0, cap - committedUnits) / weight;

        // Raise the lowest raw input levels first. Each additional level costs at
        // most one of each item per forge, regardless of the size of the stockpile.
        public static Allocation[] Distribute(IEnumerable<Forge> forges, long iron, long clay,
            int ironTarget, int clayTarget)
        {
            var rows = forges.Select(f => new Allocation(f)).ToArray();
            var active = rows.Where(r => r.Forge.Unavailable == null).ToArray();
            if (active.Length == 0) return rows;
            for (int level = 1; level <= Math.Max(ironTarget, clayTarget) && (iron > 0 || clay > 0); level++)
            {
                foreach (var row in active)
                {
                    var f = row.Forge;
                    bool addIron = iron > 0 && level <= ironTarget && f.Iron.Loaded + row.Iron < level
                        && row.Iron < f.Iron.Room && row.HasSlot(f.Iron);
                    bool addClay = clay > 0 && level <= clayTarget && f.Clay.Loaded + row.Clay < level
                        && row.Clay < f.Clay.Room && row.HasSlot(f.Clay);
                    // When both need the last slot, favour the more abundant remaining stock.
                    if (addIron && addClay && f.EmptySlots == 1 && f.Iron.Loaded == 0 && f.Clay.Loaded == 0)
                    {
                        if (iron >= clay) addClay = false;
                        else addIron = false;
                    }
                    if (addIron) { row.Iron++; iron--; }
                    if (addClay) { row.Clay++; clay--; }
                }
            }
            return rows;
        }

        static string Load(string name, Allocation row, Feed feed, int added, int target)
        {
            string reason = feed.Loaded + added >= target ? "target" :
                added >= feed.Room ? "cap" : !row.HasSlot(feed) ? "no slot" : "stock short";
            return $"{name} {feed.Loaded:N0} + {added:N0} ({reason})";
        }

        public static Page Preview(List<Forge> forges, long iron, long clay, int percent,
            int ironStack, int clayStack, int wood, int coal)
        {
            var page = new Page($"Forge plan  /  {percent}% of a stack  /  Next load at last scan");
            int it = (int)Math.Ceiling(ironStack * percent / 100d);
            int ct = (int)Math.Ceiling(clayStack * percent / 100d);
            var rows = Distribute(forges, iron, clay, it, ct);
            var active = rows.Where(r => r.Forge.Unavailable == null).ToArray();
            double finish = active.Select(r => r.Finish).DefaultIfEmpty().Max();
            long leftIron = iron - active.Sum(r => (long)r.Iron);
            long leftClay = clay - active.Sum(r => (long)r.Clay);
            page.Lines.Add($"{rows.Length} forges   /   Raw target per forge    Iron {it:N0}    Clay {ct:N0}    /    Parallel melt ~{Report.Duration(finish)}");
            page.Lines.Add($"Boxes    Iron {iron:N0}  ({leftIron:N0} left)      Clay {clay:N0}  ({leftClay:N0} left)");
            string Extra(IEnumerable<Allocation> set) => ExtraFuel(set.Select(r => r.Shortfall), wood, coal);
            page.Lines.Add($"Extra fuel including queues    {Extra(active)}     /     Loaded + proposed below");
            foreach (var row in rows)
            {
                var f = row.Forge;
                if (f.Unavailable != null)
                {
                    page.Lines.Add($"{f.Name}    {f.Unavailable}");
                    continue;
                }
                page.Lines.Add($"{f.Name}     Melt ~{Report.Duration(row.Finish)}");
                page.Lines.Add("     " + Load("Iron", row, f.Iron, row.Iron, it) + "       " +
                    Load("Clay", row, f.Clay, row.Clay, ct));
                page.Lines.Add($"     Fuel on hand {Report.Duration(f.Fuel)}     Extra {Report.Duration(row.Shortfall)}     {Extra(new[] { row })}");
            }
            return page;
        }
    }
}
