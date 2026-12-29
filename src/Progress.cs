using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Workshop
{
    internal sealed class CraftHistory
    {
        static readonly ConditionalWeakTable<World, CraftHistory> histories = new ConditionalWeakTable<World, CraftHistory>();
        public static CraftHistory For(World world) => histories.GetValue(world, _ => new CraftHistory());

        public readonly List<SubmittedJob> Jobs = new List<SubmittedJob>();
        public int NextPlan => Jobs.Count == 0 ? 1 : Jobs[0].Plan + 1;

        public void Record(SubmittedJob job)
        {
            int index = Jobs.FindIndex(j => j.Plan != job.Plan);
            Jobs.Insert(index < 0 ? Jobs.Count : index, job);
        }

        public void Update(HashSet<TileEntityWorkstation> nearby)
        {
            foreach (var job in Jobs)
                foreach (var part in job.Stations)
                    part.Update(nearby);
        }
    }

    internal sealed class SubmittedJob
    {
        public readonly int Plan, Total;
        public readonly string Name, Icon;
        public readonly List<StationProgress> Stations;
        public int Done => Stations.Sum(s => s.Done);

        public SubmittedJob(int plan, Recipe recipe, Dictionary<CraftStation, int> parts)
        {
            Plan = plan;
            var product = recipe.GetOutputItemClass();
            Name = product.GetLocalizedItemName() + (product.HasQuality ? $"  T{recipe.craftingTier}" : "");
            Icon = product.GetIconName();
            Stations = parts.Select(p => new StationProgress(p.Key, recipe, p.Value)).ToList();
            Total = parts.Values.Sum();
        }
    }

    internal sealed class StationProgress
    {
        readonly WeakReference<TileEntityWorkstation> station;
        readonly Recipe recipe;
        long? expectedOutput;
        public readonly string Name;
        public readonly int Total;
        public int Done { get; private set; }
        public string State { get; private set; } = "Unavailable";
        public double? Seconds { get; private set; }

        public StationProgress(CraftStation target, Recipe recipe, int total)
        {
            station = new WeakReference<TileEntityWorkstation>(target.Tile);
            Name = target.Name;
            this.recipe = recipe;
            Total = total;
            expectedOutput = Output(target.Tile) + (long)total * recipe.count;
            foreach (var entry in target.Tile.Queue) expectedOutput += Pending(entry);
        }

        long Output(TileEntityWorkstation tile) => tile.Output
            .Where(s => s?.itemValue?.type == recipe.itemValueType).Sum(s => (long)s.count);

        long Pending(RecipeQueueItem entry) => entry?.Recipe?.itemValueType == recipe.itemValueType &&
            entry.Multiplier > 0 ? (long)entry.Multiplier * entry.Recipe.count : 0;

        public void Update(HashSet<TileEntityWorkstation> nearby)
        {
            if (Done == Total) return;
            Seconds = null;
            State = "Unavailable";
            if (!station.TryGetTarget(out var tile) || !nearby.Contains(tile) ||
                tile.Queue == null || tile.Output == null) return;

            // Cycle moves recipes between slots. Each dispatch prepares its own recipe instance.
            double seconds = 0;
            long output = Output(tile), pending = 0;
            bool queued = false;
            for (int i = tile.Queue.Length - 1; i >= 0; i--)
            {
                var entry = tile.Queue[i];
                if (entry?.Recipe == null || entry.Multiplier <= 0) continue;
                seconds += Report.Remaining(entry.Multiplier, entry.CraftingTimeLeft, entry.OneItemCraftTime);
                pending += Pending(entry);
                if (ReferenceEquals(entry.Recipe, recipe))
                {
                    Done = Total - entry.Multiplier;
                    expectedOutput = output + pending;
                    if (tile.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] && !tile.IsBurning)
                        State = "Fire off";
                    else
                    {
                        State = queued ? "Queued" : "Crafting";
                        Seconds = seconds;
                    }
                    return;
                }
                queued = true;
            }
            // An empty slot alone can mean a cancellation. Check the tray once before losing identity.
            if (output >= expectedOutput)
            {
                Done = Total;
                State = "Complete";
            }
            else
            {
                State = "Unconfirmed";
                expectedOutput = null;
            }
        }
    }

    internal static partial class Survey
    {
        public static void UpdateProgress(World world, CraftHistory history)
        {
            var origin = WorkshopBase.Origin(world, world.GetPrimaryPlayer().position);
            history.Update(new HashSet<TileEntityWorkstation>(Nearby(world, origin)
                .OfType<TileEntityWorkstation>().Where(t => t.IsPlayerPlaced && !t.IsUserAccessing())));
        }
    }
}
