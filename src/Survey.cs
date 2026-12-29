using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    internal static class Survey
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

        public static List<Page> Read(World world, EntityPlayerLocal player)
        {
            var overview = new Page("Workstations");
            var storage = new Page("Storage totals");
            var boxes = new Page("By container");
            var pages = new List<Page> { overview, storage, boxes };
            var all = new List<(string name, int count)>();
            foreach (var tile in Nearby(world, player.position).OrderBy(t => t.ToWorldPos().x)
                         .ThenBy(t => t.ToWorldPos().z).ThenBy(t => t.ToWorldPos().y))
            {
                try
                {
                    if (tile is TileEntityWorkstation station)
                    {
                        if (station.IsUserAccessing())
                        {
                            overview.Lines.Add(Label(tile) + "   In use");
                            continue;
                        }
                        pages.Add(Inspect(station, player, overview));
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
                    }
                }
                catch (Exception error)
                {
                    overview.Lines.Add($"Could not read {tile.ToWorldPos()} ({error.GetType().Name})");
                    Debug.LogWarning("[Workshop] " + error);
                }
            }
            storage.Lines.AddRange(Report.Totals(all));
            return pages;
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
                float each = item.GetWeight() * (item.MeltTimePerUnit > 0 ? item.MeltTimePerUnit : 1);
                foreach (var tool in station.Tools ?? Array.Empty<ItemStack>())
                {
                    if (tool == null || tool.IsEmpty()) continue;
                    float factor = 1;
                    tool.itemValue.ModifyValue(null, null, PassiveEffects.CraftingSmeltTime,
                        ref each, ref factor, FastTags<TagGroup.Global>.Parse(item.Name), true, false);
                    each *= factor;
                }
                float current = station.GetTimerForSlot(i);
                longest = Math.Max(longest, Report.Remaining(stack.count, current > 0 ? current : each, each));
            }
            return longest;
        }

        static Page Inspect(TileEntityWorkstation station, EntityPlayerLocal player, Page overview)
        {
            var page = new Page(Label(station));
            var queue = (station.Queue ?? Array.Empty<RecipeQueueItem>())
                .Where(j => j?.Recipe != null && j.Multiplier > 0).ToList();
            double seconds = queue.Sum(j => Report.Remaining(j.Multiplier, j.CraftingTimeLeft, j.OneItemCraftTime));
            bool burns = station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel];
            double melt = MeltSeconds(station);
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
            page.Lines.Add("RECIPES    /    Ingredients not checked");
            page.Lines.AddRange(recipes.Select(recipe =>
            {
                int tool = recipe.craftingToolType;
                bool missing = tool > 0 && !tools.Any(t => t != null && !t.IsEmpty() && t.itemValue.type == tool);
                return Report.RecipeLine(recipe.GetOutputItemClass().GetLocalizedItemName(),
                    recipe.IsUnlocked(player), missing ? ItemClass.GetForId(tool)?.GetLocalizedItemName() : null);
            }).OrderBy(s => s));
            return page;
        }
    }
}
