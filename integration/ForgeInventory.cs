using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Workshop;

class ForgeInventory
{
    static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
    }

    static ItemStack Stack(int type, int count) =>
        new ItemStack(new ItemValue(0, false) { type = type }, count);

    static void CheckDew()
    {
        ItemClass.list[1].pName = "drinkJarEmpty";
        ItemClass.list[2].pName = "drinkJarRiverWater";
        ItemClass.list[3].pName = "drinkJarBoiledWater";
        TileEntityCollector Tile(params ItemStack[] output)
        {
            var tile = (TileEntityCollector)FormatterServices.GetUninitializedObject(typeof(TileEntityCollector));
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            typeof(TileEntity).GetField("bDisableModifiedCheck", flags).SetValue(tile, true);
            typeof(TileEntityCollector).GetField("fuelSlotsInternal", flags).SetValue(tile, new[] { ItemStack.Empty });
            typeof(TileEntityCollector).GetField("itemsInternal", flags).SetValue(tile, output);
            return tile;
        }
        var a = Tile(Stack(2, 2), Stack(3, 1), Stack(4, 3));
        var b = Tile(ItemStack.Empty);
        var busy = Tile(Stack(2, 1));
        var box = new ItemStackGrid { items = new[] { Stack(1, 8), Stack(1, 2), Stack(2, 1), Stack(3, 6000) } };
        box.SetSlotLocks(new PackedBoolArray(4));
        box.SetLocked(0, true);
        List<DewCollector> Run(bool apply)
        {
            var rows = new List<DewCollector> { new DewCollector("A", a, false), new DewCollector("B", b, false),
                new DewCollector("Busy", busy, true) };
            DewCollector.Transfer(rows, new List<StorageGrid> { new StorageGrid(box, "Water") }, StashMode.TopUp, apply);
            return rows;
        }
        var preview = Run(false);
        Check(preview[0].Stored == 2 && preview[1].Loaded == 1 && box[1].count == 2 &&
            a.FuelSlots[0].IsEmpty() && a.Items[0].count == 2, "Dew preview changed inventory or ignored capacity");
        Run(true);
        Check(a.FuelSlots[0].count == 1 && b.FuelSlots[0].count == 1 && box[0].count == 8 && box[1].IsEmpty() &&
            busy.FuelSlots[0].IsEmpty() && busy.Items[0].count == 1, "Jar distribution or access protection failed");
        Check(box[2].count == 3 && a.Items[0].IsEmpty() && a.Items[1].count == 1 &&
            a.Items[2].count == 3, "Collector lost blocked water or unrelated items");
        box[3] = Stack(3, 1);
        box.SetLocked(0, false);
        Run(true);
        Run(true);
        Check(box[3].count == 2 && a.Items[1].IsEmpty() && box[0].count == 6 &&
            a.FuelSlots[0].count == 2 && b.FuelSlots[0].count == 2, "Dew retry duplicated water or overfilled jars");
        Console.WriteLine("Dew preview, locked jars, busy collector, full storage and retry passed.");
    }

    static void Main()
    {
        var menu = new InControl.OneAxisInputControl();
        menu.CommitWithState(true, 1, .016f);
        Check(menu.WasPressed, "Menu binding did not fire");
        Check(!MenuInput.CloseOnKey(menu, UnityEngine.EventType.KeyDown, UnityEngine.KeyCode.A) &&
            !MenuInput.CloseOnKey(menu, UnityEngine.EventType.KeyUp, UnityEngine.KeyCode.Escape) &&
            menu.WasPressed, "Typing or releasing Escape stole menu input");
        Check(MenuInput.CloseOnKey(menu, UnityEngine.EventType.KeyDown, UnityEngine.KeyCode.Escape),
            "Escape delivered to a text field did not close Workshop");
        Check(!menu.WasPressed && !menu.IsPressed, "Workshop Escape also paused the game");
        menu.CommitWithState(true, 2, .016f);
        Check(!menu.WasPressed, "Holding Escape reopened the pause menu");
        menu.CommitWithState(false, 3, .016f);
        menu.CommitWithState(true, 4, .016f);
        MenuInput.ConsumeEscape(menu, false);
        Check(menu.WasPressed, "Next menu press was lost");
        Console.WriteLine("InControl Escape, held key and next menu press passed.");

        // The game normally fills this registry from XML during world startup.
        string[] names = { "", "resourceScrapIron", "resourceCoal", "resourceWood", "resourceForgedIron" };
        ItemClass.list = new ItemClass[names.Length + 1];
        ItemClass.MaxStackSizeModifier = 1;
        for (int i = 1; i < names.Length; i++)
        {
            var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
            item.pName = names[i];
            item.Stacknumber = new DataItem<int>(6000);
            ItemClass.list[i] = item;
        }
        CheckDew();
        for (int i = 1; i < names.Length; i++) ItemClass.list[i].pName = names[i];
        var grid = new ItemStackGrid { items = new[] {
            Stack(1, 30), Stack(1, 40), Stack(2, 2), Stack(3, 8), Stack(4, 20), Stack(1, 80) } };
        grid.SetSlotLocks(new PackedBoolArray(6));
        grid.SetLocked(5, true);
        Dictionary<string, List<Survey.Source>> Scan(int percent, params ItemStackGrid[] boxes) =>
            boxes.SelectMany(b => Survey.Supplies(null, b, percent))
                .GroupBy(s => s.Grid[s.Index].itemValue.ItemClass.GetItemName())
                .ToDictionary(g => g.Key, g => g.ToList());
        var explicitJob = new Dictionary<string, List<Survey.Source>>();
        Survey.IncludeBackpack(explicitJob, grid, new HashSet<string> { "resourceWood" });
        Check(explicitJob.Count == 1 && new Survey.ForgeTransfer(explicitJob).Move("resourceWood", 2,
            new[] { ItemStack.Empty }) == 0, "Backpack ingredient was also available as fuel");
        var bins = Scan(0, grid);
        Check(bins.Count == 3 && bins[names[1]].Count == 2, "Locked or finished items eligible");
        var inputs = new[] { Stack(1, 12), ItemStack.Empty };
        var fuel = new[] { Stack(2, 1), ItemStack.Empty };
        var transfer = new Survey.ForgeTransfer(bins);
        Check(transfer.Move(names[1], 50, inputs, 0) == 50, "Split withdrawal");
        Check(transfer.Move(names[1], 50, inputs, 1) == 20, "Double-spent raw items");
        Check(transfer.Move(names[2], 3, fuel) == 2 && transfer.Move(names[3], 1, fuel) == 1,
            "Coal and wood fallback");
        Check(inputs[0].count == 12 && grid[0].count == 30, "Changed inventory during planning");
        var changes = transfer.SlotChanges();
        changes.Add((() => throw new InvalidOperationException("notification"), () => {}));
        try { Transfers.Commit(changes); throw new Exception("Accepted failed write"); }
        catch (AggregateException) {}
        Check(grid[0].count == 30 && grid[1].count == 40 && grid[2].count == 2 && grid[3].count == 8 &&
            inputs[0].count == 12 && inputs[1].IsEmpty() && fuel[0].count == 1 && fuel[1].IsEmpty(), "Rollback");
        Transfers.Commit(transfer.SlotChanges());
        Check(grid[0].IsEmpty() && grid[1].IsEmpty() && grid[2].IsEmpty() && grid[3].count == 7 &&
            grid[4].count == 20 && grid[5].count == 80 && inputs[0].count == 62 && inputs[1].count == 20 &&
            fuel[0].count == 3 && fuel[1].count == 1 && fuel[1].itemValue.type == 3, "Inventory mismatch");
        var first = new ItemStackGrid { items = new[] {
            Stack(1, 1000), Stack(1, 480), Stack(1, 100), Stack(2, 1502), Stack(3, 1499) } };
        first.SetSlotLocks(new PackedBoolArray(5));
        first.SetLocked(2, true);
        var second = new ItemStackGrid { items = new[] { Stack(1, 1510), Stack(3, 1501) } };
        second.SetSlotLocks(new PackedBoolArray(2));
        ForgeStock Stock()
        {
            var stock = new ForgeStock();
            foreach (var box in new[] { first, second })
                Survey.Supplies(null, box, 25, stock).ToList();
            return stock;
        }
        var before = Stock();
        Check(before.Unlocked[MaterialKind.Iron] == 2990 && before.Auto[MaterialKind.Iron] == 90,
            "Count unlocked iron across boxes and apply each reserve separately");
        var surplus = Scan(25, first, second);
        Check(surplus[names[1]].Sum(s => s.Available) == 90, "Preview must protect each box separately");
        foreach (int expected in new[] { 50, 40, 0 })
        {
            var draw = new Survey.ForgeTransfer(surplus);
            Check(draw.Move(names[1], 50, new[] { ItemStack.Empty }, 0) == expected, "Shared reserve across forges");
            Transfers.Commit(draw.SlotChanges());
        }
        var burn = new Survey.ForgeTransfer(surplus);
        Check(burn.Move(names[2], 20, fuel) == 2 && burn.Move(names[3], 20, fuel) == 1, "Fuel reserves");
        Transfers.Commit(burn.SlotChanges());
        Check(first[0].count + first[1].count == 1400 && first[2].count == 100 && second[0].count == 1500 &&
            first[3].count == 1500 && first[4].count == 1499 && second[1].count == 1500 &&
            Scan(25, first, second).Count == 0, "Repeated passes must leave the floor intact");
        var after = Stock();
        Check(after.Unlocked[MaterialKind.Iron] == 2900 && after.Auto[MaterialKind.Iron] == 0,
            "Keep showing reserved stock after Auto uses the surplus");
        second[0] = Stack(1, 6000);
        second[1] = Stack(1, 12);
        foreach (int percent in new[] { 0, 25, 50, 75, 100 })
            Check(Scan(percent, second)[names[1]].Sum(s => s.Available) == 6012 - percent * 60,
                "Only one reserve per material per box");
        ItemStackGrid Slots(params int[] amounts)
        {
            var slots = new ItemStackGrid { items = amounts.Select(n => n == 0 ? ItemStack.Empty : Stack(1, n)).ToArray() };
            slots.SetSlotLocks(new PackedBoolArray(amounts.Length));
            return slots;
        }
        void HandSupplies()
        {
            T Empty<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));
            void Set<T>(T obj, string name, object value) => typeof(T).GetField(name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Public).SetValue(obj, value);
            var ui = Empty<XUi>();
            var local = Empty<LocalPlayerUI>();
            Set<UnityEngine.Object>(local, "m_CachedPtr", new IntPtr(1));
            Set(local, "mEntityPlayer", Empty<EntityPlayerLocal>());
            Set(ui, "mPlayerUI", local);
            var slot = Empty<XUiC_RecipeStack>();
            Set<XUiController>(slot, "xui", ui);
            var queue = Empty<XUiC_CraftingQueue>();
            Set(queue, "queueItems", new XUiController[] { slot });
            var recipe = Empty<Recipe>();
            recipe.itemValueType = 4;
            recipe.count = 1;
            recipe.craftingTime = 1.4f;
            recipe.ingredients = new List<ItemStack> { Stack(1, 1), Stack(2, 1), Stack(3, 1) };
            var chest = Slots(20, 0, 0, 0);
            chest[1] = Stack(2, 8);
            chest[2] = Stack(3, 12);
            chest[3] = Stack(2, 30);
            chest.SetLocked(3, true);
            var bag = Slots(3);
            var history = CraftHistory.For(Empty<World>());
            IEnumerable<StorageGrid> Inputs(Ingredients mode = Ingredients.StorageFirst) =>
                HandCraft.Sources(new StorageGrid(bag, "Bag"), new List<StorageGrid> { new StorageGrid(chest, "Chest") }, mode);
            SupplyCraft Quote() => SupplyCraft.Preview(names[4], 20, new[] { recipe }, history, null,
                r => r.count, (r, n, show) => "No workbench", n => n, queue, r => r, Inputs());
            recipe.craftingArea = "workbench";
            Check(Quote().Recipe == null && Quote().Summary.Contains("Need 20") && Quote().Summary.Contains("No workbench"),
                "Station-only recipe lost its requirement or escaped into the player queue");
            ItemClass.list[4].pName = "resourceRockSmall";
            recipe.craftingArea = "forge";
            recipe.materialBasedRecipe = true;
            var rock = SupplyCraft.Preview("resourceRockSmall", 782, new[] { recipe }, history, null,
                r => 1, (r, n, show) => "Requires an available forge", n => n, queue, r => r, Inputs());
            Check(rock.Recipe == null && rock.Summary == "Gather 782 more", "Forge required for gathering stone");
            ItemClass.list[4].pName = names[4];
            recipe.materialBasedRecipe = false;
            recipe.craftingArea = "";
            var quote = Quote();
            Check(quote.Crafts == 8 && quote.HandRecipe == recipe && quote.Summary.Contains("Still short 12") &&
                !slot.HasRecipe() && chest[1].count == 8, "Unsafe partial preview: " + quote.Summary);
            var used = new Dictionary<int,long>();
            // Concrete mix and cobblestone share small stones. The mixer gets five first.
            var concrete = Empty<Recipe>();
            concrete.itemValueType = 4;
            concrete.count = 1;
            concrete.craftingArea = "cementMixer";
            concrete.ingredients = recipe.ingredients;
            var cobble = Empty<Recipe>();
            cobble.itemValueType = 3;
            cobble.count = 1;
            cobble.craftingArea = "";
            cobble.ingredients = new List<ItemStack> { Stack(1, 1), Stack(2, 1) };
            var stones = Slots(1218);
            var clay = Slots(0);
            clay[0] = Stack(2, 478);
            ItemClass.list[1].localizedName = "Small Stone";
            SupplyCraft Wall() => SupplyCraft.Preview(names[3], 478, new[] { cobble }, history, null,
                r => 1, (r, n, show) => "No workbench", n => n, queue, r => r,
                HandCraft.Sources(new StorageGrid(stones, "Bag"),
                    new List<StorageGrid> { new StorageGrid(clay, "Clay") }, Ingredients.BackpackFirst));
            stones.SetLocked(0, true);
            Check(Wall().Summary.Contains("Small Stone") && Wall().Summary.Contains("locked"),
                "Locked backpack stone unexplained: " + Wall().Summary);
            stones.SetLocked(0, false);
            var wall = Wall();
            Check(wall.HandRecipe == cobble && wall.Crafts == 478 && stones[0].count == 1218 && clay[0].count == 478,
                "Unlocked backpack and stored clay should allow hand crafting: " + wall.Summary);
            ItemClass.list[1].localizedName = names[1];
            var mixer = SupplyCraft.Preview(names[4], 5, new[] { concrete }, history, null,
                r => 1, (r, n, show) => { show(new RecipeOption(r, r, n)); return null; }, n => n, earlierInputs: used);
            var player = SupplyCraft.Preview(names[3], 8, new[] { cobble }, history, null,
                r => 1, (r, n, show) => "No workbench", n => n, queue, r => r, Inputs(), used);
            Check(mixer.Crafts == 5 && player.Crafts == 3 && chest[1].count == 8,
                "Two loadout supplies promised the same stock: " + player.Summary);
            int free = 0;
            Check(HandCraft.Plan(queue, recipe, 8, Inputs(), n => free = n, new Dictionary<int,long>{{2,3}}) == null &&
                free == 5, "Player preview included held inputs");
            chest.SetLocked(1, true);
            var locked = Quote();
            Check(locked.Recipe == null && locked.Summary.Contains("38 locked") &&
                locked.Summary.Contains("Hand craft") && !locked.Summary.Contains("workbench"),
                "Hand crafting blamed a station for locked inputs: " + locked.Summary);
            var reserved = SupplyCraft.Preview(names[3], 8, new[] { cobble }, history, null,
                r => 1, (r, n, show) => "No workbench", n => n, queue, r => r, Inputs(),
                new Dictionary<int,long> { { 1, 23 } });
            Check(reserved.Recipe == null && reserved.Summary.Contains("23 reserved") &&
                !reserved.Summary.Contains("workbench"), "Reserved supplies unexplained: " + reserved.Summary);
            Check(HandCraft.Plan(queue, recipe, 8, Inputs(), null) != null && !slot.HasRecipe() &&
                chest[0].count == 20, "Locked supplies spent");
            chest.SetLocked(1, false);
            var stale = Inputs().ToList();
            chest.SetLocked(2, true);
            try { HandCraft.Plan(queue, recipe, 8, stale, null); throw new Exception("Stale hand craft"); }
            catch (InvalidOperationException) { }
            chest.SetLocked(2, false);
            Check(!slot.HasRecipe() && chest[0].count == 20, "Stale preview spent supplies");
            var contested = new StorageGrid(chest, "Chest", () => slot.IsCrafting = true);
            Check(HandCraft.Plan(queue, recipe, 8, new[] { contested }, null) != null &&
                !slot.HasRecipe() && chest[0].count == 20 && chest[1].count == 8 && chest[2].count == 12,
                "Queue rejection lost crafting ingredients");
            slot.IsCrafting = false;
            string error = HandCraft.Plan(queue, recipe, quote.Crafts, Inputs(), null);
            Check(error == null && slot.GetRecipe() == recipe && slot.GetRecipeCount() == 8 &&
                chest[0].count == 12 && chest[1].IsEmpty() && chest[2].count == 4 && chest[3].count == 30 &&
                bag[0].count == 3, "Player batch failed: " + error);
            var activity = new PlayerCrafting();
            ItemClass.list[4].localizedName = "Arrows";
            activity.Read(queue);
            Check(activity.Station.Working && activity.Station.Name == "Player   /   Arrows" &&
                activity.Station.Queue == "1   /   0:12" && activity.Current == "Arrows   /   8 left",
                "A live hand craft must appear even without a placed station");
            Check(Quote().Summary.Contains("Already in player queue"), "Duplicate hand craft");
            var another = Empty<Recipe>();
            another.itemValueType = 3;
            Check(HandCraft.Plan(queue, another, 1, Inputs(), null).Contains("full"), "Full queue accepted");
            slot.IsCrafting = false;
            slot.ClearRecipe();
            activity.Read(queue);
            Check(!activity.Station.Working && activity.Station.Queue == "Empty" && activity.Jobs.Count == 0,
                "Cleared player job remained active");
            var target = new Loadout { Keep = { [names[4]] = 20 }, Belt = new[] {
                new SavedItem { Name = "missingTool", Quality = 2, Count = 1 } } };
            var current = Slots(1);
            bag[0] = Stack(4, 8);
            chest[1] = Stack(2, 15);
            chest[2] = Stack(3, 15);
            var next = new LoadoutExchange(target, new StorageGrid(current, "Belt"), new StorageGrid(bag, "Bag"),
                new List<StorageGrid> { new StorageGrid(chest, "Chest") }, StashMode.Expand, n => n);
            Check(next.Blocker == null && next.Missing[names[4]] == 12 && next.Changes == 0 &&
                next.Preview.Any(line => line.Contains("missingTool")), "Missing tool blocked the next trip");
            Check(HandCraft.Plan(queue, recipe, next.Missing[names[4]], Inputs(Ingredients.StorageOnly), null) == null &&
                slot.GetRecipeCount() == 12 && target.Keep[names[4]] == 20 && current[0].count == 1 &&
                chest[0].IsEmpty() && chest[1].count == 3, "Second trip overspent or changed the goal");
            var waiting = Empty<XUiC_RecipeStack>();
            Set<XUiController>(waiting, "xui", ui);
            Set(queue, "queueItems", new XUiController[] { waiting, slot });
            another.count = 5;
            another.craftingTime = 3;
            ItemClass.list[3].localizedName = "Blocks";
            Check(queue.AddRecipeToCraft(another, 2, -1, true, -1), "Manual craft rejected");
            activity.Read(queue);
            Check(activity.Jobs.Count == 2 && activity.Jobs[0].Remaining == 12 && activity.Jobs[0].Active &&
                activity.Jobs[1].Name == "Blocks" && activity.Jobs[1].Remaining == 10 && !activity.Jobs[1].Active &&
                activity.Station.Queue == "2   /   0:23", "Mixed queue order, output yield or duration lost");
            Set(slot, "recipeCount", 5);
            Set(slot, "totalCraftTimeLeft", 6.5f);
            activity.Read(queue);
            Check(activity.Current == "Arrows   /   5 left" && activity.Time == "0:13" &&
                slot.GetRecipeCount() == 5, "Player progress did not follow live counts");
            waiting.ClearRecipe();
            slot.IsCrafting = false;
            slot.ClearRecipe();
            var stock = Slots(12, 0, 0);
            stock[1] = Stack(2, 8);
            stock[2] = Stack(3, 10);
            var inputs = new Dictionary<string, List<Survey.Source>>();
            Survey.AddSupplies(inputs, Survey.CraftSupplies(null, stock, new HashSet<string>(names)));
            CraftPlanner Planner() => new CraftPlanner(new List<CraftStation>(), inputs);
            Check(Planner().SubmitPlayer(queue, new RecipeOption(recipe, recipe, 9)) != null &&
                stock[0].count == 12 && !slot.HasRecipe(), "Explicit plan accepted a partial hand craft");
            Check(Planner().SubmitPlayer(queue, new RecipeOption(recipe, recipe, 8)) == null &&
                stock[0].count == 4 && stock[1].IsEmpty() && stock[2].count == 2 && slot.GetRecipeCount() == 8,
                "Player station did not submit the exact batch");
            activity.Read(null);
            Check(activity.Jobs.Count == 0 && activity.Activity == "Idle", "Missing queue retained stale jobs");
            Console.WriteLine("Player queue passed 8 then 12 of 20, locked inputs, stale preview, duplicate and full queue.");
        }
        HandSupplies();
        var search = new StockSearch();
        var shared = Slots(10, 15, 0);
        shared[2] = Stack(2, 50);
        shared.SetLocked(1, true);
        string DisplayStock(string name) => name == names[1] ? "Scrap Iron" : "Coal";
        search.Add("Home", "a", "Metal (1, 2, 3)", shared, DisplayStock);
        search.Add("Nearby", "a", "Metal (1, 2, 3)", shared, DisplayStock);
        search.Add("Mine", "b", "Metal (4, 5, 6)", Slots(31), DisplayStock);
        var ironHits = search.Find("IRON metal", _ => true);
        Check(search.Boxes == 2 && ironHits.Count == 2 && ironHits.All(r => r.Total == 56) &&
            ironHits[0].Count == 25 && ironHits[0].Locked == 15 && ironHits[0].Sites.Count == 2,
            "Search counted an overlapping box twice or hid locked quantities");
        Check(search.Find("nearby iron", _ => true).Single().Total == 25 &&
            search.Find("mine", _ => true).Single().Total == 31 &&
            search.Find("metal", name => name == names[2]).Single().Count == 50 &&
            !search.Find("mine coal", _ => true).Any() && shared[1].count == 15 && shared.IsSlotLocked(1),
            "Search ignored location, category or changed stock");
        Console.WriteLine("Stock search passed overlapping areas, locks, and categories.");
        void BackpackShortcuts()
        {
            var bag = Slots(14, 2);
            bag.SetLocked(1, true);
            var box = Slots(1, 0);
            var target = new Loadout { Name = "Travel", Keep = { [names[1]] = 10 } };
            int requested = 0;
            string Run(InventoryAction action) => Diagnostics.TransferBackpack(action, new StorageGrid(bag, "Bag"),
                new List<StorageGrid> { new StorageGrid(box, "Box") }, StashMode.Expand, target,
                name => name, (name, amount) => requested += amount, message => requested > 0 ? "Queued" : message);
            Check(Run(InventoryAction.Stash) == "Stashed 6 items. 0 backpack slots freed." && bag[0].count == 8 && bag[1].count == 2 &&
                box[0].count == 7, "Immediate Stash ignored Keep or locked slots");
            Check(Run(InventoryAction.Stash) == "Nothing to stash.", "Empty stash needs feedback");
            bag[0] = ItemStack.Empty;
            string result = Run(InventoryAction.Restock);
            Check(result.Contains("Restocked 7") && result.Contains("Missing 1") && requested == 0 &&
                box[0].IsEmpty() && bag[0].count + bag[1].count == 9, "Transfer only must report a gap without crafting");
            target.CraftMissing = false;
            Check(Run(InventoryAction.RestockAndCraft).Contains("Missing 1") && requested == 0,
                "Shortcut ignored disabled loadout crafting");
            target.CraftMissing = true;
            Check(Run(InventoryAction.RestockAndCraft) == "Queued" && requested == 1,
                "Immediate Restock must craft only the remaining shortage");
            try { Run(InventoryAction.Preview); throw new Exception("Preview reached immediate transfer"); }
            catch (InvalidOperationException) {}
            Console.WriteLine("Backpack shortcuts passed Keep, locks, receipts and crafting permissions.");
        }
        BackpackShortcuts();
        var pack = Slots(2000, 50);
        pack.SetLocked(1, true);
        var metal = Slots(5800, 0);
        InventoryPlan Plan(bool restock = false, StashMode mode = StashMode.Expand, bool backpack = true) =>
            new InventoryPlan(new StorageGrid(pack, "Bag"), new List<StorageGrid> { new StorageGrid(metal, "Metal") },
                restock, mode, backpack);
        var partial = Plan(false, StashMode.TopUp);
        var groups = new TransferPreview();
        groups.Refresh(partial.Lines);
        Check(partial.Total == 200 && groups.Rows.First().Group == TransferGroup.Attention &&
            groups.Rows[1].Line.Moved == 200 && groups.Rows.Last().Title(false) == "+   Keeping   (1)",
            "A partial transfer needs attention and a locked stack starts collapsed");
        groups.Toggle(TransferGroup.Keeping, partial.Lines);
        Check(groups.Rows.Last().Line.Note == "Locked slot", "Cannot inspect a locked stack");
        groups.Reset();
        var full = new StorageGrid(Slots(1, 1), "Full");
        Check(Diagnostics.Occupancy(full) == "2/2   Full" &&
            Diagnostics.Occupancy(new StorageGrid(metal, "Metal")) == "1/2   1 free", "Box capacity counts slots, not items");
        try
        {
            new InventoryPlan(new StorageGrid(pack, "Bag"), new List<StorageGrid> { new StorageGrid(pack, "Duplicate") },
                false, StashMode.Expand, true);
            throw new Exception("Allowed a transfer back to the same inventory");
        }
        catch (InvalidOperationException) {}
        var preview = Plan();
        groups.Refresh(preview.Lines);
        Check(groups.Rows.First().Title(false) == "-   Moving   (1)" && groups.Rows.Count == 3, "Default preview groups");
        groups.Toggle(TransferGroup.Moving, preview.Lines);
        Check(groups.Rows.Count == 2, "Collapsed transfers still visible");
        Check(preview.Total == 2000 && preview.Matches(Plan()) && pack[0].count == 2000 && metal[1].IsEmpty(),
            "Preview changed the inventory or ignored extra slots");
        metal.SetLocked(1, true);
        Check(!preview.Matches(Plan()), "Stale preview accepted");
        try { preview.Apply(); throw new Exception("Wrote to a locked slot"); }
        catch (InvalidOperationException) {}
        Check(pack[0].count == 2000 && metal[0].count == 5800, "Partial stale transfer");
        metal.SetLocked(1, false);
        Plan().Apply();
        Check(pack[0].IsEmpty() && pack[1].count == 50 && metal[0].count == 6000 && metal[1].count == 1800,
            "Expand failed or stashed a locked item");
        Check(Plan(true, backpack: false).Total == 0, "Touched locked vehicle slot");
        metal.SetLocked(0, true);
        Plan(true).Apply();
        Check(pack[0].IsEmpty() && pack[1].count == 1850 && metal[0].count == 6000 && metal[1].IsEmpty(),
            "Restock changed an empty slot or withdrew locked stock");
        metal.SetLocked(0, false);
        Plan(true).Apply();
        Check(pack[1].count == 6000 && metal[0].count == 1850, "Restock exceeded limit");
        var memory = new StorageMemory(".");
        var grip = (ItemClassModifier)FormatterServices.GetUninitializedObject(typeof(ItemClassModifier));
        grip.pName = "modMeleeErgonomicGrip";
        grip.Stacknumber = new DataItem<int>(1);
        ItemClass.list[5] = grip;
        void CheckCategories()
        {
            foreach (var item in ItemClass.list.Skip(1)) ItemClass.nameToItem[item.pName] = item;
            var dir = System.IO.Directory.CreateDirectory("categories").FullName;
            var catalog = new ItemCategories(dir);
            string Classify(string name, params string[] groups)
            {
                var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
                item.pName = name;
                item.Groups = groups;
                return ItemCategories.Default(item);
            }
            Check(Classify("medicalFirstAidBandage", "Science", "Medical") == "Medical" &&
                Classify("drinkJarCoffee", "Food/Cooking", "CFDrink/Cooking") == "Drinks" &&
                Classify("foodVegetableStew", "Food/Cooking") == "Food" &&
                Classify("ammo762mmBulletBall", "Ammo/Weapons") == "Ammunition" &&
                Classify("ammoGasCan", "Resources", "Chemicals", "Ammo") == "Resources" &&
                Classify("gun", "Ammo/Weapons", "Ranged Weapons") == "Weapons" &&
                Classify("resourceLockPick", "Tools/Traps") == "Tools" &&
                Classify("book", "Books") == "Books" && Classify("shirt", "Clothing") == "Armour" &&
                Classify("shape", "Building") == "Building" && Classify("unclassified") == "Other" &&
                catalog.For(grip.pName) == "Mods", "Wrong group precedence or fallback");

            catalog.Assign(names[1], "Metals");
            catalog.Assign(names[2], "Tools");
            catalog = new ItemCategories(dir);
            Check(catalog.For(names[1]) == "Metals" && catalog.For(names[2]) == "Tools" &&
                !catalog.CanCreate(" metals ") && !catalog.CanCreate("Default") && catalog.CanCreate("Fuel") &&
                new ItemCategories(".").For(names[1]) == "Resources", "Category override lost or leaked into another save");
            catalog.Assign(names[2], null);
            Check(new ItemCategories(dir).For(names[2]) == "Resources", "Reset did not restore default");
            var stock = Slots(3, 6, 0);
            stock[2] = Stack(2, 7);
            var carried = Slots(2, 0, 0);
            carried[1] = Stack(2, 5);
            carried[2] = Stack(3, 4);
            var local = new StorageMemory(dir);
            local.Observe("Materials", new[] { names[4] }, 1, 100);
            var homes = local.Observe("Materials", StorageRow.StoredNames(stock), 2, 100);
            local.Pin("Materials", grip.pName);
            local.Pin("Other", names[3]);
            var box = new StorageGrid(stock, "Materials", homes: homes);
            var boxes = new[] { box, new StorageGrid(Slots(0), "Other",
                homes: local.Observe("Other", Array.Empty<string>(), 2, 100)) };
            StorageRow[] View(StorageView view) => StorageRow.For(box, boxes, new StorageGrid(carried, "Bag"), view).ToArray();
            var contents = View(StorageView.Contents);
            Check(contents.Length == 2 && View(StorageView.Backpack).Single(r => r.Name == names[3]).Status == "Pinned to Other" &&
                View(StorageView.Pinned).Single().Name == grip.pName && View(StorageView.Remembered).Single().Name == names[4],
                "Storage sources mixed or lost empty pin");
            var metals = new CategoryFilter(catalog, "Metals");
            var visible = contents.Where(r => metals.Include(r.Name)).ToList();
            string choice = null;
            var menu = metals.Picker(value => choice = value);
            menu.Filter("metals");
            menu.Choose(0);
            Check(choice == "Metals" && menu.Labels[menu.Selected] == "Metals  (1)" &&
                menu.Labels[0] == "All categories  (2)", "Category picker did not count item types");
            Check(StorageRow.PinContents(local, "Materials", box, visible) == 1 && !homes[names[2]].Pinned,
                "Filtered pin included hidden items");
            stock[2] = ItemStack.Empty;
            try
            {
                StorageRow.PinContents(local, "Materials", box, contents);
                throw new Exception("Pinned missing item");
            }
            catch (InvalidOperationException) {}
            stock[2] = Stack(2, 7);
            Check(StorageRow.PinContents(local, "Materials", box, contents) == 1 &&
                StorageRow.PinContents(local, "Materials", box, contents) == 0 &&
                new StorageMemory(dir).Observe("Materials", Array.Empty<string>(), 3, 100).Count(p => p.Value.Pinned) == 3,
                "Bulk pin did not persist distinct eligible contents");
            InventoryPlan Filtered(bool restock, Loadout target = null) => new InventoryPlan(new StorageGrid(carried, "Bag"),
                new List<StorageGrid> { new StorageGrid(stock, "Materials", homes: homes) }, restock, StashMode.Expand, true,
                target, new CategoryFilter(catalog, "Metals"));
            Filtered(false).Apply();
            Check(carried[0].IsEmpty() && carried[1].count == 5 && stock[2].count == 7, "Filtered stash moved hidden items");
            var target = new Loadout { Keep = { [names[1]] = 4, [names[2]] = 12 } };
            Filtered(true, target).Apply();
            Check(carried[0].count == 4 && carried[1].count == 5 && stock[2].count == 7,
                "Filtered loadout restock moved hidden items");
            carried[0] = carried[1] = ItemStack.Empty;
            Filtered(true).Apply();
            Check(carried[0].IsEmpty() && carried[1].IsEmpty() && stock[2].count == 7, "Bulk pin requested missing items");
            Filtered(true, target).Apply();
            Check(carried[0].count == 4 && carried[1].IsEmpty() && stock[2].count == 7, "Keep from zero ignored category");
            catalog.SetRoute("Warehouse", "Metals", true);
            catalog.SetRoute("Warehouse", "Mods", true);
            catalog.SetRoute("Reserve", "Metals", true);
            catalog = new ItemCategories(dir);
            Check(catalog.RouteFor("Warehouse", grip.pName) == "Mods" &&
                new ItemCategories(".").RouteFor("Warehouse", grip.pName) == null, "Rule lost or leaked between worlds");
            void FirstChest(bool redirect)
            {
                var pack = Slots(14, 0, 0);
                pack[1] = Stack(2, 8);
                pack[2] = Stack(3, 3);
                pack.SetLocked(2, true);
                var chest = Slots(0, 0);
                var keep = new Loadout { Name = "Start", Keep = { [names[1]] = 10 } };
                StorageGrid Chest() => new StorageGrid(chest, "Chest", general: catalog.IsGeneral("Chest"));
                InventoryPlan Stash(StashMode mode = StashMode.Expand, params StorageGrid[] others) =>
                    new InventoryPlan(new StorageGrid(pack, "Backpack"), new[] { Chest() }.Concat(others).ToList(),
                        false, mode, true, keep);
                var blocked = Stash();
                Check(blocked.Total == 0 && blocked.CanUseGeneral(Chest()) &&
                    !blocked.CanUseGeneral(new StorageGrid(Slots(0), "Overflow", overflow: true)) &&
                    !blocked.CanUseGeneral(new StorageGrid(Slots(6000), "Full")), "Wrong first chest choices");
                catalog.SetGeneral("Chest", true);
                catalog = new ItemCategories(dir);
                Check(!new ItemCategories(".").IsGeneral("Chest") && Stash(StashMode.TopUp).Total == 0,
                    "General storage leaked across worlds or opened a stack in top-up mode");
                var preview = Stash();
                Check(preview.Total == 12 && preview.Lines[0].Routes.Single().Contains("General storage") &&
                    chest[0].IsEmpty() && pack[0].count == 14, "General preview moved items or ignored Carry");
                chest.SetLocked(0, true);
                Check(!preview.Matches(Stash()), "Locked chest did not invalidate preview");
                chest.SetLocked(0, false);
                var missing = new InventoryPlan(new StorageGrid(pack, "Backpack"), new List<StorageGrid>(),
                    false, StashMode.Expand, true, keep);
                Check(!preview.Matches(missing) && missing.Total == 0 && pack[1].count == 8, "Lost chest accepted");
                var metal = Slots(0);
                var coal = Slots(1);
                coal[0] = Stack(2, 1);
                var routed = Stash(StashMode.Expand, new StorageGrid(metal, "Metal",
                    stashCategory: name => catalog.RouteFor("Warehouse", name)), new StorageGrid(coal, "Coal"));
                Check(routed.Lines[0].Routes.Single().StartsWith("Metal") &&
                    routed.Lines[1].Routes.Single().StartsWith("Coal"), "General storage displaced specific boxes");
                if (redirect)
                {
                    var memory = new StorageMemory(dir);
                    var first = preview.Lines[0];
                    var spare = Slots(0);
                    var target = new StorageGrid(spare, "Spare");
                    Check(target.CanPin(first) && !target.CanPin(preview.Lines[2]) && !preview.CanUseGeneral(target),
                        "Only eligible stacks should offer pins and routed loot must not prompt for general storage");
                    var batch = new[] { first, preview.Lines[1] };
                    Check(!target.FitsRules(batch), "Two types shared one free slot");
                    var shared = Slots(0, 0);
                    var joint = new StorageGrid(shared, "Joint");
                    Check(joint.FitsRules(batch), "Two available slots rejected");
                    shared.SetLocked(1, true);
                    try { new StorageGrid(shared, "Joint").PinForStash(memory, "Joint", batch); throw new Exception("Accepted lost capacity"); }
                    catch (InvalidOperationException) {}
                    Check(!memory.Observe("Joint", Array.Empty<string>(), 1, 100).Any(), "Partial rule persisted");
                    shared.SetLocked(1, false);
                    joint.PinForStash(memory, "Joint", batch);
                    Check(new StorageMemory(dir).Observe("Joint", Array.Empty<string>(), 1, 100).Count(h => h.Value.Pinned) == 2 &&
                        shared[0].IsEmpty() && shared[1].IsEmpty(), "Batch must save both rules without moving loot");
                    target.PinForStash(memory, "Spare", new[] { first });
                    StorageGrid Saved(ItemStackGrid grid, string key) => new StorageGrid(grid, key,
                        homes: new StorageMemory(dir).Observe(key, Array.Empty<string>(), 1, 100));
                    var pinned = Stash(StashMode.Expand, Saved(spare, "Spare"));
                    Check(pinned.Lines[0].Routes.Single().StartsWith("Spare") && pinned.Lines[1].Routes.Single().StartsWith("Chest")
                        && spare[0].IsEmpty() && pack[0].count == 14, "Changing one destination changed other loot or moved items");
                    var partial = Slots(1);
                    var existing = new StorageGrid(partial, "Existing");
                    var topUp = Stash(StashMode.TopUp, existing).Lines[0];
                    Check(!target.CanPin(topUp) && existing.CanPin(topUp), "Top up must only offer compatible stacks");
                    new StorageGrid(partial, "Existing").PinForStash(memory, "Existing", new[] { pinned.Lines[0] }, _ => new[] { "Spare" });
                    var changed = Stash(StashMode.Expand, Saved(spare, "Spare"), Saved(partial, "Existing"));
                    Check(!Saved(spare, "Spare").Homes.ContainsKey(first.Name) && changed.Lines[0].Routes.Single().Contains("Pinned"),
                        "Changing an existing pin left the old destination active");
                    changed.Apply();
                    Check(partial[0].count == 5 && pack[0].count == 10 && pack[2].count == 3 && chest[0].count == 8 &&
                        chest[1].IsEmpty() && spare[0].IsEmpty(), "Rerouted stash lost items or ignored Carry or locks");
                    catalog.SetGeneral("Chest", false);
                    return;
                }
                var retry = Stash();
                Check(preview.Matches(retry), "Fresh chest preview differs");
                retry.Apply();
                Check(pack[0].count == 10 && pack[1].IsEmpty() && pack[2].count == 3 &&
                    chest[0].count == 4 && chest[1].count == 8 && Stash().Total == 0,
                    "First stash lost or duplicated supplies");
                catalog.SetGeneral("Chest", false);
                Check(!new ItemCategories(dir).IsGeneral("Chest"), "General storage removal did not persist");
            }
            FirstChest(false);
            FirstChest(true);
            void UnloadVehicle()
            {
                var bag = Slots(14, 2, 0);
                bag.SetLocked(1, true);
                bag[2] = Stack(2, 5);
                var truck = Slots(15, 3, 0);
                truck.SetLocked(1, true);
                truck[2] = Stack(2, 7);
                var bin = Slots(5990);
                var keep = new Loadout { Name = "Travel", Keep = { [names[1]] = 10 } };
                var changes = 0;
                InventoryPlan Unload(Action notify = null) => new InventoryPlan(
                    new StorageGrid(bag, "Backpack"),
                    new StorageGrid(truck, "Truck", () => changes++),
                    new List<StorageGrid> { new StorageGrid(bin, "Warehouse", notify,
                        stashCategory: name => catalog.RouteFor("Warehouse", name)) },
                    StashMode.Expand, keep, new CategoryFilter(catalog, "Metals"));
                var proposed = Unload();
                Check(proposed.Total == 10 && proposed.Lines.Count == 4 &&
                    proposed.Lines.Single(l => !l.FromVehicle && l.Moved > 0).Moved == 6 &&
                    proposed.Lines.Single(l => l.FromVehicle && l.Moved > 0).Moved == 4 &&
                    bin[0].count == 5990 && truck[0].count == 15 && bag[0].count == 14 && changes == 0,
                    "Preview must share capacity and reserve backpack Keep first");
                truck.SetLocked(0, true);
                Check(!proposed.Matches(Unload()), "A truck lock change must invalidate the combined preview");
                try { proposed.Apply(); throw new Exception("Stale vehicle write"); }
                catch (InvalidOperationException) {}
                Check(bag[0].count == 14 && bin[0].count == 5990 && changes == 0, "Stale truck caused partial stash");
                truck.SetLocked(0, false);
                bool fail = true;
                try
                {
                    Unload(() => { if (fail) { fail = false; throw new Exception("Box update failed"); } }).Apply();
                    throw new Exception("Accepted failed storage update");
                }
                catch (AggregateException) {}
                Check(bag[0].count == 14 && truck[0].count == 15 && bin[0].count == 5990,
                    "Failed box update must restore backpack, truck and box");
                changes = 0;
                Check(proposed.Matches(Unload()), "Original combined preview changed after rollback");
                proposed.Apply();
                Check(bin[0].count == 6000 && bag[0].count == 8 && truck[0].count == 11 &&
                    bag[1].count == 2 && truck[1].count == 3 && bag[2].count == 5 && truck[2].count == 7 &&
                    changes == 1, "Combined stash lost items, touched locked or hidden slots, or missed vehicle update");
                bin[0] = ItemStack.Empty;
                bag[0] = Stack(1, 12);
                var fresh = Unload();
                Check(fresh.Total == 15 && fresh.Lines.Where(l => l.Moved > 0).All(l => l.Routes.Single().Contains("Category")),
                    "Vehicle should share a new category stack without reserving Keep twice");
                fresh.Apply();
                Check(truck[0].IsEmpty() && bin[0].count == 15 && bag[0].count == 8, "New stack lost cargo");
                Console.WriteLine("Vehicle unloading passed shared capacity, Keep, filtering, locks, rollback and receipts.");
            }
            UnloadVehicle();
            var haul = Slots(30);
            var warehouse = Slots(0);
            var reserve = Slots(5990);
            var ordinary = Slots(200);
            var pinBox = Slots(5995);
            StorageGrid Routed(string key, ItemStackGrid grid) =>
                new StorageGrid(grid, key, stashCategory: item => catalog.RouteFor(key, item));
            InventoryPlan Deposit(StashMode mode = StashMode.Expand) =>
                new InventoryPlan(new StorageGrid(haul, "Bag"), new List<StorageGrid> {
                    new StorageGrid(ordinary, "Old stack"), Routed("Warehouse", warehouse), Routed("Reserve", reserve),
                    new StorageGrid(pinBox, "Pinned box", homes: homes)
                }, false, mode, true);
            var topUp = Deposit(StashMode.TopUp);
            Check(topUp.Lines.Single().Routes.Last().StartsWith("Old stack +15") && warehouse[0].IsEmpty(),
                "Top up opened an empty category slot");
            var proposed = Deposit();
            Check(proposed.Lines.Single().Routes.SequenceEqual(new[] {
                "Pinned box +5   /   Pinned", "Reserve +10   /   Category   /   Metals", "Warehouse +15   /   Category   /   Metals" }),
                "Category route did not follow pins and fill matching category stacks first");
            warehouse.SetLocked(0, true);
            Check(!proposed.Matches(Deposit()) && Deposit().Lines.Single().Routes.Last().StartsWith("Old stack +15"),
                "Locked category slot accepted or did not fall back");
            var rerouted = proposed.ChangeTo(Deposit());
            Check(rerouted.HasValue && rerouted.Value.Before.StartsWith("Warehouse +15") &&
                rerouted.Value.After.StartsWith("Old stack +15") && warehouse[0].IsEmpty(),
                "A rerouted transfer hid its changed destination or moved stock");
            warehouse.SetLocked(0, false);
            Check(proposed.ChangeTo(Deposit()) == null, "Identical routes reported a change");
            proposed.Apply();
            Check(warehouse[0].count == 15 && reserve[0].count == 6000 && pinBox[0].count == 6000 &&
                ordinary[0].count == 200 && haul[0].IsEmpty(), "Wrong applied category destinations");
            var mixed = Slots(11, 30, 40, 0, 0);
            mixed.SetLocked(2, true);
            mixed[3] = Stack(2, 3);
            mixed[4] = Stack(2, 6);
            var assigned = Slots(5990);
            var preferred = Slots(5995);
            var overflow = Slots(1, 2);
            StorageOrganization Organize(Action notify = null) => new StorageOrganization(new[] {
                new StorageGrid(mixed, "Mixed", notify), Routed("Warehouse", assigned),
                new StorageGrid(preferred, "Pinned", homes: homes),
                new StorageGrid(overflow, "Overflow", overflow: true)
            }, metals);
            var review = Organize();
            Check(mixed[0].count == 11 && mixed[1].count == 30 && preferred[0].count == 5995 &&
                review.Moves.Any(m => m.To == "Pinned  #1" && m.Count == 5) &&
                review.Moves.Any(m => m.To == "Warehouse  #1" && m.Count == 10) &&
                review.Waiting == 1 && review.Freed == 1, "Organization preview mutated stock or missed capacity");
            preferred.SetLocked(0, true);
            var updated = Organize();
            Check(!updated.Apply(review) && updated.Changed && mixed[0].count == 11, "Accepted changed locks");
            var from = Slots(12);
            var left = Slots(0);
            var right = Slots(0);
            StorageOrganization Routes() => new StorageOrganization(new[] { new StorageGrid(from, "Source"),
                Routed("Reserve", left), Routed("Warehouse", right) }, metals);
            var beforeChange = Routes();
            left.SetLocked(0, true);
            var replacement = Routes();
            Check(!replacement.Apply(beforeChange) && replacement.PreviousDestinations[0] == "Reserve  #1" &&
                replacement.Moves[0].To == "Warehouse  #1" && from[0].count == 12 && right[0].IsEmpty(), "Reroute lost old destination or committed early");
            Check(Routes().Apply(replacement) && right[0].count == 12 && from[0].IsEmpty(), "Updated preview could not be applied");
            preferred.SetLocked(0, false);
            try { Organize(() => throw new InvalidOperationException("notify")).Apply(review); throw new Exception("Expected rollback"); }
            catch (AggregateException) {}
            Check(mixed[0].count == 11 && mixed[1].count == 30 && preferred[0].count == 5995 &&
                assigned[0].count == 5990, "Organize did not restore the boxes");
            Organize().Apply(review);
            Check(mixed[0].count == 26 && mixed[1].IsEmpty() && mixed[2].count == 40 &&
                mixed[3].count == 3 && mixed[4].count == 6 && preferred[0].count == 6000 &&
                assigned[0].count == 6000 && overflow[0].count == 1 && overflow[1].count == 2 &&
                Organize().Moves.Count == 0, "Organize crossed a filter, lock or overflow, or repeated a move");
            StorageOrganization Local() => new StorageOrganization(new[] { new StorageGrid(mixed, "Mixed") },
                new CategoryFilter(catalog, ItemCategories.All));
            Local().Apply(Local());
            Check(mixed[3].count == 9 && mixed[4].IsEmpty(), "No rule should still combine partial stacks locally");
            Console.WriteLine("Storage organization passed preview, filters, pins, capacity, locks, overflow and rollback.");
            catalog.Assign(names[1], null);
            Check(catalog.Names.Contains("Metals") && catalog.RouteFor("Warehouse", names[1]) == null,
                "Rule did not follow reassignment or became impossible to remove");
            catalog.SetRoute("Reserve", "Metals", false);
            catalog.SetRoute("Warehouse", "Metals", false);
            catalog = new ItemCategories(dir);
            Check(!catalog.Names.Contains("Metals") && catalog.RouteFor("Warehouse", grip.pName) == "Mods" &&
                homes[names[1]].Pinned, "Removing a rule affected a pin or another category");
            Console.WriteLine("Category routing, pin precedence, locks, fallback and persistence passed.");
            Console.WriteLine("Category defaults, overrides, storage views, bulk pins and scoped transfers passed.");
        }
        CheckCategories();

        var modBox = Slots(0, 0);
        var loose = Slots(0, 0);
        loose[0] = Stack(5, 1);
        loose[0].itemValue.Seed = 42;
        StorageGrid ModsBox() => new StorageGrid(modBox, "Mods",
            homes: memory.Observe("Mods", StorageRow.StoredNames(modBox), 0, 100));
        StorageRow GripRow(StorageView view)
        {
            var box = ModsBox();
            return StorageRow.For(box, new[] { box }, new StorageGrid(loose, "Bag"), view).Single();
        }
        InventoryPlan MoveMods(bool restock, Loadout target = null) => new InventoryPlan(new StorageGrid(loose, "Bag"),
            new List<StorageGrid> { ModsBox() }, restock, StashMode.Expand, true, target);
        Check(GripRow(StorageView.Backpack).Name == grip.pName && GripRow(StorageView.Backpack).Status == "Backpack", "Loose grip hidden from Storage");
        modBox[0] = loose[0];
        loose[0] = ItemStack.Empty;
        Check(GripRow(StorageView.Contents).Status == "In storage", "Box-only grip missing from Storage");
        memory.Pin("Mods", grip.pName);
        Check(GripRow(StorageView.Pinned).Status == "Pinned to Mods", "Loose mod pin missing");
        Check(MoveMods(true).Total == 0, "Pinned grip requested a restock");
        var keepGrip = new Loadout { Keep = { [grip.pName] = 1 } };
        MoveMods(true, keepGrip).Apply();
        Check(MoveMods(false, keepGrip).Total == 0 && MoveMods(true, keepGrip).Total == 0, "Loose mod Keep ignored");
        Check(modBox[0].IsEmpty() && loose[0].itemValue.Seed == 42, "Pinned grip not retrieved intact");
        loose.SetLocked(0, true);
        Check(MoveMods(false).Total == 0, "Stashed locked mod");
        loose.SetLocked(0, false);
        modBox.SetLocked(0, true);
        MoveMods(false).Apply();
        Check(loose[0].IsEmpty() && modBox[0].IsEmpty() && modBox[1].itemValue.Seed == 42, "Pinned stash lost mod or ignored lock");
        modBox.SetLocked(0, false);
        memory.Forget("Mods", grip.pName);
        loose[0] = Stack(5, 1);
        MoveMods(false).Apply();
        Check(modBox[0].count == 1 && modBox[1].count == 1 && loose[0].IsEmpty(), "Identical loose mods need separate slots");
        grip.IsQuestItem = true;
        Check(!StorageRow.StoredNames(modBox).Any(), "Quest mod visible as storage stock");
        grip.IsQuestItem = false;
        var remembered = memory.Observe("Home", new[] { names[1] }, 0, 100);
        memory.Observe("Home", Array.Empty<string>(), 30, 100);
        memory.Pin("Pinned", names[1]);
        memory.Save();
        memory = new StorageMemory(".");
        var pinned = memory.Observe("Pinned", Array.Empty<string>(), 1000, 100);
        remembered = memory.Observe("Home", Array.Empty<string>(), 129, 100);
        Check(remembered.ContainsKey(names[1]) && pinned[names[1]].Pinned, "Lost remembered or pinned home on reload");
        var supplies = Slots(12, 40, 6000);
        supplies[0] = Stack(2, 12);
        supplies.SetLocked(2, true);
        var spare = Slots(6000);
        var bag = Slots(0, 0, 0);
        bag.SetLocked(0, true);
        var keepIron = new Loadout { Keep = { [names[1]] = 6000 } };
        InventoryPlan Refill(bool backpack = true, bool keep = true) => new InventoryPlan(new StorageGrid(bag, "Bag"),
            new List<StorageGrid> {
                new StorageGrid(spare, "Spare", homes: remembered),
                new StorageGrid(supplies, "Pinned", homes: pinned)
            }, true, StashMode.Expand, backpack, keep ? keepIron : null);
        Check(Refill(false).Total == 0, "Backpack pins opened a vehicle stack");
        Check(Refill(keep: false).Lines.Count == 0, "Storage pin opened an empty slot");
        bag[1] = Stack(1, 5999);
        Check(Refill(keep: false).Lines.Single().Routes.Single().StartsWith("Pinned +1"), "Ordinary top-up ignored pin");
        bag[1] = ItemStack.Empty;
        var refill = Refill();
        Check(refill.Lines.Single().Held == 0 && refill.Total == 6000 && bag[1].IsEmpty() &&
            refill.Lines.Single().Routes.First().StartsWith("Pinned +40"), "Missing pin preview or wrong source priority");
        bag.SetLocked(1, true);
        Check(!refill.Matches(Refill()), "Accepted a changed target slot");
        bag.SetLocked(1, false);
        refill.Apply();
        Check(bag[0].IsEmpty() && bag[1].count == 6000 && bag[2].IsEmpty() && spare[0].count == 40 &&
            supplies[0].count == 12 && supplies[1].IsEmpty() && supplies[2].count == 6000 && Refill().Total == 0,
            "Restock must open one stack, skip unrelated and locked stock and stop at the limit");
        bag[1] = ItemStack.Empty;
        bag.SetLocked(1, true);
        bag.SetLocked(2, true);
        Check(Refill().Lines.Single().Note == "No compatible backpack space", "Missing full backpack warning");
        bag.SetLocked(2, false);
        Refill().Apply();
        Check(bag[2].count == 40 && spare[0].IsEmpty(), "Partial fallback from another box");
        bag[2] = ItemStack.Empty;
        Check(Refill().Lines.Single().Missing == 6000, "Missing pin had no shortage explanation");
        spare[0] = Stack(1, 5);
        var tools = new StorageGrid(supplies, "Tools (1, 2, 3)", homes: pinned);
        var other = new StorageGrid(spare, "Spare (4, 5, 6)", homes: remembered);
        var emptyBag = new StorageGrid(bag, "Bag");
        StorageRow Display(StorageGrid selected) => StorageRow.For(selected, new[] { tools, other }, emptyBag, StorageView.Contents).Single();
        Check(Display(other).Status == "Pinned to Tools (1, 2, 3)" && Display(other).Local.EmptySince.HasValue,
            "A remembered box hid the actual pin");
        Check(StorageRow.For(other, new[] { other }, emptyBag, StorageView.Remembered).Single().Status == "Remembered",
            "Exposed a destination outside accessible storage");
        var priorHome = remembered[names[1]];
        memory.Pin("Home", names[1]);
        var display = Display(other);
        Check(display.Status == "Pinned to Spare (4, 5, 6)" && display.Pins.Length == 2,
            "Show the selected destination first when multiple boxes are pinned");
        display.Index = 1;
        Check(display.Status == "Pinned to Tools (1, 2, 3)", "Could not inspect the other pin");
        Check(Refill().Lines.Count == 1 && Refill().Total == 5, "Duplicate pins requested two stacks");
        memory.Forget("Home", names[1]);
        remembered[names[1]] = priorHome;
        memory.Forget("Pinned", names[1]);
        Check(Display(other).Status == "Remembered", "Forgotten destination still shown");
        Check(Refill().Total == 5 && Refill(keep: false).Lines.Count == 0, "Forgetting a pin changed Keep");
        memory.Pin("Pinned", names[1]);
        var primary = Slots(0);
        var alternate = Slots(5900, 0);
        var old = Slots(0);
        var extra = Slots(0);
        pack = Slots(500);
        InventoryPlan Route(Action notify = null) => new InventoryPlan(new StorageGrid(pack, "Bag"),
            new List<StorageGrid> {
                new StorageGrid(extra, "Overflow", overflow: true),
                new StorageGrid(old, "Old", homes: remembered),
                new StorageGrid(alternate, "Existing"),
                new StorageGrid(primary, "Pinned", notify, pinned)
            }, false, StashMode.Overflow, true);
        try { Route(() => throw new InvalidOperationException("notification")).Apply(); throw new Exception("Missing rollback"); }
        catch (AggregateException) {}
        Check(primary[0].IsEmpty() && pack[0].count == 500, "Rollback duplicated or lost items");
        var pinnedReceipt = Route();
        pinnedReceipt.Apply();
        Check(pinnedReceipt.Lines.Single().Routes.Single().EndsWith("/   Pinned"), "Missing destination reason");
        Check(primary[0].count == 500 && alternate[0].count == 5900, "Partial stack outranked explicit pin");
        primary[0] = Stack(1, 6000);
        pack = Slots(500);
        Route().Apply();
        Check(alternate[0].count == 6000 && alternate[1].count == 400 && old[0].IsEmpty(), "Default route failed");
        pack = Slots(500);
        alternate[1] = Stack(1, 6000);
        Route().Apply();
        Check(old[0].count == 500 && extra[0].IsEmpty(), "Remembered home lost to overflow");
        memory.Observe("Home", new[] { names[1] }, 129, 100);
        memory.Observe("Home", Array.Empty<string>(), 131, 100);
        memory.Observe("Home", Array.Empty<string>(), 230, 100);
        Check(remembered.Count == 1, "Deposit did not refresh memory");
        memory.Observe("Home", Array.Empty<string>(), 231, 100);
        Check(remembered.Count == 0, "Didn't forget after threshold");
        old[0] = ItemStack.Empty;
        pack = Slots(500);
        Route().Apply();
        Check(extra[0].count == 500, "Overflow missing");
        var sourceBox = Slots(50);
        var assignedBox = Slots(0);
        var pouch = Slots(10);
        InventoryPlan RoundTrip(bool restock) => new InventoryPlan(new StorageGrid(pouch, "Backpack"),
            new List<StorageGrid> {
                new StorageGrid(sourceBox, "Source", homes: remembered),
                new StorageGrid(assignedBox, "Assigned", homes: pinned)
            }, restock, StashMode.Expand, true);
        memory.Observe("Home", new[] { names[1] }, 232, 100);
        RoundTrip(true).Apply();
        memory.Observe("Home", Array.Empty<string>(), 233, 100);
        Check(sourceBox[0].IsEmpty() && pouch[0].count == 60, "Restock did not empty original box");
        var returning = RoundTrip(false);
        returning.Apply();
        Check(assignedBox[0].count == 60 && sourceBox[0].IsEmpty() && pouch[0].IsEmpty() &&
            returning.Lines.Single().Routes.Single().Contains("Assigned +60"), "Pin lost to last restock source");
        memory.Forget("Pinned", names[1]);
        memory.Save();
        Check(new StorageMemory(".").Observe("Pinned", Array.Empty<string>(), 1001, 100).Count == 0, "Forgotten pin returned");
        pack = Slots(100, 200);
        metal = Slots(6000, 0);
        Plan().Apply();
        Check(pack[0].IsEmpty() && pack[1].IsEmpty() && metal[1].count == 300, "Split stacks fought for empty slot");
        pack = Slots(400);
        metal = Slots(5900);
        Plan().Apply();
        Check(pack[0].count == 300 && metal[0].count == 6000, "No room for remainder");
        metal = Slots(0);
        Check(Plan().Total == 0, "Stored in an unrelated empty box");
        metal = Slots(30);
        var changed = Plan();
        metal[0] = Stack(1, 26);
        Check(!changed.Matches(Plan()), "Accepted changed count");
        ItemClass.list[1].IsQuestItem = true;
        Check(Plan().Total == 0 && Plan(true).Total == 0, "Moved quest item");
        ItemClass.list[1].IsQuestItem = false;
        memory.Observe("mixed", new[] { "iron", "wood" }, 1, 10);
        memory.Pin("mixed", "iron");
        memory.ForgetLearned("mixed");
        var preserved = memory.Observe("mixed", Array.Empty<string>(), 2, 10);
        Check(preserved.Count == 1 && preserved["iron"].Pinned, "Overflow kept inferred homes or forgot pins");
        var storageTile = (TileEntityComposite)FormatterServices.GetUninitializedObject(typeof(TileEntityComposite));
        storageTile.modulesInternalOrder = Array.Empty<ITileEntityFeature>();
        var watched = Slots(20);
        watched[0].BindGridSlot(watched, 0);
        memory.Observe("watched", new[] { names[1] }, 5, 100);
        memory.Track(storageTile, watched, "watched", () =>
        {
            memory.Observe("watched", watched[0].IsEmpty() ? Array.Empty<string>() : new[] { names[1] }, 15, 100);
            memory.Save();
        });
        watched[0] = ItemStack.Empty;
        var reloaded = new StorageMemory(".");
        Check(reloaded.Observe("watched", Array.Empty<string>(), 115, 100).Count == 0, "Manual removal didn't start expiry");
        memory.Pin("watched", "iron");
        memory.Save();
        storageTile.OnDestroy();
        Check(new StorageMemory(".").Observe("watched", Array.Empty<string>(), 15, 100).Count == 0,
            "Replacement storage inherited a destroyed box's pins");
        Console.WriteLine("Stash, expansion, top-up, locks, vehicle slots, rollback, memory, pins and overflow passed.");
        Console.WriteLine("Game grid transfers, per-box reserves, locked slots, mixed fuels and rollback passed.");

        using (var writer = new System.IO.BinaryWriter(System.IO.File.Create("WorkshopLoadouts.bin")))
        {
            writer.Write(1);
            writer.Write("Old");
            writer.Write("Old");
            writer.Write(false);
            writer.Write((ushort)0);
            writer.Write(0);
        }
        Check(Loadouts.Read(".").Active.CraftMissing, "Previous loadout format lost its active selection");
        var registry = (Dictionary<string, ItemClass>)typeof(ItemClass).GetField("nameToItem",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(null);
        registry[names[1]] = ItemClass.list[1];
        var frameBelt = Slots(0,0,0,0,0,0,0,0,0,138);
        var frameBag = Slots(0);
        var builder = Loadout.Capture(new StorageGrid(frameBag, "Bag"), new StorageGrid(frameBelt, "Belt"), false);
        var presets = new Loadouts();
        presets.Name(builder, "Base repair");
        var normal = builder.Copy();
        presets.Name(normal, "Normal");
        normal.Belt[9] = normal.Belt[9].AdjustCount(10).AdjustCount(-7);
        presets.Save(".");
        presets = Loadouts.Read(".");
        builder = presets.Active;
        Check(builder.Belt[9].Count == 141 && presets.All.First().Belt[9].Count == 138 &&
            frameBelt[9].count == 138 && builder.Keep.Count == 0, "Editing a slot affected another loadout, backpack or live belt");
        Check(builder.Belt[9].AdjustCount(-200).Count == 1 && builder.Belt[9].AdjustCount(6000).Count == 6000,
            "Saved quantity escaped single stack bounds");
        var shortage = new LoadoutExchange(builder, new StorageGrid(frameBelt, "Belt"),
            new StorageGrid(frameBag, "Bag"), new List<StorageGrid>(), StashMode.Expand, name => name);
        Check(shortage.Missing[names[1]] == 3 && shortage.BeltNeeds[9] == 3, "Queue only three missing blocks");
        Check(new LoadoutReadiness(new Loadout(), frameBag.items, frameBelt.items, n => n).Summary.StartsWith("No supplies"),
            "An empty loadout should explain that it has no targets");
        LoadoutReadiness Packing() => new LoadoutReadiness(builder, frameBag.items, frameBelt.items, n => n);
        Check(!Packing().Ready && Packing().Gaps.Single().Contains("#10") && Packing().Summary.Contains("9/10"),
            "Counting proposed crafting as carried supplies");
        var deliveryOrder = new SupplyCraft { Name = names[1], Slots = { [9] = 3 } };
        frameBag[0] = Stack(1,3);
        void Equip() => deliveryOrder.Equip(builder, new StorageGrid(frameBag,"Bag"), new StorageGrid(frameBelt,"Belt"));
        frameBelt.SetLocked(9,true);
        Equip();
        Check(frameBag[0].count == 3, "Delivery ignored a new toolbelt lock");
        frameBelt.SetLocked(9,false);
        Equip();
        Check(frameBelt[9].count == 141 && frameBag[0].IsEmpty(), "Delivery missed saved slot 10");
        Check(Packing().Ready, "Ready status did not follow toolbelt delivery");
        builder.Keep[names[1]] = 10;
        Check(!Packing().Ready && Packing().Gaps.Single().Contains("Need 10"), "Belt counted for backpack");
        var refillPlan = new InventoryPlan(new StorageGrid(frameBag,"Bag"),
            new List<StorageGrid> { new StorageGrid(Slots(7),"Box") }, true, StashMode.Expand, true, builder);
        Check(refillPlan.Lines.Single().Missing == 3, "Restock did not subtract available supplies");

        var suppliesBag = Slots(3);
        var suppliesBox = Slots(1);
        var cargoGrid = Slots(8, 2);
        cargoGrid.SetLocked(1, true);
        var noBelt = Slots(0);
        var hunt = new Loadout { Name = "Hunting", Keep = { [names[1]] = 15 } };
        LoadoutExchange Pack(bool spend) => new LoadoutExchange(hunt, new StorageGrid(noBelt, "Belt"),
            new StorageGrid(suppliesBag, "Bag"), new List<StorageGrid> { new StorageGrid(suppliesBox, "Box") },
            StashMode.Expand, n => n, spend, new StorageGrid(cargoGrid, "Truck"));
        Check(Pack(true).Missing[names[1]] == 3 && Pack(false).Missing.Count == 0,
            "Prepare must use vehicle supplies before deciding whether to craft");
        var trip = Pack(false);
        Check(trip.TransferSummary == "Stashed 8. Restocked 9.", "Incorrect cargo or supply count in Prepare receipt");
        cargoGrid.SetLocked(0, true);
        try { trip.Apply(Pack(false), () => {}); throw new Exception("Stale vehicle accepted"); }
        catch (InvalidOperationException) {}
        Check(suppliesBag[0].count == 3 && suppliesBox[0].count == 1 && cargoGrid[0].count == 8, "Partial vehicle transfer");
        cargoGrid.SetLocked(0, false);
        trip.Apply(Pack(false), () => {});
        var outcome = new LoadoutOutcome(hunt, trip, new LoadoutReadiness(hunt, suppliesBag.items, noBelt.items, n => n),
            "Plan 2 queued. See Progress.", Array.Empty<SupplyCraft>(), n => n);
        Check(outcome.Message.Contains("Restocked 9 " + names[1]) && outcome.Message.Contains("1 still to fix") &&
            outcome.Details.Single().Contains("Need 3") && outcome.Packed.Last().Contains("Plan 2 queued") &&
            !outcome.Message.Contains("ready."), "Queued supplies counted as carried or hid the vehicle refill");
        var blocked = new LoadoutOutcome(hunt, trip, new LoadoutReadiness(hunt, suppliesBag.items, noBelt.items, n => n),
            "", new[] { new SupplyCraft { Name = "Stew", Summary = "Water   /   Short 3" } }, n => n);
        Check(blocked.Packed[1].Contains("Stew") && blocked.Message.Contains("Water") &&
            blocked.Details.Contains(blocked.Packed[1]), "Hidden shortage on loadout receipt");
        hunt.Keep[names[1]] = 12;
        var readyTrip = Pack(false);
        readyTrip.Apply(Pack(false), () => {});
        var readyResult = new LoadoutOutcome(hunt, readyTrip, new LoadoutReadiness(hunt, suppliesBag.items, noBelt.items, n => n),
            "", Array.Empty<SupplyCraft>(), n => n);
        Check(readyResult.Message.StartsWith("Hunting ready.") && !readyResult.Details.Any(), "Ready trip still reports a shortage");
        Check(suppliesBag[0].count == 12 && suppliesBox[0].IsEmpty() && cargoGrid[0].IsEmpty() && cargoGrid[1].count == 2,
            "Prepare failed to unload, respect locks and refill together");

        void SupplyCap()
        {
            var limits = new Loadouts();
            string item = names[1];
            var target = new Loadout();
            string focused = null;
            var picker = target.FindSupply(Enumerable.Range(1, 170).Select(i => "other" + i).Append(item), n => n, n => focused = n);
            picker.Filter(item);
            picker.Choose(0);
            Check(focused == item && target.Keep.Count == 1, "Search added the wrong supply");
            Check(target.Keep[item] == 1 && !target.Limits.Contains(item), "Add should start a refill target of one");
            target.Keep[item] = 20000;
            limits.Name(target, "Money");
            limits.Save(".");
            limits = Loadouts.Read(".");
            var bag = Slots(6000, 6000, 4265, 0);
            var box = Slots(5000, 0);
            var bar = Slots(0);
            LoadoutReadiness Ready() => new LoadoutReadiness(limits.Active, bag.items, bar.items, n => n);
            LoadoutExchange Prepare() => new LoadoutExchange(limits.Active, new StorageGrid(bar, "Belt"),
                new StorageGrid(bag, "Bag"), new List<StorageGrid> { new StorageGrid(box, "Box", general: true) }, StashMode.Expand, n => n);
            Check(!Ready().Ready && Prepare().Changes > 0, "Existing Carry target lost its refill");
            Check(limits.Active.SetLimit(item, true) && !limits.Active.SetLimit(item, true), "Up to toggled on repeated choice");
            Check(Loadout.Quantity("20000", 1, 1, int.MaxValue) == 20000 && Loadout.Quantity("0", 5, 1, 10) == 1 &&
                Loadout.Quantity("20000", 1, 1, 10) == 10 && Loadout.Quantity("1", 3, 2, 10) == 2 &&
                Loadout.Quantity("", 5, 1, 10) == 5, "Typed quantities lost bounds or deleted a target");
            var copy = limits.Active.Copy();
            copy.FindSupply(Array.Empty<string>(), n => n, n => focused = n).Choose(0);
            Check(copy.Limits.Contains(item) && copy.Keep[item] == 20000, "Finding a saved item changed its target");
            var undo = copy.RemoveSupply(item);
            Check(!copy.Limits.Contains(item) && !copy.Keep.ContainsKey(item), "Remove left a supply or cap");
            undo();
            Check(copy.Keep[item] == 20000 && copy.Limits.Contains(item), "Undo lost the quantity cap");
            limits.Name(limits.Active.Copy(), "Trade");
            Check(limits.All[0].SetLimit(item, false) && !limits.All[0].SetLimit(item, false), "Carry toggled off");
            limits.Save(".");
            limits = Loadouts.Read(".");
            Check(Ready().Ready && Prepare().Changes == 0 && !limits.All[0].Limits.Contains(item) && limits.All[0].Keep[item] == 20000,
                "Saved cap requested a refill or changed original loadout");
            box[0] = ItemStack.Empty;
            Check(Prepare().Missing.Count == 0, "Cap requested crafting");
            bag[3] = Stack(1, 4000);
            bag.SetLocked(0, true);
            Check(Ready().Gaps.Single().Contains("265"), "Cap missed excess");
            var preview = Prepare();
            Check(box[0].IsEmpty() && preview.Changes > 0, "Cap preview changed real inventory");
            preview.Apply(Prepare(), () => {});
            Check(Ready().Ready && InventoryPlan.Available(bag.items, item) == 20000 && box[0].count == 265 &&
                bag[0].count == 6000, "Cap failed to stash only excess");
            bag = Slots(6000, 6000, 6000, 2265);
            box = Slots(6000);
            Check(!Ready().Ready && Prepare().Changes == 0, "Full storage lost excess");
        }
        SupplyCap();

        var belt = Slots(5, 0);
        belt[1] = Stack(2, 1);
        var gear = Slots(10, 20, 0);
        gear.SetLocked(0, true);
        var locker = Slots(6000, 6000, 0);
        var book = new Loadouts();
        Loadout Capture(bool locked) => Loadout.Capture(new StorageGrid(gear, "Bag"), new StorageGrid(belt, "Belt"), locked);
        book.Name(Capture(false), "Travel");
        Check(book.Active.Keep[names[1]] == 30, "Capture lost duplicate supplies");
        book.Name(Capture(true), "Mining");
        Check(book.Active.Keep[names[1]] == 10 && book.Active.Belt.Length == 2, "Locked capture");
        var mining = book.Active;
        book.Name(mining.Copy(), "Spare");
        book.Active.Keep[names[1]] = 0;
        book.Active = mining;
        mining.CraftMissing = false;
        book.Save(".");
        book = Loadouts.Read(".");
        Check(!book.Active.CraftMissing && book.Active.Name == "Mining" && book.Active.Keep[names[1]] == 10 &&
            book.Active.Belt[1].Name == names[2], "Active loadout did not survive a save");
        InventoryPlan Supplies(bool restock) => new InventoryPlan(new StorageGrid(gear, "Bag"),
            new List<StorageGrid> { new StorageGrid(locker, "Supplies") }, restock, StashMode.Expand, true, book.Active);
        Supplies(false).Apply();
        Check(gear[0].count == 10 && gear[1].IsEmpty() && locker[2].count == 20, "Stash exceeded Keep");
        var originalGear = gear;
        gear = Slots(6, 4);
        var packed = new LoadoutReadiness(book.Active, gear.items, belt.items, n => n);
        Check(packed.Ready && packed.Summary.Contains("Supplies 1/1"), "Split Keep stacks are ready");
        var combine = Supplies(false);
        Check(combine.Total == 0 && combine.Combined == 4 && gear[0].count == 6 && gear[1].count == 4 &&
            combine.Lines[1].Routes.Single().Contains("Stack 10"), "Keep-only preview must show the merge without writing");
        gear.SetLocked(0, true);
        Check(!combine.Matches(Supplies(false)) && Supplies(false).Combined == 0, "Merged into a locked slot");
        gear.SetLocked(0, false);
        gear.SetLocked(1, true);
        Check(Supplies(false).Combined == 0, "Merged from a locked slot");
        gear.SetLocked(1, false);
        combine.Apply();
        Check(combine.StashReceipt() == "Combined 4 in backpack. 1 backpack slot freed." &&
            gear[0].count == 10 && gear[1].IsEmpty() && locker[2].count == 20 && Supplies(false).Combined == 0,
            "Keep 10 should consolidate 6 and 4 without touching storage");
        gear = Slots(8, 4);
        Supplies(false).Apply();
        Check(gear[0].count == 10 && gear[1].IsEmpty() && locker[2].count == 22, "Stash excess before combining");
        gear = Slots(5000, 2000);
        book.Active.Keep[names[1]] = 7000;
        Supplies(false).Apply();
        Check(gear[0].count == 6000 && gear[1].count == 1000, "Keep merge exceeded stack capacity");
        gear = originalGear;
        book.Active.Keep[names[1]] = 6030;
        Supplies(true).Apply();
        Check(gear[0].count == 6000 && gear[1].count == 30 && gear[2].IsEmpty(), "Restock missed multi-stack Keep");
        book.Active.Keep[names[1]] = 6014;
        Supplies(false).Apply();
        Check(gear[1].count == 14, "Stash did not split the excess");

        LoadoutExchange Exchange() => new LoadoutExchange(book.Active, new StorageGrid(belt, "Belt"),
            new StorageGrid(gear, "Backpack"), new List<StorageGrid> { new StorageGrid(locker, "Box") },
            StashMode.Expand, name => name, durability: _ => 100);
        belt[0] = Stack(2, 1);
        belt[1] = Stack(1, 5);
        Exchange().Apply(Exchange(), () => book.Save("."));
        Check(belt[0].itemValue.type == 1 && belt[1].itemValue.type == 2, "Toolbelt swap");
        belt[1] = ItemStack.Empty;
        Check(Exchange().Blocker == null && Exchange().Preview.Any(line => line.Contains(names[2])),
            "A missing toolbelt supply must explain the gap without blocking other goals");

        book.Active.CraftMissing = true;
        Check(Exchange().BeltNeeds[1] == 1, "Missing toolbelt stack was not sent for recipe lookup");
        belt[0] = ItemStack.Empty;
        belt[1] = Stack(2, 1);
        var movedBelt = Capture(false);
        book.Name(movedBelt, "Second slot");
        belt[0] = belt[1];
        belt[1] = ItemStack.Empty;
        Exchange().Apply(Exchange(), () => book.Save("."));
        Check(belt[0].IsEmpty() && belt[1].itemValue.type == 2, "Earlier empty assignment hid a required item");
        belt[0] = Stack(2, 1);
        locker = Slots(6000);
        locker[0] = Stack(3, 6000);
        gear = Slots(6000);
        Check(Exchange().Blocker?.Contains("Make room") == true && belt[0].count == 1,
            "Full inventory discarded displaced equipment");

        var tool = ItemClass.list[4];
        tool.Stacknumber = new DataItem<int>(1);
        tool.Effects = (MinEffectController)FormatterServices.GetUninitializedObject(typeof(MinEffectController));
        var group = (MinEffectGroup)FormatterServices.GetUninitializedObject(typeof(MinEffectGroup));
        group.OwnerTiered = true;
        tool.Effects.EffectGroups = new List<MinEffectGroup> { group };
        tool.RepairTools = new XMLData.Item.ItemData.DataItemArrayRepairTools(new[] { new DataItem<string>(names[3]) });
        ItemClass.list[3].RepairAmount = new DataItem<int>(50);
        registry[names[3]] = ItemClass.list[3];
        ItemStack Tool(ushort quality)
        {
            var stack = Stack(4, 1);
            stack.itemValue.Quality = quality;
            stack.itemValue.Seed = quality;
            foreach (string field in new[] { "modifications", "cosmeticMods" })
                typeof(ItemValue).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public).SetValue(stack.itemValue, new[] { ItemValue.None });
            return stack;
        }
        belt = Slots(0);
        belt[0] = Tool(4);
        registry[names[4]] = tool;
        Check(SavedItem.Capture(belt[0]).AdjustCount(10).Count == 1, "Quality tool quantity changed");
        belt[0].itemValue.SetModification(0, Stack(1, 1).itemValue);
        belt[0].itemValue.SetCosmeticMod(0, Stack(2, 1).itemValue);
        gear = Slots(0);
        locker = Slots(0, 0);
        locker[0] = Tool(6);
        locker[0].itemValue.UseTimes = 50.5f;
        locker[1] = Stack(3, 1);
        book.Name(Capture(false), "Tools");
        LoadoutExchange WithoutSpend() => new LoadoutExchange(book.Active, new StorageGrid(belt, "Belt"),
            new StorageGrid(gear, "Bag"), new List<StorageGrid> { new StorageGrid(locker, "Box") },
            StashMode.Expand, n => n, false);
        WithoutSpend().Apply(WithoutSpend(), () => {});
        Check(belt[0].itemValue.Quality == 4 && locker[1].count == 1, "Prepared an upgrade without permission");
        void StashEquipment()
        {
            var bag = Slots(0, 0, 0, 0);
            bag[0] = belt[0].Clone();
            bag[1] = Tool(4);
            bag[1].itemValue.Seed = 123;
            bag[1].itemValue.UseTimes = 42.5f;
            bag[1].itemValue.Meta = 17;
            bag[1].itemValue.SelectedAmmoTypeIndex = 2;
            bag[1].itemValue.SetModification(0, Stack(1, 1).itemValue);
            bag[1].itemValue.SetCosmeticMod(0, Stack(2, 1).itemValue);
            bag[2] = Tool(3);
            bag[3] = Tool(6);
            bag.SetLocked(3, true);
            var weapons = Slots(0, 0);
            weapons.SetLocked(0, true);
            var special = Slots(0);
            var extra = Slots(0);
            var other = Slots(0, 0);
            other[0] = Tool(2);
            var pins = new Dictionary<string, Home>();
            InventoryPlan Preview(StorageGrid box, StashMode mode = StashMode.Expand) =>
                new InventoryPlan(new StorageGrid(bag, "Bag"), new List<StorageGrid> { box }, false, mode, true, book.Active);
            var regular = new StorageGrid(extra, "Box");
            var unmatched = Preview(regular);
            Check(unmatched.Total == 0 && unmatched.CanUseGeneral(regular), "Spare gear could not start general storage");
            Check(Preview(new StorageGrid(other, "Matching")).Lines[1].Routes.Single().Contains("Matching item") &&
                Preview(new StorageGrid(extra, "Learned", homes: new Dictionary<string, Home> { [names[4]] = new Home() }))
                    .Lines[1].Routes.Single().Contains("Remembered"), "Equipment ignored matching or remembered boxes");
            Check(Preview(new StorageGrid(extra, "Overflow", overflow: true)).Total == 0 &&
                Preview(new StorageGrid(extra, "Overflow", overflow: true), StashMode.Overflow).Total == 1,
                "Equipment ignored overflow mode");
            StorageGrid General() => new StorageGrid(extra, "Box", general: true);
            Check(Preview(General(), StashMode.TopUp).Total == 0 && Preview(General()).Total == 1,
                "Equipment needs a new slot");
            var loot = Slots(0);
            loot[0] = bag[1].Clone();
            Diagnostics.TransferBackpack(InventoryAction.Stash, new StorageGrid(loot, "Bag"),
                new List<StorageGrid> { General() }, StashMode.Expand, book.Active, name => name, null, null);
            Check(loot[0].IsEmpty() && extra[0].itemValue.Meta == 17 && extra[0].itemValue.GetModification(0).type == 1 &&
                StorageRow.StoredNames(extra).Single() == names[4], "Quick Stash failed to store a loaded, modified weapon");
            InventoryPlan DepositEquipment() =>
                new InventoryPlan(new StorageGrid(bag, "Bag"), new List<StorageGrid> {
                    new StorageGrid(weapons, "Weaponry", stashCategory: _ => "Weapons"),
                    new StorageGrid(special, "Special", homes: pins)
                }, false, StashMode.Expand, true, book.Active);
            tool.IsQuestItem = true;
            Check(DepositEquipment().Total == 0 && !StorageRow.StoredNames(bag).Any(), "Quest item became eligible");
            tool.IsQuestItem = false;
            var limited = DepositEquipment();
            Check(limited.Total == 1 && limited.Lines[2].Note.Contains("No free") &&
                limited.Lines[0].Note == "Carry for Tools" && limited.Lines[3].Note == "Locked slot",
                "Did not respect loadout, locked slots or available equipment space");
            pins[names[4]] = new Home { Pinned = true };
            var preview = DepositEquipment();
            Check(preview.Total == 2 && preview.Lines[1].Routes.Single().Contains("Pinned") &&
                preview.Lines[2].Routes.Single().Contains("Weapons"), "Item pin lost priority over category");
            bag[1].itemValue.Meta = 16;
            Check(!preview.Matches(DepositEquipment()), "Accepted changed loaded ammunition");
            bag[1].itemValue.Meta = 17;
            preview.Apply();
            var saved = special[0].itemValue;
            Check(saved.Quality == 4 && saved.Seed == 123 && saved.UseTimes == 42.5f && saved.Meta == 17 &&
                saved.SelectedAmmoTypeIndex == 2 && saved.GetModification(0).type == 1 && saved.GetCosmeticMod(0).type == 2 &&
                weapons[0].IsEmpty() && weapons[1].itemValue.Quality == 3 &&
                bag[1].IsEmpty() && bag[2].IsEmpty() && bag[0].itemValue.Seed == 4 && bag[3].itemValue.Quality == 6,
                "Stashing lost equipment state or moved reserved gear");
            Console.WriteLine("Equipment stash passed exact loadout, pins, categories, locks, mods, dye and ammunition.");
        }
        StashEquipment();

        void StashParts()
        {
            ItemClass.list = ItemClass.list.Concat(new ItemClass[2]).ToArray();
            void Register(int type, string name, params string[] groups)
            {
                var part = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
                part.pName = name;
                part.Stacknumber = new DataItem<int>(1);
                part.Groups = groups;
                ItemClass.list[type] = registry[name] = part;
            }
            Register(6, "smallEngine", "Resources");
            Register(7, "carBattery", "Resources", "Chemicals");
            ItemClass.list[7].Effects = tool.Effects;
            var haul = Slots(0, 0, 0);
            haul[0] = Stack(6, 1);
            haul[1] = Stack(7, 1);
            haul[1].itemValue.UseTimes = 88.5f;
            haul[1].itemValue.Seed = 91;
            haul[1].itemValue.Quality = 5;
            haul[2] = Stack(6, 1);
            var cargo = Slots(0, 0);
            cargo[0] = Stack(6, 1);
            cargo[1] = Stack(6, 1);
            var crate = Slots(0, 0);
            var pins = new StorageMemory(".");
            Dictionary<string, Home> PartsPins() => new StorageMemory(".").Observe("Parts", Array.Empty<string>(), 1, 100);
            InventoryPlan CargoPlan() => new InventoryPlan(new StorageGrid(cargo, "Bike"),
                new List<StorageGrid> { new StorageGrid(crate, "Parts", homes: PartsPins()) }, false, StashMode.Expand, false);
            var pending = CargoPlan().Lines[0];
            var missing = pending.PinItem;
            Check(missing != null && new StorageGrid(crate, "Parts").CanPin(pending) &&
                !new StorageGrid(crate, "Drop", overflow: true).CanPin(pending), "Check available pin destinations");
            crate.SetLocked(0, true);
            crate.SetLocked(1, true);
            try
            {
                new StorageGrid(crate, "Parts").PinForStash(pins, "Parts", new[] { pending });
                throw new Exception("Pinned to a box locked since preview");
            }
            catch (InvalidOperationException) {}
            Check(PartsPins().Count == 0, "Saved a rejected pin");
            crate.SetLocked(0, false);
            crate.SetLocked(1, false);
            new StorageGrid(crate, "Parts").PinForStash(pins, "Parts", new[] { pending });
            var deposit = CargoPlan();
            Check(deposit.Total == 2 && crate[0].IsEmpty() && !cargo[0].IsEmpty(), "Pinning must only preview");
            deposit.Apply();
            Check(deposit.StashReceipt() == "Stashed 2 items. 2 vehicle slots freed." && cargo[0].IsEmpty() &&
                cargo[1].IsEmpty() && !crate[1].IsEmpty(), "Vehicle stash reported the wrong slots");
            var parts = Slots(0, 0, 0, 0, 0);
            parts[0] = Stack(6, 1);
            parts[1] = Stack(7, 1);
            parts[1].itemValue.Quality = 2;
            parts.SetLocked(2, true);
            var bin = Slots(0);
            var routes = new Dictionary<string, Home>();
            InventoryPlan StashPartsPlan(StashMode mode, bool route = false) =>
                new InventoryPlan(new StorageGrid(haul, "Bag"), new List<StorageGrid> {
                    new StorageGrid(parts, "Parts"),
                    new StorageGrid(bin, "Workshop", homes: routes, stashCategory: _ => route ? "Resources" : null)
                }, false, mode, true, book.Active);
            Check(StorageRow.StoredNames(haul).Distinct().Count() == 2 &&
                StorageRow.StoredNames(parts).SequenceEqual(new[] { "smallEngine", "carBattery" }),
                "Single-slot resources missing from Storage");
            var top = StashPartsPlan(StashMode.TopUp);
            Check(top.Total == 0 && top.Lines.All(r => r.Note.Contains("Allow new stacks")), "Top up offered a single-slot move");
            var ordinary = StashPartsPlan(StashMode.Expand);
            Check(ordinary.Total == 2 && ordinary.Lines[2].Note.Contains("No free") &&
                ordinary.Lines[0].Routes.Single().Contains("Matching item"), "Wrong parts capacity");
            Check(StashPartsPlan(StashMode.Expand, true).Lines[0].Routes.Single().Contains("Category"),
                "Category did not override a matching engine");
            routes["smallEngine"] = new Home { Pinned = true };
            var move = StashPartsPlan(StashMode.Expand);
            Check(move.Lines[0].Routes.Single().Contains("Pinned") && move.Total == 3, "Engine pin ignored");
            move.Apply();
            Check(haul.items.All(s => s.IsEmpty()) && bin[0].itemValue.type == 6 && parts[2].IsEmpty() &&
                parts[1].itemValue.Quality == 2 && parts[3].itemValue.Quality == 5 && parts[3].itemValue.Seed == 91 &&
                parts[3].itemValue.UseTimes == 88.5f && parts[4].itemValue.type == 6,
                "Stash overwrote an existing part, merged engines or lost battery state");
            var spares = Slots(0, 0, 0);
            StorageOrganization SortParts() => new StorageOrganization(new[] {
                new StorageGrid(parts, "Parts"), new StorageGrid(spares, "Spares", stashCategory: _ => "Resources")
            }, new CategoryFilter(new ItemCategories("."), ItemCategories.All));
            var sortParts = SortParts();
            parts[3].itemValue.UseTimes = 80;
            Check(!SortParts().Apply(sortParts), "Accepted a changed battery");
            SortParts().Apply(SortParts());
            var battery = spares.items.Single(s => s.itemValue.Seed == 91).itemValue;
            Check(battery.Quality == 5 && battery.UseTimes == 80 && battery.type == 7 &&
                spares.items.Count(s => s.itemValue.type == 6) == 1 &&
                parts.items.Count(s => !s.IsEmpty()) == 1 && parts[4].itemValue.type == 6 && SortParts().Waiting == 1,
                "Organizing changed a battery or lost an engine when storage filled");
            Console.WriteLine("Engines and batteries passed single-slot routing, locks and condition preservation.");
        }
        StashParts();
        locker[0].itemValue.UseTimes = 49.9f;
        Check(Exchange().Preview.Any(line => line.Contains("Upgrade #")) &&
            !Exchange().Preview.Any(line => line.Contains("Spend")), "Minor wear charged for a replacement");
        locker[0].itemValue.UseTimes = 50.5f;
        var capturedTool = belt[0].Clone();
        belt[0] = Tool(5);
        Check(Exchange().Blocker == null && Exchange().Changes == 0 && book.Active.Belt[0].Quality == 4,
            "Better equipped tool blocked preparation or silently changed the belt");
        void CheckBackpackUpdate()
        {
            var presets = new Loadouts();
            var target = new Loadout { Belt = new[] { SavedItem.Capture(capturedTool) },
                CraftMissing = false, Upgrades = false };
            target.Keep[names[1]] = 500;
            target.SetLimit(names[1], true);
            target.Keep[names[3]] = 30;
            target.PinEquipment(SavedItem.Capture(Tool(2)));
            presets.Name(target, "Base Work");
            var pack = Slots(22, 0, 0, 0);
            pack[1] = Stack(2, 6);
            pack[2] = Stack(2, 8);
            pack.SetLocked(2, true);
            pack[3] = Tool(5);
            StorageGrid BagNow() => new StorageGrid(pack, "Bag");
            var update = new BackpackUpdate(target, BagNow(), n => n);
            Check(update.Added == 1 && update.Removed == 1 && update.Rows.Count == 4 &&
                update.Rows[0].Name == names[3] && update.Rows[1].Rule == "Carry 14" &&
                update.Rows.Any(r => r.Rule == "Up to 500") && target.Keep.ContainsKey(names[3]) &&
                !target.Keep.ContainsKey(names[2]), "Review changed supplies or missed the locked stack");
            pack[1] = Stack(2, 7);
            Check(!update.Apply(target, BagNow(), () => throw new Exception("Saved stale plan")), "Accepted changed backpack");
            pack[1] = Stack(2, 6);
            try { update.Apply(target, BagNow(), () => throw new System.IO.IOException()); throw new Exception("Ignored save failure"); }
            catch (System.IO.IOException) {}
            Check(target.Keep.ContainsKey(names[3]) && !target.Keep.ContainsKey(names[2]), "Failed update changed supplies");
            Check(update.Apply(target, BagNow(), () => presets.Save(".")), "Could not apply backpack update");
            var loaded = Loadouts.Read(".").Active;
            Check(loaded.Keep[names[1]] == 500 && loaded.Limits.Contains(names[1]) && loaded.Keep[names[2]] == 14 &&
                !loaded.Keep.ContainsKey(names[3]) && loaded.Equipment[names[4]].Specific.Single().Quality == 2 &&
                loaded.Belt.Single().Quality == 4 && !loaded.CraftMissing && !loaded.Upgrades &&
                pack[1].count == 6 && pack[2].count == 8 && pack[3].itemValue.Quality == 5 &&
                !new BackpackUpdate(loaded, BagNow(), n => n).Changed, "Update overwrote settings, moved items or failed to persist");
            pack[3] = ItemStack.Empty;
            var remove = new BackpackUpdate(loaded, BagNow(), n => n);
            remove.Apply(loaded, BagNow(), () => {});
            pack[3] = Tool(5);
            var add = new BackpackUpdate(loaded, BagNow(), n => n);
            add.Apply(loaded, BagNow(), () => {});
            Check(loaded.Equipment[names[4]].Specific.Single().Quality == 5, "New equipment did not capture the carried tool");
            pack = Slots(0);
            var clear = new BackpackUpdate(loaded, BagNow(), n => n);
            Check(clear.Removed == 3 && clear.Apply(loaded, BagNow(), () => {}) && loaded.SupplyCount == 0 &&
                loaded.Limits.Count == 0 && loaded.Belt.Length == 1, "Empty backpack changed belt or retained stale targets");
            Console.WriteLine("Backpack update passed review, stale preview, rollback, equipment, limits and empty bag.");
        }
        CheckBackpackUpdate();
        void CheckSuggestions()
        {
            var tools = Slots(0, 0);
            tools[0] = capturedTool.Clone();
            tools[1] = Tool(2);
            var pack = Slots(0, 0);
            var loadouts = new Loadouts();
            loadouts.Name(Loadout.Capture(new StorageGrid(pack, "Bag"), new StorageGrid(tools, "Belt"), false), "Site");
            var other = loadouts.Active.Copy();
            tools[1] = Tool(3);
            pack[0] = Tool(6);
            pack[1] = Stack(1, 1);
            BeltUpgrades Review() => new BeltUpgrades(loadouts.Active, tools, pack);
            var both = Review();
            var stashBox = Slots(0, 0, 0);
            stashBox[0] = Stack(3, 5);
            loadouts.Active.Keep[names[3]] = 5;
            var mixed = new LoadoutExchange(loadouts.Active, new StorageGrid(tools, "Belt"),
                new StorageGrid(pack, "Bag"), new List<StorageGrid> { new StorageGrid(stashBox, "Box", general: true) },
                StashMode.Expand, n => n, durability: _ => 100);
            Check(mixed.Blocker == null && mixed.Restocked.Count == 1 && mixed.EquipmentChanges.Count == 0 &&
                !mixed.Preview.Any(x => x.StartsWith("Bag #1 ")), "Suggestion blocked restock or stashed the upgrade");
            Check(both.Offers.Count == 2 && both.Offers[1].Equipped && both.Offers[0].Source == 0, "Missing carried upgrades");
            pack[0].itemValue.SetModification(0, Stack(2, 1).itemValue);
            Check(Review().Offers.Single().Equipped, "Offered to replace installed mods");
            pack[0] = Tool(6);
            pack.SetLocked(0, true);
            Check(Review().Offers.Single().Equipped, "Locked backpack item offered");
            try { both.Apply(Review(), () => {}); throw new Exception("Accepted stale gear"); }
            catch (InvalidOperationException) {}
            pack.SetLocked(0, false);
            try { both.Apply(Review(), () => throw new System.IO.IOException()); throw new Exception("Ignored save failure"); }
            catch (AggregateException) {}
            Check(Review().Offers.Count == 2 && tools[0].itemValue.HasMods() && !pack[0].itemValue.HasMods() &&
                loadouts.Active.Belt[1].Quality == 2, "Failed upgrade lost gear or changed pins");
            both.Apply(Review(), () => loadouts.Save("."), both.Offers[1], true);
            loadouts = Loadouts.Read(".");
            Check(Review().Offers.Single().Slot == 0 && loadouts.Active.Belt[1].Quality == 2, "Skip did not persist");
            tools[1] = Tool(5);
            var changed = Review();
            Check(changed.Offers.Count == 2, "Skipped one tool and missed the next");
            changed.Apply(Review(), () => loadouts.Save("."), changed.Offers[1]);
            Check(loadouts.Active.Belt[1].Quality == 5 && loadouts.Active.Belt[0].Quality == 4 &&
                tools[0].itemValue.Quality == 4 && pack[0].itemValue.Quality == 6, "Single update touched another slot");
            tools[1] = Tool(6);
            pack[0].itemValue.Seed = 99;
            Review().Apply(Review(), () => loadouts.Save("."));
            loadouts = Loadouts.Read(".");
            Check(loadouts.Active.Belt[0].Seed == 99 && loadouts.Active.Belt[1].Quality == 6 &&
                tools[0].itemValue.HasMods() && tools[0].itemValue.HasCosmetics() &&
                pack[0].itemValue.Quality == 4 && !pack[0].itemValue.HasMods() && !pack[0].itemValue.HasCosmetics() &&
                pack[1].count == 1 && other.Belt[0].Quality == 4 && Review().Offers.Count == 0, "Bulk upgrade lost parts or changed other targets");
            Console.WriteLine("Belt upgrades passed equipped, backpack, bulk, decline, stale slots and rollback.");
        }
        CheckSuggestions();
        belt[0] = capturedTool;
        Check(Exchange().Preview.Any(x => x.Contains("Repair needs 2")) && Exchange().Changes == 0,
            "Short repair spent materials or lost original");
        locker[1] = Stack(3, 3);
        book.Active.Upgrades = false;
        Check(Exchange().Changes == 0, "Upgrade toggle ignored");
        book.Active.Upgrades = true;
        locker[0].itemValue.SetModification(0, Stack(2, 1).itemValue);
        Check(Exchange().Changes == 0, "Stripped an occupied upgrade");
        locker[0].itemValue.SetModification(0, ItemValue.None);
        var mods = typeof(ItemValue).GetField("modifications", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        mods.SetValue(locker[0].itemValue, Array.Empty<ItemValue>());
        Check(Exchange().Changes == 0, "Upgraded without space for the original mod");
        mods.SetValue(locker[0].itemValue, new[] { ItemValue.None });
        var upgrade = Exchange();
        Check(upgrade.Preview.Any(x => x.Contains("Spend 2")) && belt[0].itemValue.HasMods() &&
            locker[0].itemValue.UseTimes == 50.5f && locker[1].count == 3, "Repair preview changed live items");
        locker.SetLocked(1, true);
        try { upgrade.Apply(Exchange(), () => {}); throw new Exception("Accepted locked repair supplies"); }
        catch (InvalidOperationException) {}
        locker.SetLocked(1, false);
        try { Exchange().Apply(Exchange(), () => throw new Exception("save failed")); throw new Exception("Missing rollback"); }
        catch (AggregateException) {}
        Check(belt[0].itemValue.Quality == 4 && belt[0].itemValue.HasMods() && belt[0].itemValue.HasCosmetics() &&
            locker[0].itemValue.UseTimes == 50.5f && locker[1].count == 3 && book.Active.Belt[0].Quality == 4,
            "Failed save did not roll back repair and equipment");
        Exchange().Apply(Exchange(), () => book.Save("."));
        book = Loadouts.Read(".");
        Check(belt[0].itemValue.Quality == 6 && belt[0].itemValue.UseTimes == 0 && belt[0].itemValue.GetModification(0).type == 1 &&
            belt[0].itemValue.GetCosmeticMod(0).type == 2 && locker[0].itemValue.Quality == 4 &&
            !locker[0].itemValue.HasMods() && !locker[0].itemValue.HasCosmetics() && locker[1].count == 1 &&
            Exchange().Changes == 0 && Exchange().Blocker == null, "Upgrade, mod transfer, repair or repeat apply failed");
        LoadoutReadiness Condition() => new LoadoutReadiness(book.Active, gear.items, belt.items, n => n, _ => 100);
        belt[0].itemValue.UseTimes = 49.9f;
        Check(Condition().Ready && Exchange().Changes == 0, "Minor wear spent repair materials");
        belt[0].itemValue.UseTimes = 50;
        book.Active.Upgrades = false;
        Check(Condition().Ready && Exchange().Changes == 0, "Disabled repairs prevented readiness");
        book.Active.Upgrades = true;
        Check(!Condition().Ready && Condition().Summary.Contains("Belt 0/1") &&
            Condition().Gaps.Single().Contains("Repair"), "Worn saved tool counted as ready");
        belt.SetLocked(0, true);
        Check(Exchange().Changes == 0 && Exchange().RepairIssue.Contains("locked"), "Locked tool repair not explained");
        belt.SetLocked(0, false);
        locker.SetLocked(1, true);
        Check(Exchange().Changes == 0 && Exchange().RepairIssue.Contains("Repair needs 1 " + names[3] + ", have 0"),
            "Unavailable repair materials not explained");
        locker.SetLocked(1, false);
        var repair = Exchange();
        Check(repair.Changes > 0 && repair.RepairIssue == null && repair.Preview.Any(line => line.Contains("Spend 1")) && locker[1].count == 1 &&
            belt[0].itemValue.UseTimes == 50, "Repair at half wear must wait for confirmation");
        repair.Apply(Exchange(), () => book.Save("."));
        Check(Condition().Ready && belt[0].itemValue.UseTimes == 0 && locker[1].IsEmpty() && Exchange().Changes == 0,
            "Current tool should repair exactly once at half wear");
        var repairResult = new LoadoutOutcome(book.Active, repair, Condition(), "", Array.Empty<SupplyCraft>(), n => n);
        Check(repairResult.Packed.Any(line => line.Contains("Toolbelt #1") && line.Contains("Less wear")),
            "Repair-only loadout reported no work");
        // Select a particular stored tool while keeping the everyday belt.
        book = new Loadouts();
        book.Name(new Loadout(), "Construction");
        gear = Slots(0);
        locker = Slots(0, 0, 0);
        locker[0] = Tool(2);
        locker[0].itemValue.SetModification(0, Stack(1, 1).itemValue);
        locker[0].itemValue.UseTimes = 35;
        locker[1] = Tool(1);
        var toolPicker = book.Active.FindSupply(Array.Empty<string>(), n => n, _ => {},
            new[] { (locker[0], "Box #1"), (locker[1], "Box #2") });
        toolPicker.Filter("Q2");
        Check(toolPicker.Matches.Length == 1 && toolPicker.Labels[toolPicker.Matches[0]].Contains("Box #1"), "Cannot find specific equipment");
        toolPicker.Choose(0);
        book.Save(".");
        book = Loadouts.Read(".");
        Check(!Condition().Ready && book.Active.Equipment[names[4]].Specific.Single().Quality == 2, "Lost saved backpack tool");
        locker.SetLocked(0, true);
        Check(Exchange().Changes == 0, "Took a locked tool or substituted another");
        locker.SetLocked(0, false);
        gear[0] = Stack(3, 6000);
        gear.SetLocked(0, true);
        Check(Exchange().Preview.Any(line => line.Contains("Free a backpack slot")), "Full bag swallowed tool");
        gear.SetLocked(0, false);
        gear[0] = ItemStack.Empty;
        var shown = Exchange();
        shown.Preview.Add("Hand craft 135 Building Blocks");
        var refreshed = Exchange();
        refreshed.Preview.Add("Station craft 135 Building Blocks");
        try { shown.Apply(refreshed, () => {}); throw new Exception("Applied changed preview"); }
        catch (LoadoutExchange.PreviewChanged error)
        {
            Check(error.Message.Contains("Nothing moved") && error.Message.Contains("Station craft") && gear[0].IsEmpty() && !locker[0].IsEmpty(), "Changed craft unexplained or spent");
        }
        var confirmed = Exchange();
        confirmed.Preview.Add("Station craft 135 Building Blocks");
        refreshed.Apply(confirmed, () => book.Save("."));
        Check(Condition().Ready && gear[0].itemValue.HasMods() && gear[0].itemValue.UseTimes == 35 &&
            locker[0].IsEmpty() && belt[0].itemValue.Quality == 6 && Exchange().Changes == 0,
            "Backpack tool changed, displaced belt or duplicated");
        Check(Capture(false).Equipment.ContainsKey(names[4]), "Backpack capture missed equipment");
        var destination = new StorageGrid(locker, "Box", general: true);
        Check(new InventoryPlan(new StorageGrid(gear, "Bag"), new List<StorageGrid> { destination },
            false, StashMode.Expand, true, book.Active).Total == 0, "Stash took saved tool");
        locker[0] = Tool(4);
        locker[0].itemValue.UseTimes = 50;
        locker[2] = Stack(3, 1);
        try { Exchange().Apply(Exchange(), () => throw new Exception("save failed")); throw new Exception("Missing rollback"); }
        catch (AggregateException) {}
        Check(gear[0].itemValue.Quality == 2 && locker[2].count == 1 && Condition().Ready, "Equipment rollback failed");
        Exchange().Apply(Exchange(), () => book.Save("."));
        book = Loadouts.Read(".");
        Check(gear[0].itemValue.Quality == 4 && gear[0].itemValue.HasMods() && gear[0].itemValue.UseTimes == 0 &&
            locker[2].IsEmpty() && Condition().Ready, "Backpack upgrade or repair failed");
        book.Active.RemoveSupply(names[4]);
        Check(!book.Active.Configured && !gear[0].IsEmpty(), "Remove must only clear the target");
        void SpecialistEquipment()
        {
            // Version 4 stored one specific item per equipment type.
            using (var writer = new System.IO.BinaryWriter(System.IO.File.Create("WorkshopLoadouts.bin")))
            {
                writer.Write(4);
                writer.Write("Old");
                writer.Write("Old");
                writer.Write(false);
                writer.Write(true);
                writer.Write((ushort)0);
                writer.Write(0);
                writer.Write((ushort)1);
                writer.Write(names[4]);
                writer.Write((ushort)2);
                writer.Write((ushort)2);
            }
            book = Loadouts.Read(".");
            gear = Slots(0, 0);
            locker = Slots(0, 0, 0, 0);
            locker[0] = Tool(2);
            locker[0].itemValue.SetModification(0, Stack(1, 1).itemValue);
            locker[1] = Tool(6);
            locker[1].itemValue.UseTimes = 40;
            locker[2] = Tool(6);
            locker[2].itemValue.Seed = 10;
            locker[2].itemValue.UseTimes = 5;
            locker[3] = Tool(5);
            locker.SetLocked(3, true);
            Exchange().Apply(Exchange(), () => {});
            Check(Condition().Ready && gear[0].itemValue.HasMods() && gear[1].IsEmpty(), "Legacy selection became any tool");
            book.Active.RemoveSupply(names[4]);
            void Choose(string text, bool edit = false)
            {
                var choices = book.Active.FindSupply(Array.Empty<string>(), n => n, _ => {},
                    gear.items.Concat(locker.items).Select((stack, i) => (stack, "Slot " + i)), edit ? names[4] : null);
                choices.Filter(text);
                Check(choices.Matches.Length == 1, "Missing or ambiguous choice " + text);
                choices.Choose(0);
            }
            Choose("Any");
            var goal = book.Active.Equipment[names[4]];
            goal.Count = 2;
            Choose("Slot 0", true);
            Check(goal.Count == 2 && goal.Specific.Count == 1, "A specific choice inflated the target");
            book.Save(".");
            book = Loadouts.Read(".");
            var copy = book.Active.Copy();
            copy.Equipment[names[4]].Specific.Clear();
            Exchange().Apply(Exchange(), () => {});
            Check(Condition().Ready && gear[0].itemValue.HasMods() && gear[1].itemValue.Seed == 10 &&
                locker[1].itemValue.UseTimes == 40 && Exchange().Changes == 0, "Mixed selection lost the chosen tool or best spare");
            Choose("Use any", true);
            Exchange().Apply(Exchange(), () => {});
            Check(gear[0].itemValue.Quality == 6 && gear[1].itemValue.Quality == 6 && locker[1].itemValue.HasMods() &&
                Condition().Ready, "Full bag exchange lost the original or ignored rank");
            gear.SetLocked(0, true);
            gear[0] = Tool(1);
            book.Active.Equipment[names[4]].Count = 1;
            gear[0].itemValue.UseTimes = 60;
            book.Active.Upgrades = true;
            Check(!new LoadoutReadiness(book.Active, gear.items, belt.items, n => n, _ => 100,
                new[] { true, false }).Ready, "Readiness ignored worn locked tool");
            var lockedTrip = Exchange();
            lockedTrip.Apply(Exchange(), () => {});
            Check(gear[0].itemValue.Quality == 1 && gear[1].IsEmpty() && lockedTrip.RepairIssue.Contains("Unlock") &&
                locker.items.Any(s => !s.IsEmpty() && s.itemValue.Seed == 10), "Stash must retain the locked tool and store the spare");
            book.Active.Upgrades = false;
            book.Active.Equipment[names[4]].Count = 4;
            gear = Slots(0, 0, 0, 0);
            locker = Slots(0, 0, 0);
            locker[0] = Tool(2);
            locker[1] = Tool(2);
            locker[2] = Tool(6);
            locker.SetLocked(2, true);
            locker[1].itemValue.SetModification(0, Stack(1, 1).itemValue);
            Choose("Slot 5", true);
            book.Save(".");
            book = Loadouts.Read(".");
            Check(book.Active.Equipment[names[4]].Select(names[4], locker.items).First().Slot == 1,
                "Selection lost the modified tool when quality and seed matched");
            Choose("Slot 4", true);
            Exchange().Apply(Exchange(), () => book.Save("."));
            book = Loadouts.Read(".");
            Check(Condition().Gaps.Single().Contains("Need 2") && Capture(false).Equipment[names[4]].Specific.Count == 2 &&
                locker[2].itemValue.Quality == 6, "Duplicate identities, partial stock or locks failed");
            gear[1] = Tool(1);
            gear[2] = Tool(4);
            gear[3] = Tool(5);
            Check(Condition().Gaps.Single().Contains("Need 1"), "One tool fulfilled two specific choices");
            var stashBox = Slots(0, 0, 0, 0);
            var stash = new InventoryPlan(new StorageGrid(gear, "Bag"), new List<StorageGrid> {
                new StorageGrid(stashBox, "Box", general: true) }, false, StashMode.Expand, true, book.Active);
            stash.Apply();
            Check(stash.Total == 1 && stashBox[0].itemValue.Quality == 1 && gear[0].itemValue.Quality == 2,
                "Stash failed to keep the specific tool and highest-ranked spares");
        }
        SpecialistEquipment();
        Console.WriteLine("Loadout capture, quantities, toolbelt, upgrades, repair and rollback passed.");
    }
}
