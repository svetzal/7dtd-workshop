using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using UnityEngine;

namespace WorkshopGuide
{
    internal sealed partial class DewCollector
    {
        internal DewCollector(string name, ItemStackGrid jars, ItemStackGrid water)
        {
            Name = name;
            Fuel = new StorageGrid(jars, name);
            Output = new StorageGrid(water, name);
        }
    }

    internal sealed partial class StationProgress
    {
        internal StationProgress(Recipe sample, int total, int done)
        {
            recipe = sample;
            Total = total;
            Done = done;
            Seconds = (total - done) * sample.craftingTime;
            State = done == total ? "Complete" : "Crafting";
        }
    }

    public sealed partial class Diagnostics
    {
        void Configure(string scene, string directory)
        {
            stationRows = new List<StationRow> {
                new StationRow { Name = "Forge", Working = true, Activity = "Smelting", Queue = "Empty", Fuel = "2:10", Shutdown = "10 sec" },
                new StationRow { Name = "Workbench", Working = true, Activity = "Crafting", Queue = "2   /   1:35", Fuel = "-", Shutdown = "-" },
                new StationRow { Name = "Campfire", Activity = "Idle", Queue = "Empty", Fuel = "0:00", Shutdown = "10 sec" },
                new StationRow { Name = "Chemistry Station", Activity = "Idle", Queue = "Empty", Fuel = "1:20", Shutdown = "10 sec" },
                new StationRow { Name = "Cement Mixer", Activity = "Idle", Queue = "Empty", Fuel = "-", Shutdown = "-" },
                new StationRow { Name = "Forge", Activity = "Idle", Queue = "Empty", Fuel = "0:00", Shutdown = "10 sec" }
            };
            // Skip the player preference initializers, including on the headless Mono check.
            inventoryOptions = (InventoryOptions)FormatterServices.GetUninitializedObject(typeof(InventoryOptions));
            inventoryOptions.Mode = StashMode.Expand;
            inventoryOptions.Overflow = "[Overflow]";
            inventoryOptions.Days = 7;
            switch (scene)
            {
                case "home": case "plan": case "plan-ready": case "locations": case "settings-crafting": return;
                case "expedition":
                    jobs.Clear();
                    var hunting = loadouts.Active;
                    hunting.Keep["resourceRepairKit"] = 10;
                    readiness = new LoadoutReadiness(hunting, inventory.Bag.Before, Array.Empty<ItemStack>(), ItemLabel);
                    var kits = new Recipe { itemValueType = Stack("resourceRepairKit", 1).itemValue.type,
                        count = 1, craftingTime = 30 };
                    var order = new SubmittedJob(1, kits, new Dictionary<CraftStation, int>(), 10) { Site = Bases.Selected };
                    order.Stations.Add(new StationProgress(kits, 10, 1));
                    history.Jobs.Clear();
                    history.Jobs.Add(order);
                    history.Expedition = new Expedition(hunting.Name, order.Plan);
                    history.Expedition.Update(0, history, readiness);
                    return;
                case "order-stopped": case "order-review": case "order-resumed":
                    var kitRecipe = ExampleProgress(12);
                    var stopped = history.Jobs.Single();
                    jobs.Clear();
                    var other = new Recipe { itemValueType = Stack("resourceForgedIron", 1).itemValue.type, count = 1, craftingTime = 5 };
                    var running = new SubmittedJob(2, other, new Dictionary<CraftStation, int>(), 10) { Site = Bases.Selected };
                    running.Stations.Add(new StationProgress(other, 10, 2));
                    history.Jobs.Insert(0, running);
                    if (scene == "order-stopped") return;
                    Watch(1);
                    if (scene == "order-resumed")
                    {
                        history.Resume(stopped);
                        var tape = new Recipe { itemValueType = Stack("resourceDuctTape", 1).itemValue.type, count = 1, craftingTime = 2 };
                        var batch = new SubmittedJob(1, tape, new Dictionary<CraftStation, int>(), 18) { Site = Bases.Selected };
                        batch.Stations.Add(new StationProgress(tape, 18, 3));
                        history.StageCommitted(stopped);
                        history.WaitFor(stopped, kitRecipe, 0, new List<SubmittedJob> { batch }, new Dictionary<int, long>());
                    }
                    return;
                case "progress": ExampleProgress(8); return;
                case "kits-started": ExampleProgress(0); return;
                case "dew":
                    waterSite = Bases.Selected;
                    dewRows.Add(new DewCollector("Collector (104, 66, 52)", Slots(ItemStack.Empty),
                        Slots(Stack("drinkJarRiverWater", 1), Stack("drinkJarRiverWater", 1))));
                    dewRows.Add(new DewCollector("Collector (107, 66, 52)", Slots(Stack(DewCollector.Jar, 1)),
                        Slots(Stack("drinkJarBoiledWater", 1))));
                    dewRows.Add(new DewCollector("Collector (110, 66, 52)", Slots(Stack(DewCollector.Jar, 2)),
                        Slots(ItemStack.Empty)));
                    DewCollector.Transfer(dewRows, new List<StorageGrid> {
                        new StorageGrid(Slots(Stack(DewCollector.Jar, 10), Stack("drinkJarRiverWater", 1),
                            Stack("drinkJarBoiledWater", 1)), "Water")
                    }, StashMode.Expand, false);
                    return;
                case "forges": board = ExampleForges(); return;
                case "workstations": navigation.Stations = true; return;
                case "settings-inventory": navigation.Settings = SettingsPage.Inventory; return;
                case "settings-shortcuts": navigation.Settings = SettingsPage.Shortcuts; return;
            }

            inventoryNeedsScan = false;
            categories = new ItemCategories(directory);
            filter = new CategoryFilter(categories, ItemCategories.All);
            if (scene.StartsWith("first-", StringComparison.Ordinal)) { FirstHaul(scene); return; }
            if (scene.StartsWith("engine-", StringComparison.Ordinal)) { Engine(scene); return; }
            if (scene.StartsWith("hunting-", StringComparison.Ordinal)) { Hunting(scene); return; }
            if (scene.StartsWith("gear-", StringComparison.Ordinal)) { SpecialistTrip(scene); return; }
            if (scene.StartsWith("repair-", StringComparison.Ordinal)) { RepairTrip(scene); return; }
            var target = loadouts.Active;
            switch (scene)
            {
                case "vehicle-receipt":
                case "vehicle-stash":
                    transferOptions = true;
                    withBackpack = true;
                    inventory = new InventorySurvey(new StorageGrid(Slots(Stack("foodVegetableStew", 5),
                        Stack("resourceWood", 30)), "Backpack"),
                        new StorageGrid(Slots(Stack("resourceWood", 200)), "Materials (105, 63, 52)"));
                    var bike = new StorageGrid(Slots(Stack("resourceWood", 70)), "Minibike #42");
                    transfer = new InventoryPlan(inventory.Bag, bike, inventory.Boxes, inventoryOptions.Mode, target, filter);
                    SortTransfers();
                    if (scene == "vehicle-receipt") ApplyTransfer();
                    break;
                case "prepare":
                    navigation.Inventory = InventoryPage.Loadouts;
                    loadoutView = LoadoutView.Preview;
                    inventory = new InventorySurvey(new StorageGrid(Slots(Stack("foodVegetableStew", 2),
                        Stack("medicalFirstAidBandage", 5)), "Backpack"),
                        new StorageGrid(Slots(Stack("foodVegetableStew", 8)), "Kitchen"));
                    exchange = new LoadoutExchange(target, new StorageGrid(Slots(ItemStack.Empty), "Toolbelt"),
                        inventory.Bag, inventory.Boxes, inventoryOptions.Mode, ItemLabel);
                    readiness = new LoadoutReadiness(target, inventory.Bag.Before, Array.Empty<ItemStack>(), ItemLabel);
                    DescribePreparation(readiness);
                    break;
                case "stash":
                    transfer = inventory.Plan(null, false, inventoryOptions.Mode, target, filter);
                    SortTransfers();
                    break;
                case "restock":
                case "loadouts":
                    target.Keep["resourceLockPick"] = 15;
                    target.Keep["resourceRepairKit"] = 10;
                    inventory = new InventorySurvey(new StorageGrid(Slots(Stack("foodVegetableStew", 2),
                        Stack("medicalFirstAidBandage", 1), Stack("resourceLockPick", 10), ItemStack.Empty), "Backpack"),
                        new StorageGrid(Slots(Stack("foodVegetableStew", 8)), "Kitchen"),
                        new StorageGrid(Slots(Stack("medicalFirstAidBandage", 5)), "Medical"),
                        new StorageGrid(Slots(Stack("resourceLockPick", 12), Stack("resourceRepairKit", 12)), "Tools"));
                    if (scene == "loadouts")
                    {
                        navigation.Inventory = InventoryPage.Loadouts;
                        supplies.AddRange(target.Keep.Keys.OrderBy(categories.For).ThenBy(ItemLabel));
                        break;
                    }
                    navigation.Inventory = InventoryPage.Restock;
                    transfer = inventory.Plan(null, true, inventoryOptions.Mode, target, filter);
                    SortTransfers();
                    break;
                case "backpack-update":
                    navigation.Inventory = InventoryPage.Loadouts;
                    target.Keep["resourceRepairKit"] = 10;
                    target.Limits.Add("foodVegetableStew");
                    backpackUpdate = new BackpackUpdate(target, inventory.Bag, ItemLabel);
                    break;
                case "belt-upgrades":
                    loadoutView = LoadoutView.Belt;
                    navigation.Inventory = InventoryPage.Loadouts;
                    var auger = Stack("meleeToolPickT3Auger", 1);
                    auger.itemValue.Quality = 4;
                    target.Belt = new[] { SavedItem.Capture(auger) };
                    auger.itemValue.Quality = 5;
                    review = new BeltUpgrades(target, Slots(auger), Slots(ItemStack.Empty));
                    break;
                case "toolbelt":
                    navigation.Inventory = InventoryPage.Loadouts;
                    loadoutView = LoadoutView.Belt;
                    target.Belt = new SavedItem[10];
                    target.Belt[0] = new SavedItem { Name = "gunRifleT1HuntingRifle", Quality = 4, Count = 1 };
                    target.Belt[1] = new SavedItem { Name = "meleeToolAxeT1IronFireaxe", Quality = 3, Count = 1 };
                    target.Belt[2] = new SavedItem { Name = "meleeToolPickT1IronPickaxe", Quality = 3, Count = 1 };
                    target.Belt[3] = new SavedItem { Name = "medicalFirstAidBandage", Count = 5 };
                    target.Belt[4] = new SavedItem { Name = "drinkJarBoiledWater", Count = 4 };
                    break;
                case "stash-rules":
                case "boxes":
                case "storage":
                case "organize":
                    ExampleStorage(scene);
                    break;
                case "find":
                    navigation.Inventory = InventoryPage.Find;
                    nextStockScan = float.PositiveInfinity;
                    inventoryOptions.Remote = true;
                    stock = new StockSearch();
                    stockQuery = ItemLabel("resourceGlue");
                    foreach (var (site, count) in new[] { ("Home", 18), ("Outpost", 4), ("Quarry", 12) })
                        stock.Add(site, site, "Materials", Slots(Stack("resourceGlue", count)), ItemLabel);
                    coverage = "3 boxes    /    4 areas scanned";
                    matches = stock.Find(stockQuery, filter.Include);
                    break;
                default: throw new ArgumentException(scene);
            }
        }

