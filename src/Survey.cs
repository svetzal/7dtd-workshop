using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    internal static partial class Survey
    {
        static IEnumerable<TileEntity> Nearby(World world, Vector3 origin)
        {
            int x = Mathf.FloorToInt(origin.x);
            int z = Mathf.FloorToInt(origin.z);
            for (int cx = (x - Report.Radius) >> 4; cx <= (x + Report.Radius) >> 4; cx++)
            for (int cz = (z - Report.Radius) >> 4; cz <= (z + Report.Radius) >> 4; cz++)
            {
                if (!(world.GetChunkSync(cx, cz) is Chunk chunk)) continue;
                foreach (var tile in chunk.GetTileEntities().list)
                {
                    if (!(tile is TileEntityComposite || tile is TileEntityWorkstation)) continue;
                    var p = tile.ToWorldPos();
                    if (Report.InRange(p.x + .5f - origin.x, p.y + .5f - origin.y, p.z + .5f - origin.z))
                        yield return tile;
                }
            }
        }

        static IEnumerable<TileEntity> InOrder(World world, EntityPlayerLocal player) =>
            Nearby(world, WorkshopBase.Origin(world, player.position)).OrderBy(t => t.ToWorldPos().x)
                .ThenBy(t => t.ToWorldPos().z).ThenBy(t => t.ToWorldPos().y);

        static IEnumerable<(string name, int count)> Items(IEnumerable<ItemStack> slots)
        {
            if (slots == null) yield break;
            foreach (var slot in slots)
                if (slot != null && !slot.IsEmpty())
                    yield return (slot.itemValue.ItemClass.GetLocalizedItemName(), slot.count);
        }

        static string Label(TileEntity tile)
        {
            var p = tile.ToWorldPos();
            return $"{tile.blockValue.Block.GetLocalizedBlockName()}   ({p.x}, {p.y}, {p.z})";
        }

        public static List<Page> Read(World world, EntityPlayerLocal player, int reservePercent)
        {
            var overview = new Page("Workstations");
            var storage = new Page("Storage totals");
            var boxes = new Page("By container");
            var pages = new List<Page> { overview, storage, boxes };
            var forges = new List<Forge>();
            var stations = new List<CraftStation>();
            var stock = SmallBatches.Materials.ToDictionary(m => m, m => 0L);
            long availableWood = 0, availableCoal = 0;
            var all = new List<(string name, int count)>();
            foreach (var tile in InOrder(world, player))
            {
                try
                {
                    if (tile is TileEntityWorkstation station)
                    {
                        if (station.IsUserAccessing())
                        {
                            if (IsForge(station)) forges.Add(new Forge { Name = Label(tile), Unavailable = "In use" });
                            overview.Lines.Add(Label(tile) + "   In use");
                            continue;
                        }
                        pages.Add(Inspect(station, player, overview, forges, stations));
                    }
                    else if (tile is TileEntityComposite box &&
                             Report.CanInspect(box.PlayerPlaced, box.LocalPlayerIsOwner, box.IsUserAccessing()))
                    {
                        var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                        if (grid == null) continue;
                        var name = box.GetFeature<TEFeatureSignable>()?.GetAuthoredText()?.Text;
                        var items = Items(grid.items).ToList();
                        boxes.Lines.Add($"{name}   {Label(box)}".Trim());
                        boxes.Lines.AddRange(Report.Totals(items).DefaultIfEmpty("Empty").Select(s => "     " + s));
                        all.AddRange(items);
                        foreach (var source in Supplies(box, grid, reservePercent))
                        {
                            string item = grid[source.Index].itemValue.ItemClass.GetItemName();
                            if (item == "resourceWood") availableWood += source.Available;
                            else if (item == "resourceCoal") availableCoal += source.Available;
                            else if (RawItems.TryGetValue(item, out var material))
                                stock[material] += source.Available;
                        }
                    }
                }
                catch (Exception error)
                {
                    overview.Lines.Add($"Could not read {tile.ToWorldPos()} ({error.GetType().Name})");
                    Debug.LogWarning("[Workshop] " + error);
                }
            }
            storage.Lines.AddRange(Report.Totals(all));
            int wood = ItemClass.GetFuelValue(ItemClass.GetItem("resourceWood", false));
            int coal = ItemClass.GetFuelValue(ItemClass.GetItem("resourceCoal", false));
            pages.Insert(1, SmallBatches.Preview(forges, stock, wood, coal, availableWood, availableCoal));
            pages.Add(CraftPlan.Preview(stations, player));
            return pages;
        }

        static readonly Dictionary<string, MaterialKind> RawItems = new Dictionary<string, MaterialKind>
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

        static Page Inspect(TileEntityWorkstation station, EntityPlayerLocal player, Page overview, List<Forge> forges, List<CraftStation> stations)
        {
            var page = new Page(Label(station));
            var queue = (station.Queue ?? Array.Empty<RecipeQueueItem>())
                .Where(j => j?.Recipe != null && j.Multiplier > 0).ToList();
            double seconds = QueueSeconds(queue);
            bool burns = station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel];
            double melt = MeltSeconds(station);
            if (IsForge(station)) forges.Add(ReadForge(station, seconds, melt));
            string fuel = Report.Fuel(burns, station.IsBurning, burns ? station.BurnTotalTimeLeft : 0,
                seconds, melt, burns ? ItemClass.GetFuelValue(ItemClass.GetItem("resourceWood", false)) : 0);
            var recipes = XUiM_Recipes.FilterRecipesByWorkstation(station.blockValue.Block.GetBlockName(),
                XUiM_Recipes.GetRecipes());
            var tools = station.Tools ?? Array.Empty<ItemStack>();
            string status = $"{fuel}    Queue {Report.Duration(seconds)}";
            if (melt > 0) status += $"    Melt ~{Report.Duration(melt)}";
            status += $"    {recipes.Count} recipes";
            overview.Lines.Add(page.Title);
            overview.Lines.Add("     " + status);
            page.Lines.Add(status);
            foreach (var job in queue)
                page.Lines.Add($"Queued   {job.Recipe.GetOutputItemClass().GetLocalizedItemName()} x{job.Multiplier}");
            void Show(string group, ItemStack[] slots)
            {
                foreach (var line in Report.Totals(Items(slots))) page.Lines.Add(group + "    " + line);
            }
            if (burns) Show("Fuel", station.Fuel);
            Show("Tool", tools);
            Show("Input", station.Input);
            Show("Output", station.Output);
            if (station.IsPlayerPlaced && !(burns && station.IsBesideWater))
                stations.Add(Candidate(station, recipes, tools));
            page.Lines.Add("RECIPES    /    Ingredients not checked");
            page.Lines.AddRange(recipes.Select(recipe =>
            {
                int tool = recipe.craftingToolType;
                bool missing = !HasTool(tools, recipe);
                return Report.RecipeLine(recipe.GetOutputItemClass().GetLocalizedItemName(),
                    recipe.IsUnlocked(player), missing ? ItemClass.GetForId(tool)?.GetLocalizedItemName() : null);
            }).OrderBy(s => s));
            return page;
        }
    }
}
