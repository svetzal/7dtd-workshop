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
                "medicalFirstAidBandage", "resourceLockPick", "resourceWood", "smallEngine", "gunRifleT1HuntingRifle",
                "resourceConcreteMix", "resourceCobblestones", "ammoJunkTurretRegular", "meleeToolPickT3Auger", "drinkJarEmpty", "drinkJarRiverWater" };
            ItemClass.list = new ItemClass[names.Length];
            for (int i = 1; i < names.Length; i++)
            {
                var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
                item.pName = item.localizedName = names[i];
                typeof(XMLData.Item.ItemData).GetField("pId", BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic).SetValue(item, i);
                item.Stacknumber = new DataItem<int>(i == 13 || i == 14 || names[i] == "meleeToolPickT3Auger" ? 1 : 6000);
                if (names[i] == "meleeToolPickT3Auger")
                {
                    item.Effects = (MinEffectController)FormatterServices.GetUninitializedObject(typeof(MinEffectController));
                    var tier = (MinEffectGroup)FormatterServices.GetUninitializedObject(typeof(MinEffectGroup));
                    tier.OwnerTiered = true;
                    item.Effects.EffectGroups = new List<MinEffectGroup> { tier };
                }
                if (names[i] == "smallEngine") item.Groups = new[] { "Resources" };
                ItemClass.list[i] = registry[names[i]] = item;
            }
            var home = Example((WorkshopTabs.Home, "home"), null, ".");
            if (home.history.ActiveOrders != 1 || !home.readiness.Ready || home.stationRows.Count(s => s.Working) != 2)
                throw new Exception("Home needs ready supplies and active work");
            var interrupted = Example((WorkshopTabs.Home, "order-stopped"), null, ".");
            var blocked = interrupted.HomeOrder;
            if (!blocked.Stopped || !interrupted.history.CanResume(blocked) || interrupted.history.Jobs[0].Stopped)
                throw new Exception("Home must surface a stopped order before healthy work");
            interrupted.ReviewOrder(blocked);
            if (interrupted.watched != 1 || interrupted.requested != WorkshopTabs.Progress)
                throw new Exception("Review order must select the stopped job");
            interrupted.history.Resume(blocked);
            if (blocked.Stopped || interrupted.HomeOrder != interrupted.history.Jobs[0])
                throw new Exception("Home still prioritizes the resumed order");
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
                if (scene.Tab == WorkshopTabs.Inventory && (view.inventoryNeedsScan || view.InventoryCount == 0 && scene.Name != "hunting-save"))
                    throw new Exception("Empty or live inventory");
                if (scene.Name == "engine-picker")
                {
                    view.picker.Filter("Par");
                    view.picker.Choose(0);
                    if (view.destination?.Label != "Parts" || view.inventory.Boxes[0].Homes.Any())
                        throw new Exception("Choosing a box must preview the destination without pinning.");
                }
                bool valid = scene.Name switch {
                    "gear-saved" => view.supplies.Single() == "meleeToolPickT3Auger" &&
                        view.loadouts.Active.Equipment[view.supplies.Single()].Specific.Single().Quality == 4,
                    "gear-preview" => view.exchange.Changes == 2 && view.readiness.Gaps.Count == 1,
                    "gear-result" => view.readiness.Ready && view.outcome.Packed.Last().Contains("Auger"),
                    "repair-preview" => view.exchange.Changes == 4 && view.readiness.Gaps.Count == 3,
                    "repair-result" => view.outcome.Packed.Count == 4 && view.outcome.Packed[1].Contains("Lead") &&
                        view.outcome.Packed[2].Contains("resourceConcreteMix") &&
                        view.outcome.Packed[3].Contains("500 resourceCobblestones") && view.outcome.Summary.Contains("1 still to fix") &&
                        view.outcome.Message.Contains("ammoJunkTurretRegular"),
                    "repair-details" => view.showDetails && view.outcome.Details.First().Contains("Need 100") &&
                        view.outcome.Details.Last().Contains("Lead"),
                    "hunting-return" => view.readiness.Gaps.Count == 3 && view.readiness.Gaps.First().Contains("Need 5"),
                    "order-review" => view.history.CanResume(view.history.Jobs[view.watched]),
                    "order-resumed" => !view.history.Jobs[view.watched].Stopped && view.history.Jobs.Count == 2 &&
                        view.history.Jobs[view.watched].Branches[1].Jobs.Single().Done == 3,
                    "first-home" => Bases.Selected == Bases.Nearby && view.loadouts.Active == null && view.jobs.Count == 0,
                    "first-preview" => view.transfer.Total == 30 && view.preview.Rows.Count == 3 && view.inventory.Boxes[0].Grid[0].count == 200,
                    "first-keeping" => view.preview.Rows.Count == 4 && view.preview.Rows.Any(r => r.Line?.Note == "Locked slot"),
                    "first-receipt" => view.showingReceipt && view.inventory.Bag.Grid[0].IsEmpty() && view.inventory.Bag.Grid[1].count == 5 &&
                        view.inventory.Boxes[0].Grid[0].count == 230 && view.inventoryMessage == "Stashed 30 items. 1 backpack slot freed.",
                    "vehicle-receipt" => view.showingReceipt && view.inventory.Boxes[0].Grid[0].count == 300 &&
                        view.inventory.Bag.Grid[0].count == 5 && view.inventory.Bag.Grid[1].IsEmpty() &&
                        view.inventoryMessage == "Stashed 100 items. 1 backpack slot freed. 1 vehicle slot freed.",
                    "engine-missing" => view.transfer.Total == 0 && view.preview.Rows.First().Group == TransferGroup.Attention,
                    "engine-picker" => view.navigation.Current == scene.Tab && view.picker.Labels.Single() == "Parts" && view.inventory.Bag.Grid[0].count == 1 &&
                        view.inventory.Boxes[0].Grid[0].IsEmpty(),
                    "engine-boxes" => !view.boxDetail && view.boxChoices.Single().Label == "Parts",
                    "engine-choose" => view.homeItems.Single().Status == "Backpack",
                    "engine-pinned" => view.homeItems.Single().Status == "Pinned to Parts",
                    "engine-review" => view.transfer.Lines.Single().Routes.Single().Contains("Parts") && view.inventory.Boxes[0].Grid[0].IsEmpty(),
                    "engine-receipt" => view.showingReceipt && view.inventory.Bag.Grid[0].IsEmpty() &&
                        view.inventory.Boxes[0].Grid[0].itemValue.ItemClass.GetItemName() == "smallEngine" &&
                        view.inventoryMessage == "Stashed 1 item. 1 backpack slot freed.",
                    "hunting-save" => view.loadoutName == "Hunting" && view.loadouts.Active == null,
                    "hunting-belt" => view.loadouts.Active.Belt[0].Quality == 4 && view.loadouts.Active.Keep["medicalFirstAidBandage"] == 5,
                    "hunting-prepare" => view.exchange.Blocker == null && !view.readiness.Ready && view.exchange.Changes > 0,
                    "hunting-ready" => view.readiness.Ready && view.inventory.Bag.Grid[0].count == 5 && view.toolbelt.Grid[0].itemValue.Quality == 4,
                    "kits-started" => view.history.Jobs.Single().Branches[2].Jobs.Single().Done == 0,
                    "plan-ready" => view.jobs.Single().Warning == null && view.jobs.Single().Tree.All(r => !r.Blocked),
                    "progress" => view.history.Jobs.Single().Branches[1].Waiting &&
                        view.history.Jobs.Single().Branches[2].Jobs.Single().Done == 8,
                    "dew" => view.waterSite == Bases.Selected && view.dewRows.Count == 3 &&
                        view.dewRows[0].Loaded == 2 && view.dewRows[0].Stored == 2 &&
                        view.dewRows[1].Loaded == 1 && view.dewRows[1].Stored == 1 &&
                        view.dewRows[2].Loaded == 0 && view.dewRows[2].Stored == 0,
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
                    "backpack-update" => view.backpackUpdate.Added == 4 && view.backpackUpdate.Removed == 1 &&
                        view.backpackUpdate.Rows.Count == 7,
                    "belt-upgrades" => view.review.Offers.Single().Candidate.Quality == 5,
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
