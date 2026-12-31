using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WorkshopGuide
{
    internal sealed partial class InventorySurvey
    {
        internal InventorySurvey(StorageGrid bag, params StorageGrid[] boxes)
        {
            Bag = bag;
            Boxes.AddRange(boxes);
        }
    }

    public sealed partial class Diagnostics
    {
        static ItemStack Stack(string name, int count)
        {
            var value = ItemClass.GetItem(name, false);
            if (value.type == 0) throw new InvalidOperationException("Missing example item " + name);
            return new ItemStack(value, count);
        }

        static ItemStackGrid Slots(params ItemStack[] stacks)
        {
            var grid = new ItemStackGrid { items = stacks };
            grid.SetSlotLocks(new PackedBoolArray(stacks.Length));
            return grid;
        }

        internal static List<IngredientRow> Requirements()
        {
            IngredientRow Row(string name, int depth, int have, int need, string action, bool blocked = false)
            {
                var item = ItemClass.GetItemClass(name, false);
                return new IngredientRow { Name = SupplyNames.Display(item), Icon = item.GetIconName(),
                    Have = have, Need = need, Depth = depth, Action = action, Blocked = blocked };
            }
            return new List<IngredientRow> {
                Row("resourceForgedIron", 0, 44, 20, "In stock"),
                Row("resourceDuctTape", 0, 2, 20, "Make 18"),
                Row("resourceGlue", 1, 6, 18, "Make 12"),
                Row("resourceBone", 2, 72, 48, "In stock"),
                Row("drinkJarBoiledWater", 2, 8, 12, "Short 4", true),
                Row("resourceCloth", 1, 150, 126, "In stock")
            };
        }

        internal static InventorySurvey ExampleBoxes()
        {
            var bag = Slots(Stack("ammo762mmBulletBall", 150), Stack("foodVegetableStew", 5),
                Stack("medicalFirstAidBandage", 8), Stack("resourceForgedIron", 40),
                Stack("resourceLockPick", 12), Stack("resourceWood", 300));
            bag.SetLocked(0, true);
            return new InventorySurvey(new StorageGrid(bag, "Backpack"),
                new StorageGrid(Slots(ItemStack.Empty), "Medical (104, 63, 52)",
                    homes: new Dictionary<string, Home> { ["medicalFirstAidBandage"] = new Home { Pinned = true } }),
                new StorageGrid(Slots(Stack("resourceWood", 200), ItemStack.Empty), "Materials (105, 63, 52)",
                    stashCategory: name => name == "resourceForgedIron" ? "Resources" : null),
                new StorageGrid(Slots(Stack("resourceLockPick", 2), ItemStack.Empty), "Tools (106, 63, 52)"));
        }

        internal static Diagnostics Example(int tab, XUi xui, string directory)
        {
            var demo = new Diagnostics { ui = xui, navigation = new Navigation(), history = new CraftHistory(),
                jobs = new List<CraftRow>(), inventorySite = Bases.Selected };
            var kit = ItemClass.GetItemClass("resourceRepairKit", false);
            demo.jobs.Add(new CraftRow { Site = Bases.Selected, Proposal = new CraftProposal { Location = Bases.Selected },
                Name = SupplyNames.Display(kit), Icon = kit.GetIconName(), Count = 20, Tree = Requirements(),
                Warning = "Short of Water   /   Have 8, need 12" });
            demo.selected = 0;
            demo.quantity = "20";
            var target = new Loadout { Name = "Hunting", Keep = { ["foodVegetableStew"] = 5, ["medicalFirstAidBandage"] = 5 } };
            demo.loadouts = new Loadouts { Active = target };
            demo.inventory = ExampleBoxes();
            demo.readiness = new LoadoutReadiness(target, demo.inventory.Bag.Before, Array.Empty<ItemStack>(), ItemLabel);
            demo.history.Jobs.Add(new SubmittedJob(1, new Recipe { itemValueType = Stack("resourceForgedIron", 1).itemValue.type,
                count = 1, craftingTime = 1 }, new Dictionary<CraftStation, int>(), 12) { Site = Bases.Selected });
            demo.stationRows = Enumerable.Range(0, 6).Select(n => new StationRow { Working = n < 2 }).ToList();
            if (tab == WorkshopTabs.Inventory)
            {
                demo.inventoryNeedsScan = false;
                demo.inventoryOptions = new InventoryOptions { Remote = false, Mode = StashMode.Expand };
                demo.categories = new ItemCategories(directory);
                demo.filter = new CategoryFilter(demo.categories, ItemCategories.All);
                demo.transfer = demo.inventory.Plan(null, false, StashMode.Expand, target, demo.filter);
                demo.SortTransfers();
            }
            return demo;
        }

        internal void Paint(int tab)
        {
            DrawFrame(tab, 0, 6, "Revision 1");
            if (inventoryWarning) throw new InvalidOperationException(inventoryMessage);
            if (tab != WorkshopTabs.Craft) return;
            // The normal host owns this control. No submit action exists in the guide.
            float scale = WorkshopLayout.Scale(Screen.width, Screen.height);
            GUI.Button(new Rect(Screen.width / 2f + 256 * scale, Screen.height / 2f - 258 * scale,
                186 * scale, 40 * scale), "Submit plan",
                new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(19 * scale), fontStyle = FontStyle.Bold });
        }
    }
}
