using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    internal static partial class Survey
    {
        static IEnumerable<TileEntity> Nearby(World world, Vector3 origin, int radius)
        {
            int x = Mathf.FloorToInt(origin.x);
            int z = Mathf.FloorToInt(origin.z);
            for (int cx = (x - radius) >> 4; cx <= (x + radius) >> 4; cx++)
            for (int cz = (z - radius) >> 4; cz <= (z + radius) >> 4; cz++)
            {
                if (!(world.GetChunkSync(cx, cz) is Chunk chunk) ||
                    chunk.InProgressUnloading || chunk.InProgressRegeneration) continue;
                foreach (var tile in chunk.GetTileEntities().list)
                {
                    if (!(tile is TileEntityComposite || tile is TileEntityWorkstation || tile is TileEntityCollector)) continue;
                    var p = tile.ToWorldPos();
                    if (Report.InRange(p.x + .5f - origin.x, p.y + .5f - origin.y, p.z + .5f - origin.z, radius))
                        yield return tile;
                }
            }
        }

        internal static IEnumerable<TileEntity> InOrder(World world, EntityPlayerLocal player, WorkshopBase site) =>
            Nearby(world, site.Origin(player.position), site.Radius).OrderBy(t => t.ToWorldPos().x)
                .ThenBy(t => t.ToWorldPos().z).ThenBy(t => t.ToWorldPos().y);

        static string Label(TileEntity tile)
        {
            var p = tile.ToWorldPos();
            return $"{tile.blockValue.Block.GetLocalizedBlockName()}   ({p.x}, {p.y}, {p.z})";
        }

        public static (List<CraftRow> Jobs, ForgeBoard Forges, int Skipped) Read(World world, EntityPlayerLocal player, bool includeCraftPlan)
        {
            var requests = includeCraftPlan ? XUiC_WorkshopPlan.Jobs
                .Select(job => CraftRequest.Read(job.Recipe, player, job.Count, job.Tier)).ToList() : new List<CraftRequest>();
            var options = requests.SelectMany(r => r.Options).ToList();
            var requested = options.Select(o => o.Original).Distinct().ToList();
            IngredientTree tree = null;
            if (requested.Count > 0)
                tree = new IngredientTree(requested, CraftingManager.GetAllRecipes(),
                    r => Prepare(r, player, 1), r => CraftRequest.Restriction(r, player, 1));
            var names = new HashSet<string>(requested.Where(r => !r.materialBasedRecipe)
                .SelectMany(r => r.ingredients).Select(i => i.itemValue.ItemClass.GetItemName()));
            var snapshots = new List<BaseStock>();
            int skipped = 0;
            ForgeBoard board = null;
            foreach (var site in Bases.Locations)
            {
                bool preview = requests.Count > 0;
                if (!preview && site != Bases.Selected) continue;
                var snapshot = new BaseStock(site) { Loading = !site.Ready(world) };
                if (preview) snapshots.Add(snapshot);
                var current = ReadSite(world, player, requested, names, snapshot, ref skipped);
                if (preview) CraftHistory.For(world).Protect(site, snapshot.Bins);
                if (site == Bases.Selected) board = current;
            }
            return (includeCraftPlan ? CraftPlan.Preview(snapshots, requests, tree,
                requests.Count == 0 ? null : HandCraft.Queue(LocalPlayerUI.GetUIForPlayer(player).xui)) : null, board, skipped);
        }

        static ForgeBoard ReadSite(World world, EntityPlayerLocal player, List<Recipe> requested,
            HashSet<string> names, BaseStock snapshot, ref int skipped)
        {
            var site = snapshot.Site;
            var bins = snapshot.Bins;
            var forges = new List<Forge>();
            var stations = snapshot.Stations;
            var stock = new ForgeStock();
            long availableWood = 0, availableCoal = 0;
            bool showForges = site == Bases.Selected;
            var tiles = snapshot.Loading ? Enumerable.Empty<TileEntity>() : InOrder(world, player, site);
            foreach (var tile in tiles)
            {
                try
                {
                    if (tile is TileEntityWorkstation station)
                    {
                        if (station.IsUserAccessing())
                        {
                            if (showForges && IsForge(station)) forges.Add(new Forge { Name = Label(tile), Unavailable = "In use" });
                            continue;
                        }
                        if (showForges && IsForge(station))
                        {
                            var queue = (station.Queue ?? Array.Empty<RecipeQueueItem>())
                                .Where(j => j?.Recipe != null && j.Multiplier > 0);
                            forges.Add(ReadForge(station, QueueSeconds(queue), MeltSeconds(station)));
                        }
                        if (requested.Count == 0 || !station.IsPlayerPlaced ||
                            (station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] && station.IsBesideWater))
                            continue;
                        var matches = XUiM_Recipes.FilterRecipesByWorkstation(
                            station.blockValue.Block.GetBlockName(), requested);
                        if (matches.Count > 0)
                            stations.Add(Candidate(station, matches, station.Tools ?? Array.Empty<ItemStack>()));
                    }
                    else if (tile is TileEntityComposite box &&
                             Report.CanInspect(box.PlayerPlaced, box.LocalPlayerIsOwner, box.IsUserAccessing()))
                    {
                        var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                        if (grid == null) continue;
                        if (requested.Count > 0) AddSupplies(bins, CraftSupplies(box, grid, names));
                        if (!showForges) continue;
                        foreach (var source in Supplies(box, grid, site.Reserve, stock))
                        {
                            string item = grid[source.Index].itemValue.ItemClass.GetItemName();
                            if (item == "resourceWood") availableWood += source.Available;
                            else if (item == "resourceCoal") availableCoal += source.Available;
                        }
                    }
                }
                catch (Exception error)
                {
                    skipped++;
                    Debug.LogWarning("[Workshop] " + error);
                }
            }
            if (!snapshot.Loading && names.Count > 0 && player.bag?.ItemGrid is ItemStackGrid backpack)
                IncludeBackpack(bins, backpack, names);
            if (!showForges) return null;
            int wood = ItemClass.GetFuelValue(ItemClass.GetItem("resourceWood", false));
            int coal = ItemClass.GetFuelValue(ItemClass.GetItem("resourceCoal", false));
            return SmallBatches.Preview(forges, stock, wood, coal, availableWood, availableCoal);
        }

        internal static string MaterialIcon(MaterialKind kind) =>
            ItemClass.GetItem(ItemNames[kind], false).ItemClass.GetIconName();

        internal static readonly Dictionary<string, MaterialKind> RawItems = new Dictionary<string, MaterialKind>
        {
            ["resourceScrapIron"] = MaterialKind.Iron,
            ["resourceClayLump"] = MaterialKind.Clay,
            ["resourceScrapBrass"] = MaterialKind.Brass,
            ["resourceScrapLead"] = MaterialKind.Lead,
            ["resourceCrushedSand"] = MaterialKind.Sand,
            ["resourceRockSmall"] = MaterialKind.Stone
        };

        static readonly Dictionary<MaterialKind, string> ItemNames = RawItems.ToDictionary(x => x.Value, x => x.Key);

        static bool IsForge(TileEntityWorkstation station) =>
            station.isModuleUsed[(int)TileEntityWorkstation.Module.Material_Input];

        static float MeltTime(TileEntityWorkstation station, ItemClass item)
        {
            float each = item.GetWeight() * (item.MeltTimePerUnit > 0 ? item.MeltTimePerUnit : 1);
            foreach (var tool in station.Tools ?? Array.Empty<ItemStack>())
            {
                if (tool == null || tool.IsEmpty()) continue;
                float factor = 1;
                tool.itemValue.ModifyValue(null, null, PassiveEffects.CraftingSmeltTime,
                    ref each, ref factor, FastTags<TagGroup.Global>.Parse(item.Name), true, false);
                each *= factor;
            }
            return each;
        }

        static Forge ReadForge(TileEntityWorkstation station, double queue, double melt)
        {
            var forge = new Forge { Name = Label(station), Queue = queue, Melt = melt, Fuel = station.BurnTotalTimeLeft };
            if (XUiM_Recipes.DisableSmelter || !station.IsPlayerPlaced || station.IsBesideWater)
            {
                forge.Unavailable = XUiM_Recipes.DisableSmelter ? "Smelting disabled" :
                    !station.IsPlayerPlaced ? "Not player placed" : "Near water";
                return forge;
            }
            var input = station.Input;
            // Igniting the forge would also melt any gear left in the other slot.
            if (input.Take(station.InputSlotCount).Any(s => s != null && !s.IsEmpty() &&
                !RawItems.ContainsKey(s.itemValue.ItemClass.GetItemName())))
            {
                forge.Unavailable = "Other input - manual smelting";
                return forge;
            }
            // The vanilla panel exposes two slots even though the game reserves three.
            var visible = input.Take(2).ToArray();
            for (int i = 0; i < visible.Length; i++)
            {
                var slot = visible[i];
                if (slot == null || slot.IsEmpty()) continue;
                forge.Icons[i] = slot.itemValue.ItemClass.GetIconName();
                forge.Slots[i] = $"{slot.itemValue.ItemClass.GetLocalizedItemName()} x{slot.count}";
            }
            Feed Read(string category, string raw)
            {
                var item = ItemClass.GetItem(raw, false).ItemClass;
                var unit = ItemClass.GetItem("unit_" + category, false).ItemClass;
                var feed = new Feed { SecondsEach = MeltTime(station, item) };
                int index = Array.FindIndex(station.MaterialNames, m => string.Equals(m, category, StringComparison.OrdinalIgnoreCase));
                if (index < 0) return feed;
                int slots = input.Length - station.MaterialNames.Length;
                int units = input[slots + index]?.count ?? 0;
                for (int i = 0; i < slots; i++)
                {
                    var stack = input[i];
                    if (stack == null || stack.IsEmpty()) continue;
                    var source = stack.itemValue.ItemClass;
                    if (string.Equals(source.MadeOfMaterial?.ForgeCategory, category, StringComparison.OrdinalIgnoreCase))
                        units += source.GetWeight() * stack.count;
                    if (i >= visible.Length || source != item) continue;
                    feed.Loaded += stack.count;
                }
                feed.Committed = units;
                feed.Room = ForgePlan.RawCapacity(unit.MaxCount, units, item.GetWeight());
                return feed;
            }
            foreach (var raw in RawItems)
            {
                string category = raw.Value == MaterialKind.Sand ? "glass" : raw.Value.ToString().ToLowerInvariant();
                forge.Feeds[raw.Value] = Read(category, raw.Key);
            }
            return forge;
        }

        // Only the first slots are raw inputs. The rest hold the forge's smelted balances.
        static double MeltSeconds(TileEntityWorkstation station)
        {
            if (!station.isModuleUsed[(int)TileEntityWorkstation.Module.Material_Input] ||
                XUiM_Recipes.DisableSmelter || station.Input == null) return 0;
            double longest = 0;
            for (int i = 0; i < Math.Min(station.InputSlotCount, station.Input.Length); i++)
            {
                var stack = station.Input[i];
                if (stack == null || stack.IsEmpty()) continue;
                var item = stack.itemValue.ItemClass;
                float each = MeltTime(station, item);
                float current = station.GetTimerForSlot(i);
                longest = Math.Max(longest, Report.Remaining(stack.count, current > 0 ? current : each, each));
            }
            return longest;
        }

        static double QueueSeconds(IEnumerable<RecipeQueueItem> queue) =>
            queue.Sum(j => Report.Remaining(j.Multiplier, j.CraftingTimeLeft, j.OneItemCraftTime));

        static bool HasTool(ItemStack[] tools, Recipe recipe) => recipe.craftingToolType <= 0 ||
            tools.Any(t => t != null && !t.IsEmpty() && t.itemValue.type == recipe.craftingToolType);

        static CraftStation Candidate(TileEntityWorkstation station, List<Recipe> recipes, ItemStack[] tools)
        {
            var queue = station.Queue ?? Array.Empty<RecipeQueueItem>();
            return new CraftStation {
                Tile = station, Name = Label(station),
                Seconds = QueueSeconds(queue.Where(j => j?.Recipe != null && j.Multiplier > 0)),
                FreeSlots = queue.Count(j => j == null || (j.Multiplier <= 0 && j.Recipe == null)),
                Accepts = recipe => HasTool(tools, recipe) && recipes.Any(r => ReferenceEquals(r, recipe))
            };
        }
    }
}