        void ExampleStorage(string scene)
        {
            var contents = Slots(Stack("resourceGlue", 12), Stack("resourceDuctTape", 9),
                Stack("resourceCloth", 40), Stack("resourceWood", 90), ItemStack.Empty);
            var homes = StorageRow.StoredNames(contents).ToDictionary(name => name,
                name => new Home { Pinned = name == "resourceGlue" });
            var materials = new StorageGrid(contents, "Materials", homes: homes,
                stashCategory: name => categories.RouteFor("materials", name));
            var armoury = new StorageGrid(Slots(Stack("ammo762mmBulletBall", 90), ItemStack.Empty), "Armoury");
            var drop = new StorageGrid(Slots(Stack("resourceGlue", 3), Stack("resourceWood", 80),
                Stack("resourceWood", 30)), "Supplies");
            inventory = new InventorySurvey(inventory.Bag, materials, armoury, drop);
            if (scene == "organize")
            {
                navigation.Inventory = InventoryPage.Organize;
                organization = new StorageOrganization(inventory.Boxes, filter);
                return;
            }
            navigation.Inventory = InventoryPage.Homes;
            boxDetail = scene != "boxes";
            boxChoices = BoxChoice.Sorted(new[] { new BoxChoice(0, "materials", "Materials", "105, 63, 52"),
                new BoxChoice(1, "armoury", "Armoury", "104, 63, 52"), new BoxChoice(2, "supplies", "Supplies", "106, 63, 52") });
            if (!boxDetail) return;
            if (scene == "stash-rules")
            {
                storageView = StorageView.Rules;
                ruleNames = categories.Names.ToArray();
                return;
            }
            boxIndex = Array.FindIndex(boxChoices, b => b.Index == 0);
            homeItems.AddRange(StorageRow.For(materials, inventory.Boxes, inventory.Bag, storageView)
                .OrderBy(row => categories.For(row.Name)).ThenBy(row => ItemLabel(row.Name)));
        }

