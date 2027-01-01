using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class CraftStation
    {
        public TileEntityWorkstation Tile;
        public string Name;
        public double Seconds;
        public int FreeSlots;
        public Func<Recipe, bool> Accepts;
        public CraftStation Copy() => (CraftStation)MemberwiseClone();
    }

    internal sealed class BaseStock
    {
        public readonly WorkshopBase Site;
        public bool Loading;
        public readonly List<CraftStation> Stations = new List<CraftStation>();
        public readonly Dictionary<string, List<Survey.Source>> Bins = new Dictionary<string, List<Survey.Source>>();
        public BaseStock(WorkshopBase site) => Site = site;
        public void AddStation(CraftStation station) => Stations.Add(station);
    }

    internal sealed class CraftRow
    {
        public CraftProposal Proposal;
        public bool ByHand;
        public WorkshopBase Site;
        public double Seconds;
        public long Inputs;
        public List<CraftRow> Choices;
        public string Name, Icon, Warning, Summary, Comparison;
        public int Count, ActualCrafts;
        public List<IngredientRow> Tree;
        public readonly List<(string Icon, string Name, long Total)> Ingredients =
            new List<(string, string, long)>();
        public readonly List<(string Name, int Count)> Assignments = new List<(string, int)>();
    }

    internal static class CraftPlan
    {
        // Compare costs and destinations, ignoring queue timers and surplus stock.
        public static (string Before, string After)? Change(List<CraftRow> shown, List<CraftRow> fresh)
        {
            if (shown.Count != fresh.Count) return ($"{shown.Count} jobs", $"{fresh.Count} jobs");
            foreach (var pair in shown.Zip(fresh, (before, after) => (before, after)))
            {
                var a = pair.before;
                var b = pair.after;
                if (a.Proposal != b.Proposal || a.Count != b.Count) return ($"{a.Count} {a.Name}", $"{b.Count} {b.Name}");
                if (a.Site != b.Site) return (a.Site.Name, b.Site.Name);
                if ((a.Warning == null) != (b.Warning == null)) return (a.Warning ?? "Ready", b.Warning ?? "Ready");
                if (a.Warning != null) continue;
                if (a.ByHand != b.ByHand) return (a.ByHand ? "Player" : "Station", b.ByHand ? "Player" : "Station");
                var oldCosts = Costs(a).ToArray();
                var newCosts = Costs(b).ToArray();
                for (int i = 0; i < Math.Max(oldCosts.Length, newCosts.Length); i++)
                    if (oldCosts.ElementAtOrDefault(i) != newCosts.ElementAtOrDefault(i))
                        return (oldCosts.ElementAtOrDefault(i) ?? "No ingredient", newCosts.ElementAtOrDefault(i) ?? "No ingredient");
            }
            return null;
        }

        static IEnumerable<string> Costs(CraftRow row)
        {
            foreach (var item in row.Ingredients) yield return $"{item.Total:N0} {item.Name}";
            if (row.Tree == null) yield break;
            foreach (var part in row.Tree)
                yield return $"{part.Need:N0} {part.Name}" + (part.Step == null ? "" : $" (make {part.Need - part.Have:N0})");
        }

        public static string ShortageHint(List<CraftRow> jobs, CraftRow selected)
        {
            const string fallback = "Have excludes locked slots and earlier jobs. Resolve the red warning before submitting.";
            if (selected.Tree == null) return fallback;
            foreach (var row in selected.Tree.Where(r => r.Shortage))
            {
                var other = jobs.FirstOrDefault(j => j != selected && j.Tree?.Any(r =>
                    r.Shortage && r.Ingredient.itemValue.type == row.Ingredient.itemValue.type) == true);
                if (other != null) return $"Also short of {row.Name} in {other.Name}. Add supplies to unlocked slots and refresh.";
            }
            return fallback;
        }

        // One proposed entry costs one queue slot, regardless of its multiplier.
        public static Dictionary<CraftStation, int> Split(List<CraftStation> stations, Recipe recipe,
            int count, double seconds, Func<CraftStation, int> capacity)
        {
            var eligible = stations.Where(s => s.FreeSlots > 0 && s.Accepts(recipe)).ToList();
            var limits = eligible.Select(s => Math.Min(short.MaxValue, capacity(s))).ToArray();
            var amounts = new int[eligible.Count];
            var result = new Dictionary<CraftStation, int>();
            if (count <= 0 || limits.Sum(x => (long)x) < count) return result;
            for (int n = 0; n < count; n++)
            {
                int next = -1;
                for (int i = 0; i < eligible.Count; i++)
                {
                    if (amounts[i] >= limits[i]) continue;
                    if (next < 0 || eligible[i].Seconds < eligible[next].Seconds) next = i;
                }
                amounts[next]++;
                eligible[next].Seconds += seconds;
            }
            for (int i = 0; i < eligible.Count; i++)
            {
                if (amounts[i] == 0) continue;
                eligible[i].FreeSlots--;
                result.Add(eligible[i], amounts[i]);
            }
            return result;
        }

        public static List<CraftRow> Preview(List<BaseStock> locations, List<CraftRequest> requests, IngredientTree tree, XUiC_CraftingQueue playerQueue = null)
        {
            var rows = new List<CraftRow>();
            CraftPlanner previous = null;
            for (int i = 0; i < requests.Count; i++)
            {
                var job = XUiC_WorkshopPlan.Jobs[i];
                var trials = locations.Select(stock =>
                {
                    var planner = previous?.At(stock) ??
                        new CraftPlanner(stock.Stations.Select(s => s.Copy()).ToList(), stock.Bins);
                    return (Row: Evaluate(job, stock, planner, requests[i], tree, playerQueue), Planner: planner);
                }).ToList();
                var candidates = trials.Where(t => job.Location != null ? t.Row.Site == job.Location :
                    locations.Count == 1 || t.Row.Site != Bases.Nearby);
                var ranked = candidates.OrderBy(t => t.Row.Warning != null);
                var chosen = Settings.Preference == RecipePreference.Fastest
                    ? ranked.ThenBy(t => t.Row.Seconds).ThenBy(t => t.Row.Inputs).First()
                    : ranked.ThenBy(t => t.Row.Inputs).ThenBy(t => t.Row.Seconds).First();
                if (chosen.Row.Warning == null) previous = chosen.Planner;
                chosen.Row.Choices = trials.Select(t => t.Row).ToList();
                rows.Add(chosen.Row);
            }
            return rows;
        }

        static CraftRow Evaluate(CraftProposal job, BaseStock stock, CraftPlanner planner, CraftRequest request, IngredientTree tree, XUiC_CraftingQueue playerQueue)
        {
            var product = job.Recipe.GetOutputItemClass();
            var row = new CraftRow {
                Name = SupplyNames.Display(product) + (product.HasQuality ? $"  T{job.Tier}" : ""),
                Icon = product.GetIconName(), Count = job.Count
            };
            row.Proposal = job;
            row.Site = stock.Site;
            if (stock.Loading) { row.Warning = "Base chunks loading"; return row; }
            var quote = planner.Choose(request, out row.Warning);
            var option = quote?.Option ?? request.Options.FirstOrDefault();
            if (option == null) return row;
            if (quote == null && request.Error == null && playerQueue != null && HandCraft.Eligible(option.Original))
            {
                row.Warning = planner.ReservePlayer(playerQueue, option, out row.Seconds);
                row.ByHand = row.Warning == null;
            }
            if (quote == null && !row.ByHand)
            {
                row.Tree = tree?.Describe(option, planner) ?? new List<IngredientRow>();
                var steps = planner.Components(option, row.Tree, ref row.Warning, null, out var remaining);
                if (steps != null)
                {
                    planner.HoldLaterInputs(row.Tree, remaining);
                    foreach (var part in row.Tree.Where(r => r.Step != null))
                    {
                        string when = remaining.ContainsKey(part.Step.Original.itemValueType) ? "Later" : "First";
                        part.Action = $"{when}   /   Make {part.Need - part.Have:N0}";
                    }
                    row.Inputs = row.Tree.Sum(part => Math.Min(part.Have, part.Need));
                    row.Seconds = steps.Max(q => q.Finish) + option.Prepared.craftingTime * option.Crafts +
                        row.Tree.Where(r => r.Step != null && remaining.ContainsKey(r.Step.Original.itemValueType))
                            .Sum(r => r.Step.Prepared.craftingTime * (double)r.Step.Crafts);
                    row.ActualCrafts = job.Count;
                    row.Summary = remaining.Count > 0
                        ? $"Submit starts {steps.Count} ingredient jobs. Later steps queue after pickup."
                        : $"Submit queues {steps.Count} ingredient jobs first, then {row.Name} after pickup.";
                }
                return row;
            }
            foreach (var ingredient in option.Prepared.ingredients)
            {
                var item = ingredient.itemValue.ItemClass;
                row.Ingredients.Add((item.GetIconName(), SupplyNames.Display(item), (long)ingredient.count * option.Crafts));
            }
            if (row.ByHand)
            {
                row.Inputs = option.Units;
                row.ActualCrafts = option.Crafts;
                row.Summary = $"{(long)option.Crafts * option.Prepared.count:N0} items  /  Player queue  /  ~{Report.Duration(row.Seconds)}";
                row.Assignments.Add(("Player", option.Crafts));
                return row;
            }
            row.Seconds = quote.Finish;
            row.Inputs = option.Units;
            row.ActualCrafts = option.Crafts;
            row.Summary = option.Crafts != job.Count
                ? $"{job.Count:N0} requested  /  {option.Crafts:N0} crafts for {(long)option.Crafts * option.Prepared.count:N0} items"
                : $"{(long)option.Crafts * option.Prepared.count:N0} items  /  {quote.Summary}";
            row.Comparison = quote.Comparison;
            foreach (var part in quote.Parts)
                row.Assignments.Add((part.Key.Name, part.Value));
            return row;
        }
    }
}
