using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal enum RecipePreference { Selected, FewestIngredients, Fastest }

    internal sealed class RecipeOption
    {
        public readonly Recipe Original, Prepared;
        public readonly int Crafts;
        public readonly long Units;

        public RecipeOption(Recipe original, Recipe prepared, int crafts)
        {
            Original = original;
            Prepared = prepared;
            Crafts = crafts;
            Units = prepared.ingredients.Sum(i => (long)i.count) * crafts;
        }
    }

    internal sealed class CraftRequest
    {
        public readonly List<RecipeOption> Options = new List<RecipeOption>();
        public string Error;

        static string Restriction(Recipe recipe, EntityPlayerLocal player, int tier)
        {
            if (recipe.IsScrap || recipe.isQuest || recipe.isChallenge || recipe.wildcardCampfireCategory ||
                recipe.wildcardForgeCategory || recipe.ingredients == null || recipe.ingredients.Any(i => i.itemValue.HasQuality))
                return "Requires manual crafting";
            if (!recipe.IsUnlocked(player)) return "Recipe locked";
            if (recipe.GetOutputItemClass().HasQuality && (tier < 1 || tier > recipe.GetCraftingTier(player)))
                return "Tier unavailable";
            return null;
        }

        public static CraftRequest Read(Recipe selected, EntityPlayerLocal player, int count, int tier)
        {
            var request = new CraftRequest { Error = Restriction(selected, player, tier) };
            if (request.Error != null) return request;
            var prepared = Survey.Prepare(selected, player, tier);
            if (!Valid(prepared)) { request.Error = "Check recipe costs"; return request; }
            request.Options.Add(new RecipeOption(selected, prepared, count));
            if (Settings.Preference == RecipePreference.Selected) return request;
            foreach (var other in CraftingManager.GetAllRecipes())
            {
                if (other == null || ReferenceEquals(other, selected) || other.itemValueType != selected.itemValueType ||
                    Restriction(other, player, tier) != null) continue;
                request.AddAlternative(other, Survey.Prepare(other, player, tier));
            }
            return request;
        }

        static bool Valid(Recipe recipe) => recipe != null && recipe.ingredients.Count > 0 &&
            recipe.count > 0 && recipe.craftingTime >= 0;

        public void AddAlternative(Recipe original, Recipe prepared)
        {
            var selected = Options[0];
            if (!Valid(prepared) || prepared.itemValueType != selected.Prepared.itemValueType ||
                prepared.craftingTier != selected.Prepared.craftingTier) return;
            long output = (long)selected.Crafts * selected.Prepared.count;
            if (output % prepared.count != 0 || output / prepared.count > short.MaxValue) return;
            Options.Add(new RecipeOption(original, prepared, (int)(output / prepared.count)));
        }

        public static HashSet<string> IngredientsFor(IEnumerable<RecipeOption> options) =>
            new HashSet<string>(options.Where(o => !o.Original.materialBasedRecipe)
                .SelectMany(o => o.Prepared.ingredients).Select(i => i.itemValue.ItemClass.GetItemName()));
    }

    internal sealed class CraftQuote
    {
        public RecipeOption Option;
        public Dictionary<CraftStation, int> Parts;
        public Survey.ForgeTransfer Transfer;
        public double Finish;
        public string Comparison;

        public string Summary => $"{Option.Units:N0} inputs  /  ~{Report.Duration(Finish)}";
    }

    // Each alternative starts from identical stock, station queues and planned withdrawals.
    internal sealed class CraftPlanner
    {
        readonly List<CraftStation> stations;
        readonly Dictionary<(TileEntityWorkstation, int), int> spent = new Dictionary<(TileEntityWorkstation, int), int>();
        readonly Dictionary<TileEntityWorkstation, List<RecipeQueueItem>> queued =
            new Dictionary<TileEntityWorkstation, List<RecipeQueueItem>>();
        Survey.ForgeTransfer reserved;

        public CraftPlanner(List<CraftStation> stations, Dictionary<string, List<Survey.Source>> bins)
        {
            this.stations = stations;
            reserved = new Survey.ForgeTransfer(bins);
        }

        string Evaluate(RecipeOption option, out CraftQuote quote)
        {
            quote = null;
            var recipe = option.Prepared;
            int Capacity(CraftStation s)
            {
                queued.TryGetValue(s.Tile, out var extra);
                int room = Survey.OutputCapacity(s.Tile, recipe, recipe.count, extra);
                if (!option.Original.materialBasedRecipe) return room;
                return Math.Min(room, Survey.SmeltedCapacity(s.Tile, recipe, type =>
                    spent.TryGetValue((s.Tile, type), out int used) ? used : 0));
            }
            var trial = stations.Select(s => s.Copy()).ToList();
            var parts = CraftPlan.Split(trial, option.Original, option.Crafts, recipe.craftingTime, Capacity);
            if (parts.Count == 0) return "Check station, tools, queue, output or smelted units";
            var transfer = reserved.Copy();
            if (!option.Original.materialBasedRecipe)
                foreach (var item in recipe.ingredients)
                {
                    if ((long)item.count * option.Crafts > int.MaxValue || !transfer.Take(item, option.Crafts))
                        return "Short of " + item.itemValue.ItemClass.GetLocalizedItemName();
                }
            foreach (var station in parts.Keys)
            {
                if (station.Tile.IsUserAccessing()) return "Station in use";
                if (!Survey.ReserveFuel(station, transfer)) return "Check fuel supply and fuel slots";
            }
            quote = new CraftQuote { Option = option, Parts = parts, Transfer = transfer,
                Finish = parts.Keys.Max(s => s.Seconds) };
            return null;
        }

        public CraftQuote Choose(CraftRequest request, out string error)
        {
            error = request.Error;
            var available = new List<CraftQuote>();
            foreach (var option in request.Options)
            {
                var reason = Evaluate(option, out var quote);
                if (reason == null) available.Add(quote);
                else error ??= reason;
            }
            if (available.Count == 0) return null;
            error = null;
            var ranked = Settings.Preference == RecipePreference.Fastest
                ? available.OrderBy(q => q.Finish).ThenBy(q => q.Option.Units)
                : available.OrderBy(q => q.Option.Units).ThenBy(q => q.Finish);
            var top = ranked.Take(2).ToArray();
            var winner = top[0];
            var second = top.ElementAtOrDefault(1);
            if (second != null)
            {
                string Station(CraftQuote q) => q.Parts.Keys.First().Name.Split('(')[0].Trim();
                winner.Comparison = $"Chosen   {Station(winner)}  /  {winner.Summary}       Next   {Station(second)}  /  {second.Summary}";
            }
            else if (request.Options.Count > 1) winner.Comparison = "Only one recipe can run with the available stock and stations.";
            reserved = winner.Transfer;
            foreach (var part in winner.Parts)
            {
                var tile = part.Key.Tile;
                var station = stations.First(s => s.Tile == tile);
                station.Seconds = part.Key.Seconds;
                station.FreeSlots = part.Key.FreeSlots;
                if (!queued.TryGetValue(tile, out var entries)) queued[tile] = entries = new List<RecipeQueueItem>();
                entries.Add(new RecipeQueueItem { Recipe = winner.Option.Prepared, Multiplier = (short)part.Value });
                if (!winner.Option.Original.materialBasedRecipe) continue;
                foreach (var item in winner.Option.Prepared.ingredients)
                {
                    var key = (tile, item.itemValue.type);
                    spent.TryGetValue(key, out int previous);
                    spent[key] = previous + item.count * part.Value;
                }
            }
            return winner;
        }
    }
}