        Recipe ExampleProgress(int done)
        {
            Recipe Product(string name) => new Recipe { itemValueType = Stack(name, 1).itemValue.type,
                count = 1, craftingTime = 2, ingredients = new List<ItemStack>() };
            SubmittedJob Job(Recipe recipe, int count) => new SubmittedJob(1, recipe,
                new Dictionary<CraftStation, int>(), count) { Site = Bases.Selected };
            var kit = Product("resourceRepairKit");
            var glue = Product("resourceGlue");
            var tape = Product("resourceDuctTape");
            var root = Job(kit, 20);
            var tree = jobs.Single().Tree;
            tree[1].Step = new RecipeOption(tape, tape, 18);
            tree[2].Step = new RecipeOption(glue, glue, 12);
            root.CaptureTree(tree, kit);
            var component = Job(glue, 12);
            component.Stations.Add(new StationProgress(glue, 12, done));
            var components = new List<SubmittedJob> { component };
            var remaining = new Dictionary<int, long> { [tape.itemValueType] = 18 };
            if (done == 12)
            {
                history.WaitFor(root, kit, 0, components, remaining);
                root.Stopped = true;
                root.Status = CraftHistory.PickupWarning;
            }
            else root.Attach(components, remaining);
            history.Jobs.Clear();
            history.Jobs.Add(root);
            return kit;
        }

