using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal enum MaterialKind { Iron, Clay, Brass, Lead, Sand, Stone }

    internal static class SmallBatches
    {
        internal static readonly MaterialKind[] Materials = (MaterialKind[])Enum.GetValues(typeof(MaterialKind));

        internal sealed class Batch
        {
            public readonly MaterialKind Material;
            public readonly int Slot;
            public int Count;
            public readonly Forge Forge;
            public double Seconds => Count * Forge.Feeds[Material].SecondsEach;

            public Batch(Forge forge, int slot, MaterialKind material)
            {
                Forge = forge;
                Slot = slot;
                Material = material;
            }
        }

        static int Limit(Feed feed)
        {
            if (!(feed.SecondsEach > 0) || feed.SecondsEach > 120) return 0;
            return Math.Min(feed.Room, (int)Math.Min(50, Math.Floor(120 / feed.SecondsEach)));
        }

        public static List<Batch> Plan(List<Forge> forges, Dictionary<MaterialKind, long> stock)
        {
            var active = forges.Where(f => f.Unavailable == null).ToList();
            var total = Materials.ToDictionary(m => m, m => active.Sum(f => (long)f.Feeds[m].Committed));
            var assigned = Materials.ToDictionary(m => m, m => 0);
            var batches = new List<Batch>();
            // Give constrained forges first choice. Reserve one item per slot before sharing the rest.
            foreach (var forge in active.OrderBy(f => Materials.Count(m => stock[m] > 0 && Limit(f.Feeds[m]) > 0)))
            {
                var reserved = Materials.ToDictionary(m => m, m => 0);
                for (int slot = 0; slot < forge.Slots.Length; slot++)
                {
                    if (forge.Slots[slot] != null) continue;
                    var choices = Materials.Where(m => assigned[m] < stock[m] &&
                        reserved[m] < forge.Feeds[m].Room && Limit(forge.Feeds[m]) > 0)
                        // Each forge pays for its own recipes. Count in-flight inputs as
                        // committed here, and use the rest of the bank only to break ties.
                        .OrderBy(m => reserved[m] + (forge.Feeds[m].Loaded > 0 ? 1 : 0))
                        .ThenBy(m => forge.Feeds[m].Committed)
                        .ThenBy(m => assigned[m])
                        .ThenBy(m => total[m]).ToList();
                    if (choices.Count == 0) break;
                    var selected = choices[0];
                    reserved[selected]++;
                    assigned[selected]++;
                    batches.Add(new Batch(forge, slot, selected));
                }
            }

            foreach (var group in batches.GroupBy(b => b.Material))
            {
                long left = stock[group.Key];
                var room = group.Select(b => b.Forge).Distinct().ToDictionary(f => f, f => f.Feeds[group.Key].Room);
                for (int round = 0; round < 50 && left > 0; round++)
                {
                    foreach (var batch in group)
                    {
                        if (left == 0) break;
                        var forge = batch.Forge;
                        if (room[forge] == 0 || batch.Count >= Limit(forge.Feeds[group.Key])) continue;
                        batch.Count++;
                        room[forge]--;
                        left--;
                    }
                }
            }
            return batches;
        }

        public static Page Preview(List<Forge> forges, Dictionary<MaterialKind, long> stock,
            int wood, int coal, long availableWood, long availableCoal)
        {
            var page = new Page("Forge plan");
            var plan = Plan(forges, stock);
            var byForge = plan.ToLookup(b => b.Forge);
            var active = forges.Where(f => f.Unavailable == null).ToList();
            double Finish(Forge f) => Math.Max(f.Melt, byForge[f].Select(b => b.Seconds).DefaultIfEmpty().Max());
            double Extra(Forge f) => Math.Max(0, Math.Max(Finish(f), f.Queue) - f.Fuel);
            string Fuel(IEnumerable<Forge> set) => ForgePlan.ExtraFuel(set.Select(Extra), wood, coal);
            page.Lines.Add($"{forges.Count} forges    /    50 items or 2:00 per free slot    /    Parallel melt ~{Report.Duration(active.Select(Finish).DefaultIfEmpty().Max())}");
            page.Lines.Add("Planned    " + string.Join("     ", Materials.Select(m =>
                $"{m} +{plan.Where(b => b.Material == m).Sum(b => b.Count)}")));
            page.Lines.Add($"Extra fuel   {Fuel(active)}    /    Above reserve   {availableWood:N0} wood, {availableCoal:N0} coal");
            foreach (var f in forges)
            {
                if (f.Unavailable != null)
                {
                    page.Lines.Add($"{f.Name}    {f.Unavailable}");
                    continue;
                }
                string Slot(int i)
                {
                    if (f.Slots[i] != null) return f.Slots[i] + " (in place)";
                    var b = byForge[f].FirstOrDefault(x => x.Slot == i);
                    if (b == null) return "No eligible stock";
                    return $"{b.Material} +{b.Count} (~{Report.Duration(b.Seconds)})";
                }
                page.Lines.Add($"{f.Name}     Melt ~{Report.Duration(Finish(f))}");
                page.Lines.Add($"     1   {Slot(0)}          2   {Slot(1)}");
                page.Lines.Add($"     Fuel on hand {Report.Duration(f.Fuel)}     Extra {Report.Duration(Extra(f))}     {Fuel(new[] { f })}");
            }
            return page;
        }
    }
}
