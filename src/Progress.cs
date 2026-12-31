using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Workshop
{
    internal sealed class CraftContinuation
    {
        public readonly SubmittedJob Root;
        public bool WaitForStation;
        public readonly Dictionary<int, long> Remaining;

        public CraftContinuation(SubmittedJob root, Dictionary<int, long> remaining)
        {
            Root = root;
            Remaining = remaining;
        }
    }

    internal sealed partial class CraftHistory
    {
        internal const string ReplacementPrompt = "Supply the missing items and Resume, or approve extra crafting.";
        internal const string PickupWarning = "Ingredient pickup unconfirmed. Check Output before resuming.";
        internal static string CheckStation(string name) => $"Check the queue and Output at {name}. Then select Resume.";

        static readonly ConditionalWeakTable<World, CraftHistory> histories = new ConditionalWeakTable<World, CraftHistory>();
        public static CraftHistory For(World world) => histories.GetValue(world, _ => new CraftHistory());

        public readonly List<SubmittedJob> Jobs = new List<SubmittedJob>();
        // Keep dispatch order even though the UI groups the newest plan first.
        readonly List<(WorkshopBase Site, StationProgress Part)> deliveries = new List<(WorkshopBase, StationProgress)>();
        readonly List<(SubmittedJob Final, Recipe Recipe, int Tier, List<StationProgress> Parts, Dictionary<int, long> Remaining)> waiting =
            new List<(SubmittedJob, Recipe, int, List<StationProgress>, Dictionary<int, long>)>();
        public bool AwaitingPickup => deliveries.Count > 0 || waiting.Any(w => !w.Final.Stopped);

        public bool NeedsBase(WorkshopBase site) =>
            waiting.Any(w => w.Final.Site == site && !w.Final.Stopped) ||
            deliveries.Any(d => d.Site == site && !d.Part.PickupFinished && !d.Part.CheckTray &&
                (Settings.Pickup != Delivery.Manual || d.Part.Done < d.Part.Total));

        public bool Uses(WorkshopBase site) => Jobs.Any(j => j.Site == site && KeepOrder(j));

        static IEnumerable<StationProgress> Claims(SubmittedJob job) =>
            job.Components.Append(job).SelectMany(j => j.Stations);

        public bool CanResume(SubmittedJob job) => job.Stopped &&
            (Claims(job).Any(p => p.CheckTray) || waiting.Any(w => w.Final == job));

        public void Resume(SubmittedJob job, bool approve = false)
        {
            if (!CanResume(job)) return;
            job.ApprovedCost = approve ? job.ExtraCost : null;
            job.ExtraCost = null;
            // Only a deliberate retry may use stock the player recovered from an unconfirmed tray.
            foreach (var part in Claims(job)) part.Retry();
            var pending = waiting.SingleOrDefault(w => w.Final == job);
            pending.Parts?.RemoveAll(p => p.PickupFinished && !p.Delivered);
            job.Stopped = false;
            job.Status = pending.Final == null ? null : "Waiting for pickup and a fresh stock check";
            Save();
        }

        public void WaitFor(SubmittedJob final, Recipe recipe, int tier, List<SubmittedJob> jobs, Dictionary<int, long> remaining)
        {
            final.Stopped = false;
            final.Status = remaining.Count == 0 ? "Waiting for ingredient pickup" :
                $"Waiting for pickup. {remaining.Count} more ingredient types to craft before assembly.";
            final.Attach(jobs, remaining);
            foreach (var job in jobs) deliveries.AddRange(job.Stations.Select(s => (final.Site, s)));
            waiting.Add((final, recipe, tier, jobs.SelectMany(j => j.Stations).ToList(), remaining));
        }

        public void StageCommitted(SubmittedJob final) => waiting.RemoveAll(w => w.Final == final);

        public void Assemble(SubmittedJob final, SubmittedJob assembly)
        {
            final.StartAssembly(assembly);
            deliveries.AddRange(assembly.Stations.Select(s => (final.Site, s)));
        }

        public void FinishIngredients(Func<Recipe, int, int, int, CraftContinuation, string> submit, WorkshopBase site = null)
        {
            foreach (var pending in waiting.ToArray())
            {
                var final = pending.Final;
                if (final.Site != site || final.Stopped) continue;
                bool lost = pending.Parts.Any(p => p.PickupFinished && !p.Delivered);
                if (!lost && pending.Parts.Any(p => !p.Delivered)) continue;
                string prior = final.Status;
                final.Stopped = true;
                if (lost)
                {
                    final.Status = PickupWarning;
                    Save();
                    continue;
                }
                final.Status = "Check station queues before resuming.";
                var continuation = new CraftContinuation(final, pending.Remaining);
                string error = submit(pending.Recipe, final.Total, pending.Tier, final.Plan, continuation);
                final.ApprovedCost = null;
                if (error == null) continue;
                final.Stopped = !continuation.WaitForStation;
                final.Status = continuation.WaitForStation ? "Auto retry   /   " + error : error;
                if (final.Stopped || prior != final.Status) Save();
            }
        }
        // Protect only inputs still needed by an unqueued parent. Outputs in a station
        // and work still to be made are not stock. The original order can use its own share.
        public Dictionary<int, long> Held(WorkshopBase site, SubmittedJob owner = null)
        {
            var held = new Dictionary<int, long>();
            foreach (var stage in waiting.Where(w => w.Final != owner && w.Final.Site == site))
            {
                var needed = new Dictionary<int, long>();
                var parents = new Stack<ProgressBranch>();
                foreach (var branch in stage.Final.Branches)
                {
                    while (parents.Count > branch.Depth) parents.Pop();
                    if (branch.Product != 0 && (parents.Count == 0 || parents.Peek().Waiting))
                    {
                        needed.TryGetValue(branch.Product, out long count);
                        needed[branch.Product] = count + branch.Need;
                    }
                    parents.Push(branch);
                }
                foreach (var pair in needed)
                {
                    stage.Remaining.TryGetValue(pair.Key, out long future);
                    long queued = stage.Final.Components.Where(j => j.Product == pair.Key)
                        .SelectMany(j => j.Stations).Where(s => !s.Delivered).Sum(s => (long)s.Uncollected);
                    held.TryGetValue(pair.Key, out long count);
                    held[pair.Key] = count + Math.Max(0, pair.Value - future - queued);
                }
            }
            return held;
        }

        public void Protect(WorkshopBase site, Dictionary<string, List<Survey.Source>> bins, SubmittedJob owner = null)
        {
            Protect(bins, Held(site, owner));
        }

        public static void Protect(Dictionary<string, List<Survey.Source>> bins, Dictionary<int, long> held)
        {
            foreach (var pair in held)
            {
                if (!bins.TryGetValue(ItemClass.list[pair.Key].GetItemName(), out var sources)) continue;
                long left = pair.Value;
                var protectedSlots = new List<Survey.Source>();
                foreach (var source in sources)
                {
                    int keep = (int)Math.Min(left, source.Available);
                    left -= keep;
                    protectedSlots.Add(new Survey.Source(source.Box, source.Grid, source.Index, source.Keep + keep, source.IngredientOnly));
                }
                bins[ItemClass.list[pair.Key].GetItemName()] = protectedSlots;
            }
        }

        public int StoppedOrders => Jobs.Count(j => j.Stopped);
        public int OrdersInTray => Jobs.Count(j => !j.Stopped && j.InTray);
        public int ActiveOrders => Jobs.Count(j => !j.Stopped && j.Done < j.Total);
        public int NextPlan => Jobs.Count == 0 ? 1 : Jobs[0].Plan + 1;

        public void Record(SubmittedJob job)
        {
            int index = Jobs.FindIndex(j => j.Plan < job.Plan);
            Jobs.Insert(index < 0 ? Jobs.Count : index, job);
            deliveries.AddRange(job.Stations.Select(s => (job.Site, s)));
        }

        public void Collect(HashSet<TileEntityWorkstation> nearby, ItemStackGrid bag, WorkshopBase site = null)
        {
            Update(nearby, site);
            bool changed = false;
            for (int i = 0; i < deliveries.Count; i++)
            {
                if (deliveries[i].Site != site) continue;
                var part = deliveries[i].Part;
                if (!part.TryCollect(nearby, bag, out var tile, out var before, out int moved)) continue;
                changed = true;
                // Later jobs counted this yield in their original tray or work ahead.
                for (int j = i + 1; j < deliveries.Count; j++)
                    deliveries[j].Part.EarlierPickup(tile, part.Product, before, moved);
            }
            if (deliveries.RemoveAll(p => p.Part.PickupFinished) > 0 || changed) Save();
        }

        public void Update(HashSet<TileEntityWorkstation> nearby, WorkshopBase site = null)
        {
            foreach (var root in Jobs.Where(j => j.Site == site))
            {
                foreach (var part in Claims(root))
                {
                    part.Update(nearby);
                    if (!part.CheckTray || root.Stopped) continue;
                    root.Stopped = true;
                    root.Status = CheckStation(part.Name);
                    Save();
                }
            }
        }
    }

    internal sealed partial class SubmittedJob
    {
        public WorkshopBase Site { get; internal set; }
        public readonly int Plan, Product;
        public int Total { get; private set; }
        double secondsPerCraft;
        public readonly List<SubmittedJob> Components = new List<SubmittedJob>();
        public readonly List<ProgressBranch> Branches = new List<ProgressBranch>();
        public bool Stopped;
        public bool InTray => Settings.Pickup != Delivery.Manual && Done == Total && Stations.Any(p => !p.PickupFinished);
        public double Work => secondsPerCraft * Total;
        public double DoneWork => secondsPerCraft * Done;
        public double PlannedWork => Work + Components.Sum(j => j.Work) + Branches.Sum(b => b.PendingWork);
        public double FinishedWork => DoneWork + Components.Sum(j => j.DoneWork);
        public double? Estimate
        {
            get
            {
                if (Stopped) return null;
                var active = Components.Append(this).SelectMany(j => j.Stations).Where(s => s.Done < s.Total).ToList();
                if (active.Any(s => !s.Seconds.HasValue)) return null;
                if (active.Count == 0) return Done == Total ? 0 : (double?)null;
                return active.Max(s => s.Seconds.Value) + (Stations.Count == 0 ? Work : 0) + Branches.Sum(b => b.PendingWork);
            }
        }

        public IEnumerable<int> VisibleBranches(HashSet<int> collapsed)
        {
            int hiddenBelow = int.MaxValue;
            for (int i = 0; i < Branches.Count; i++)
            {
                int depth = Branches[i].Depth;
                if (depth > hiddenBelow) continue;
                yield return i;
                hiddenBelow = collapsed.Contains(i) ? depth : int.MaxValue;
            }
        }

        public void CaptureTree(List<IngredientRow> rows, Recipe recipe)
        {
            if (rows != null)
                foreach (var row in rows) Branches.Add(new ProgressBranch(row));
            else
                foreach (var item in recipe.ingredients)
                    Branches.Add(new ProgressBranch(new IngredientRow {
                        Name = SupplyNames.Display(item.itemValue.ItemClass), Icon = item.itemValue.ItemClass.GetIconName(),
                        Need = (long)item.count * Total }));
        }

        public void Attach(List<SubmittedJob> jobs, Dictionary<int, long> remaining)
        {
            Components.AddRange(jobs);
            foreach (var branch in Branches)
            {
                branch.Jobs.AddRange(jobs.Where(j => j.Product == branch.Product));
                branch.Waiting = remaining.ContainsKey(branch.Product);
            }
        }

        public void StartAssembly(SubmittedJob assembly)
        {
            foreach (var branch in Branches) branch.Waiting = false;
            Stopped = false;
            Status = null;
            Total = assembly.Total;
            secondsPerCraft = assembly.secondsPerCraft;
            Stations.AddRange(assembly.Stations);
        }
        public readonly string Name, Icon;
        public string Status;
        // Approval lasts one stock check. Reloading a save always requires a fresh quote.
        public string ExtraCost, ApprovedCost;
        public readonly List<StationProgress> Stations;
        public int Done => Stations.Sum(s => s.Done);

        public SubmittedJob(int plan, Recipe recipe, Dictionary<CraftStation, int> parts, int? waitingCount = null, int owner = 0)
        {
            Plan = plan;
            Product = recipe.itemValueType;
            secondsPerCraft = Math.Max(.01, recipe.craftingTime);
            var product = recipe.GetOutputItemClass();
            Name = SupplyNames.Display(product) + (product.HasQuality ? $"  T{recipe.craftingTier}" : "");
            Icon = product.GetIconName();
            Stations = parts.Select(p => new StationProgress(p.Key, recipe, p.Value, owner)).ToList();
            Total = waitingCount ?? parts.Values.Sum();
        }
    }

    // Preserve the submitted tree even as pickups change the next stock survey.
    // Shared branches refer to the same queued job. Only the root counts its work.
    internal sealed partial class ProgressBranch
    {
        public readonly string Name, Icon;
        public readonly long Need;
        public readonly int Depth, Product;
        public readonly List<SubmittedJob> Jobs = new List<SubmittedJob>();
        public bool Waiting;
        readonly double planned;
        public double PendingWork => Waiting ? planned : 0;

        public ProgressBranch(IngredientRow row)
        {
            Name = row.Name;
            Icon = row.Icon;
            Depth = row.Depth;
            Need = row.Need;
            Product = row.Ingredient?.itemValue.type ?? 0;
            if (row.Step == null) return;
            Product = row.Step.Prepared.itemValueType;
            planned = Math.Max(.01, row.Step.Prepared.craftingTime) * row.Step.Crafts;
            Waiting = true;
        }
    }

    internal sealed partial class StationProgress
    {
        readonly WeakReference<TileEntityWorkstation> station;
        readonly Recipe recipe;
        Recipe queuedRecipe;
        long? expectedOutput;
        readonly int[] protectedCounts;
        int remaining;
        public int Uncollected => remaining;
        public int Product => recipe.itemValueType;
        public bool Delivered { get; private set; }
        public bool PickupFinished => remaining == 0 || !expectedOutput.HasValue || (!position.HasValue && !station.TryGetTarget(out _));
        public readonly string Name;
        public readonly int Total;
        public int Done { get; private set; }
        public string State { get; private set; } = "Unavailable";
        public double? Seconds { get; private set; }

        public StationProgress(CraftStation target, Recipe recipe, int total, int owner)
        {
            this.owner = owner;
            station = new WeakReference<TileEntityWorkstation>(target.Tile);
            Name = target.Name;
            this.recipe = recipe;
            Total = total;
            remaining = checked(total * recipe.count);
            protectedCounts = target.Tile.Output.Select(s => s?.itemValue?.type == Product ? s.count : 0).ToArray();
            expectedOutput = Output(target.Tile) + remaining;
            foreach (var entry in target.Tile.Queue) expectedOutput += Pending(entry);
        }

        public void EarlierPickup(TileEntityWorkstation tile, int product, ItemStack[] before, int moved)
        {
            if (product != Product || !station.TryGetTarget(out var target) || tile != target) return;
            expectedOutput -= moved;
            for (int i = 0; i < protectedCounts.Length && i < before.Length; i++)
                protectedCounts[i] = Math.Max(0, protectedCounts[i] - ((before[i]?.count ?? 0) - (tile.Output[i]?.count ?? 0)));
        }

        public bool TryCollect(HashSet<TileEntityWorkstation> nearby, ItemStackGrid bag,
            out TileEntityWorkstation tile, out ItemStack[] before, out int moved)
        {
            moved = 0;
            before = null;
            tile = null;
            if (reconnect || remaining == 0 || !expectedOutput.HasValue || !station.TryGetTarget(out tile) || !nearby.Contains(tile) || Done != Total ||
                tile.IsUserAccessing() || tile.Output == null) return false;
            before = tile.Output;
            if (Output(tile) < expectedOutput || tile.Output.Length != protectedCounts.Length)
            {
                State = "Output changed";
                remaining = 0;
                return false;
            }
            moved = Backpack.Collect(tile, bag, recipe, protectedCounts, remaining);
            remaining -= moved;
            expectedOutput -= moved;
            Delivered = remaining == 0;
            State = remaining == 0 ? "In backpack" : $"In Output   /   {remaining:N0} left";
            return moved > 0;
        }

        long Output(TileEntityWorkstation tile) => tile.Output
            .Where(s => s?.itemValue?.type == recipe.itemValueType).Sum(s => (long)s.count);

        long Pending(RecipeQueueItem entry) => entry?.Recipe?.itemValueType == recipe.itemValueType &&
            entry.Multiplier > 0 ? (long)entry.Multiplier * entry.Recipe.count : 0;

        public void Update(HashSet<TileEntityWorkstation> nearby)
        {
            if (position.HasValue && !PickupFinished &&
                (!station.TryGetTarget(out var original) || !nearby.Contains(original))) reconnect = true;
            if (reconnect && !Reconnect(nearby)) return;
            if (Done == Total || !expectedOutput.HasValue) return;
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
                if (ReferenceEquals(entry.Recipe, queuedRecipe ?? recipe))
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
        public static HashSet<TileEntityWorkstation> AvailableStations(World world, UnityEngine.Vector3 origin, int radius) =>
            new HashSet<TileEntityWorkstation>(Nearby(world, origin, radius)
                .OfType<TileEntityWorkstation>().Where(t => t.IsPlayerPlaced && !t.IsUserAccessing()));
    }
}