        static ForgeBoard ExampleForges()
        {
            var stock = new ForgeStock();
            var forges = Enumerable.Range(1, 4).Select(i => new Forge { Name = $"Forge ({104+i}, 63, 52)", Fuel = 135 }).ToList();
            foreach (var material in SmallBatches.Materials)
            {
                long amount = 1200 - 148 * (int)material;
                stock.Unlocked[material] = amount;
                stock.Auto[material] = amount * (100 - Bases.Selected.Reserve) / 100;
                foreach (var forge in forges) forge.Feeds[material] = new Feed { Room = 500, SecondsEach = 3 };
            }
            forges[0].Slots[0] = "Iron x24";
            forges[0].Icons[0] = "resourceScrapIron";
            forges[0].Melt = 72;
            return SmallBatches.Preview(forges, stock, 50, 100, 820, 210);
        }

        static void DrawExampleControls()
        {
            float scale = WorkshopLayout.Scale(Screen.width, Screen.height);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f, Screen.height / 2f, 0),
                Quaternion.identity, Vector3.one * scale);
            try
            {
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
                    fontSize = 17, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(-286, -263, 98, 43), "Keep / box", style);
                int x = -184;
                foreach (int percent in ForgeRun.Reserves)
                {
                    var area = new Rect(x, -263, 86, 43);
                    bool selected = percent == Bases.Selected.Reserve;
                    Fill(area, selected ? Gold : new Color(.16f, .16f, .16f));
                    style.normal.textColor = selected ? Color.black : Secondary;
                    GUI.Label(area, $"{percent}%", style);
                    x += 90;
                }
                Fill(new Rect(280, -263, 162, 43), Gold);
                Fill(new Rect(281, -262, 160, 41), new Color(.16f, .16f, .16f));
                Fill(new Rect(292, -252, 42, 21), Gold);
                Fill(new Rect(316, -249, 15, 15), Color.black);
                style.normal.textColor = Color.white;
                style.fontSize = 14;
                GUI.Label(new Rect(336, -263, 103, 43), "Auto-load ON", style);
            }
            finally { GUI.matrix = previous; }
        }
    }
}
