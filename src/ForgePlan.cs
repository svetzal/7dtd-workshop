using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class Feed
    {
        public int Loaded, Room, Committed;
        public double SecondsEach;
    }

    internal sealed class Forge
    {
        public string Name, Unavailable;
        public readonly Dictionary<MaterialKind, Feed> Feeds = new Dictionary<MaterialKind, Feed>();
        public readonly string[] Slots = new string[2];
        public readonly string[] Icons = new string[2];
        public double Melt, Queue, Fuel;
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
    }
}
