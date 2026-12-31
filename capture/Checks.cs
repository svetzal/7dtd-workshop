using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Reflection;

namespace WorkshopGuide
{
    public sealed partial class Diagnostics
    {
        static void Main()
        {
            var crosshair = new CaptureCrosshair();
            var hud = (NGuiWdwInGameHUD)FormatterServices.GetUninitializedObject(typeof(NGuiWdwInGameHUD));
            foreach (bool initial in new[] { true, false })
            {
                hud.showCrosshair = initial;
                crosshair.Hide(hud);
                if (hud.showCrosshair) throw new Exception("Crosshair visible during capture");
                crosshair.Restore();
                if (hud.showCrosshair != initial) throw new Exception("Capture changed crosshair visibility");
            }
            var world = (World)FormatterServices.GetUninitializedObject(typeof(World));
            Bases.Open(".", world, 15);
            if (Bases.Selected.Name != "Home" || Bases.Selected.Radius != 15 ||
                Bases.Selected.Reserve != 25 || !Bases.Selected.ShutDownIdle)
                throw new Exception("Capture needs the packaged Home base with idle shutdown enabled");
            foreach (var (width, height) in new[] { (1280, 800), (1920, 1080), (3456, 2234), (1024, 640) })
            {
                var crop = GuideCamera.Bounds(width, height);
                float scale = WorkshopLayout.Scale(width, height);
                if (crop.x < 0 || crop.y < 0 || crop.xMax > width || crop.yMax > height ||
                    Math.Abs(crop.width - 940 * scale) > 2 || Math.Abs(crop.height - 644 * scale) > 2 ||
                    Math.Abs(crop.yMax - height / 2f - 337 * scale) > 1)
                    throw new Exception("Crop cut off navigation or included the HUD");
            }
            var registry = (Dictionary<string, ItemClass>)typeof(ItemClass).GetField("nameToItem",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null);
            ItemClass.MaxStackSizeModifier = 1;
            string[] names = { "", "resourceRepairKit", "resourceForgedIron", "resourceDuctTape", "resourceGlue",
                "resourceBone", "drinkJarBoiledWater", "resourceCloth", "ammo762mmBulletBall", "foodVegetableStew",
                "medicalFirstAidBandage", "resourceLockPick", "resourceWood" };
            ItemClass.list = new ItemClass[names.Length];
            for (int i = 1; i < names.Length; i++)
            {
                var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
                item.pName = item.localizedName = names[i];
                typeof(XMLData.Item.ItemData).GetField("pId", BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic).SetValue(item, i);
                item.Stacknumber = new DataItem<int>(6000);
                ItemClass.list[i] = registry[names[i]] = item;
            }
            var home = Example((WorkshopTabs.Home, "home"), null, ".");
            if (home.history.ActiveOrders != 1 || !home.readiness.Ready || home.stationRows.Count(s => s.Working) != 2)
                throw new Exception("Home needs ready supplies and active work");
            var row = Example((WorkshopTabs.Craft, "plan"), null, ".").jobs.Single();
            var water = row.Tree.Single(r => r.Blocked);
            if (water.Depth != 2 || water.Need - water.Have != 4 || row.Warning == null)
                throw new Exception("Missing nested water shortage");
            var stash = home.inventory.Plan(null, false, StashMode.Expand, home.loadouts.Active, null);
            if (stash.Lines.Count != 6 || stash.Total != 355 || stash.Lines[0].Note != "Locked slot" ||
                stash.Lines[1].Note != "Carry for Hunting" || !stash.Lines[2].Routes.Single().Contains("Pinned") ||
                !stash.Lines[3].Routes.Single().Contains("Category"))
                throw new Exception("Missing stash examples");
            if (Bases.Locations.Count != 4) throw new Exception("Missing named bases");
            foreach (var scene in GuideCamera.scenes)
            {
                Console.WriteLine("Checking " + scene.Name);
                var view = Example(scene, null, ".");
                if (scene.Tab == WorkshopTabs.Inventory && (view.inventoryNeedsScan || view.InventoryCount == 0))
                    throw new Exception("Empty or live inventory");
                bool valid = scene.Name switch {
                    "plan-ready" => view.jobs.Single().Warning == null && view.jobs.Single().Tree.All(r => !r.Blocked),
                    "progress" => view.history.Jobs.Single().Branches[1].Waiting &&
                        view.history.Jobs.Single().Branches[2].Jobs.Single().Done == 8,
                    "forges" => view.board.Stock.Auto[MaterialKind.Iron] == 900 &&
                        view.board.Rows.Any(r => r.Proposed.Any(m => m.HasValue)),
                    "expedition" => !view.readiness.Ready && view.history.Expedition.Status.Contains("5m"),
                    "prepare" => view.exchange.Changes == 2 && view.exchange.Blocker == null &&
                        view.readiness.Gaps.Count == 1 && view.exchange.Preview.Count == 5,
                    "vehicle-stash" => view.transfer.CombinedVehicle == "Minibike #42" && view.transfer.Total == 100 &&
                        view.transfer.Lines.Single(line => line.FromVehicle).Moved == 70,
                    "restock" => view.transfer.Total == 22,
                    "boxes" => !view.boxDetail && view.InventoryCount == 3 && view.boxChoices[0].Label == "Armoury",
                    "storage" => view.homeItems.Count(r => r.Status == "In storage") == 3 &&
                        view.homeItems.Single(r => r.Name == "resourceGlue").Status == "Pinned to Materials",
                    "stash-rules" => view.categories.RoutesTo(view.boxChoices[view.boxIndex].Key, "Ammunition"),
                    "loadouts" => view.supplies.Count == 4,
                    "toolbelt" => view.loadouts.Active.Belt[0].Quality == 4 && view.loadouts.Active.Upgrades,
                    "find" => view.matches.Count == 3 && view.matches.All(r => r.Total == 34) &&
                        float.IsPositiveInfinity(view.nextStockScan),
                    "organize" => view.organization.Moves.Count >= 2,
                    "workstations" => view.navigation.Stations && view.stationRows.Any(r => r.Activity == "Idle"),
                    "settings-crafting" => view.navigation.Settings == SettingsPage.Crafting,
                    "settings-inventory" => view.navigation.Settings == SettingsPage.Inventory && view.inventoryOptions.Days == 7,
                    "settings-shortcuts" => view.navigation.Settings == SettingsPage.Shortcuts,
                    _ => true
                };
                if (!valid) throw new Exception("Invalid example " + scene.Name);
            }
            Console.WriteLine("Sample panels and four capture sizes passed.");
        }
    }
}
