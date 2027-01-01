using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Workshop;

class Jobs : ICraftSubmission, IForgeAutomation
{
    public string Replenish(WorkshopBase site, int reserve, HashSet<TileEntityWorkstation> lit) =>
        site.Name + " " + reserve;

    public void ShowResults(List<string> results) {}
    public int successful, submitted;
    public string Submit(CraftProposal proposal)
    {
        if (proposal.Recipe.craftingTime == 2) return "Out of cement";
        submitted = proposal.Count;
        successful++;
        return null;
    }
    static void Check(bool ok, string failure)
    {
        if (!ok) throw new Exception(failure);
    }

    static Recipe Make(float seconds)
    {
        var recipe = (Recipe)FormatterServices.GetUninitializedObject(typeof(Recipe));
        recipe.craftingTime = seconds;
        return recipe;
    }

    static void CheckRecipeChoices()
    {
        ItemStack Stack(int type, int count) => new ItemStack(new ItemValue(0, false) { type = type }, count);
        Recipe Route(int yield, float seconds)
        {
            var recipe = Make(seconds);
            recipe.itemValueType = 3;
            recipe.count = yield;
            recipe.ingredients = new List<ItemStack> { Stack(2, 2) };
            return recipe;
        }
        var small = Route(1, 3);
        var large = Route(2, 4);
        CraftRequest Request(int count)
        {
            var request = new CraftRequest { Options = { new RecipeOption(small, small, count) } };
            request.AddAlternative(large, large);
            return request;
        }
        CraftStation Station(string name, Recipe recipe, double wait)
        {
            var tile = (TileEntityWorkstation)FormatterServices.GetUninitializedObject(typeof(TileEntityWorkstation));
            tile.isModuleUsed = new bool[(int)TileEntityWorkstation.Module.Count];
            tile.output = new[] { ItemStack.Empty };
            tile.queue = new RecipeQueueItem[4];
            tile.bDisableModifiedCheck = true;
            tile.isBurning = true;
            return new CraftStation { Name = name, Tile = tile, Seconds = wait, FreeSlots = 4, Accepts = r => r == recipe };
        }
        var pack = new ItemStackGrid { items = new[] { Stack(2, 6) } };
        pack.SetSlotLocks(new PackedBoolArray(1));
        var bins = new Dictionary<string, List<Survey.Source>>();
        var order = Request(2);
        Survey.IncludeBackpack(bins, pack, CraftRequest.IngredientsFor(order.Options));
        var a = Station("Campfire", small, 0);
        var b = Station("Chemistry station", large, 12);
        List<CraftStation> Both() => new List<CraftStation> { a.Copy(), b.Copy() };
        CraftQuote Best(int count) => new CraftPlanner(Both(), bins).Choose(Request(count), out _);
        Settings.Set(15, 1, 0, (int)RecipePreference.FewestIngredients);
        var cheap = Best(2);
        Check(cheap.Option.Original == large && cheap.Option.Crafts == 1 && cheap.Finish == 16 &&
            cheap.Option.Units == 2 && cheap.Comparison.Contains("4 inputs"), "Did not compare equal yields");
        Check(Best(1).Option.Original == small, "Alternative overproduced");
        Settings.Set(15, 1, 0, (int)RecipePreference.Fastest);
        Check(Best(2).Option.Original == small && Best(2).Finish == 6, "Ignored work ahead");
        b.Seconds = 0;
        Check(Best(2).Option.Original == large, "Ignored higher yield on idle station");
        b.Tile.output[0] = Stack(3, 9);
        Check(Best(2).Option.Original == small, "Selected a station without output room");
        b.Tile.output[0] = ItemStack.Empty;
        b.Seconds = 12;
        var planner = new CraftPlanner(Both(), bins);
        Check(planner.Choose(order, out _).Option.Original == small &&
            planner.Choose(order, out _).Option.Original == large &&
            planner.Choose(order, out string missing) == null && missing.Contains("Short"),
            "Did not reserve only the winning recipe's inputs across jobs");
        Check(pack[0].count == 6 && a.Tile.Queue.All(q => q == null) && b.Tile.Queue.All(q => q == null),
            "Preview changed inventory or queued work");
        var fast = new BaseStock(new WorkshopBase("Fast", default, 10));
        var cheapSite = new BaseStock(new WorkshopBase("Cheap", default, 20));
        fast.Stations.Add(a);
        cheapSite.Stations.Add(b);
        var sites = new List<BaseStock> { fast, cheapSite };
        foreach (var site in sites) Survey.IncludeBackpack(site.Bins, pack, CraftRequest.IngredientsFor(order.Options));
        XUiC_WorkshopPlan.Edit(true, false, small, 2, 1);
        CraftRow Pick() => CraftPlan.Preview(sites, new List<CraftRequest> { order }, null).Single();
        Check(Pick().Site == fast.Site, "Did not prefer the faster base");
        Settings.Set(15, 1, 0, (int)RecipePreference.FewestIngredients);
        Check(Pick().Site == cheapSite.Site, "Did not prefer the cheaper base");
        cheapSite.Loading = true;
        Check(Pick().Site == fast.Site, "Routed to unloaded chunks");
        XUiC_WorkshopPlan.Jobs[0].Location = cheapSite.Site;
        Check(Pick().Warning != null && Pick().Site == cheapSite.Site, "Reassigned explicit location");
        cheapSite.Loading = false;
        XUiC_WorkshopPlan.Edit(true, false, small, 2, 1);
        XUiC_WorkshopPlan.Jobs[1].Location = fast.Site;
        var pair = new List<CraftRequest> { order, order };
        var playerQueue = (XUiC_CraftingQueue)FormatterServices.GetUninitializedObject(typeof(XUiC_CraftingQueue));
        var slot = (XUiC_RecipeStack)FormatterServices.GetUninitializedObject(typeof(XUiC_RecipeStack));
        typeof(XUiC_CraftingQueue).GetField("queueItems", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .SetValue(playerQueue, new XUiController[] { slot });
        var emptySites = sites.Select(s => new BaseStock(s.Site)).ToList();
        foreach (var site in emptySites) Survey.IncludeBackpack(site.Bins, pack, CraftRequest.IngredientsFor(order.Options));
        var playerRows = CraftPlan.Preview(emptySites, pair, null, playerQueue);
        Check(playerRows[0].ByHand && playerRows[0].Assignments.Single() == ("Player", 2) &&
            playerRows[0].Seconds == 6 && playerRows[1].Warning.Contains("queue full") &&
            pack[0].count == 6 && !slot.HasRecipe(), "Plan must share one player queue across bases without spending");
        Check(!CraftPlan.Preview(sites, pair, null, playerQueue)[0].ByHand, "Replaced a working station");
        var denied = new CraftRequest { Error = "Locked", Options = { order.Options[0] } };
        Check(!CraftPlan.Preview(emptySites, new List<CraftRequest> { denied }, null, playerQueue)[0].ByHand,
            "Player bypassed a locked recipe");
        var routes = CraftPlan.Preview(sites, pair, null);
        Check(routes[0].Site == cheapSite.Site && routes[1].Site == fast.Site &&
            routes.All(r => r.Warning == null), "Mixed plan lost explicit destinations");
        Check(CraftPlan.Change(routes, CraftPlan.Preview(sites, pair, null)) == null,
            "Identical plan demanded another confirmation");
        var rerouted = CraftPlan.Change(routes, playerRows);
        Check(rerouted.HasValue && rerouted.Value.Before != rerouted.Value.After && !slot.HasRecipe(),
            "Changing the crafting destination did not request review");
        pack[0].count = 4;
        var shortage = CraftPlan.Change(routes, CraftPlan.Preview(sites, pair, null));
        Check(shortage.HasValue && shortage.Value.Before == "Ready" && pack[0].count == 4,
            "Changed supply did not stop for review");
        Check(CraftPlan.Preview(sites, pair, null)[1].Warning != null, "Shared backpack double counted");
        fast.Bins.Clear();
        pack[0].count = 6;
        Check(CraftPlan.Preview(sites, pair, null)[1].Warning != null, "Borrowed another location's stock");
        var separate = new ItemStackGrid { items = new[] { Stack(2, 4) } };
        separate.SetSlotLocks(new PackedBoolArray(1));
        Survey.IncludeBackpack(fast.Bins, separate, CraftRequest.IngredientsFor(order.Options));
        var splitWorld = (World)FormatterServices.GetUninitializedObject(typeof(World));
        foreach (var route in CraftPlan.Preview(sites, pair, null))
        {
            var site = sites.Single(s => s.Site == route.Site);
            Check(Survey.Dispatch(splitWorld, 42, order, site.Stations, site.Bins, 1, site: route.Site) == null,
                "Mixed dispatch failed");
        }
        var splitHistory = CraftHistory.For(splitWorld);
        Check(pack[0].count == 4 && separate[0].IsEmpty() && a.Tile.Queue.Last().Multiplier == 2 &&
            b.Tile.Queue.Last().Multiplier == 1 && splitHistory.Jobs.Select(j => j.Site).SequenceEqual(
                new[] { cheapSite.Site, fast.Site }), "Mixed orders used the wrong supply, queue or progress location");
        a.Tile.queue = b.Tile.queue = new RecipeQueueItem[4];
        a.Tile.output[0] = b.Tile.output[0] = Stack(3, 2);
        var bothTiles = new HashSet<TileEntityWorkstation> { a.Tile, b.Tile };
        splitHistory.Collect(bothTiles, separate, fast.Site);
        Check(separate[0].count == 2 && a.Tile.output[0].IsEmpty() && b.Tile.output[0].count == 2 &&
            !splitHistory.NeedsBase(fast.Site) && splitHistory.NeedsBase(cheapSite.Site),
            "Pickup crossed location boundaries or kept finished work active");
        b.Tile.output[0] = ItemStack.Empty;
        b.Tile.queue = new RecipeQueueItem[4];
        XUiC_WorkshopPlan.Edit(true, true, null, 0, 0);
        XUiC_WorkshopPlan.Edit(true, true, null, 0, 0);
        Settings.Set(15, 1, 0, (int)RecipePreference.Fastest);
        pack[0].count = 2;
        var world = (World)FormatterServices.GetUninitializedObject(typeof(World));
        SupplyCraft QuoteSupply() => SupplyCraft.Preview("foodCharredMeat", 3, new[] { small },
            CraftHistory.For(world), null, r => r.count, (recipe, count, show) =>
                Survey.Dispatch(world, 42, new CraftRequest { Options = { new RecipeOption(recipe, recipe, count) } },
                    Both(), bins, 1, preview: show), n => n);
        pack[0].count = 6;
        var supply = QuoteSupply();
        Check(supply.Crafts == 3 && supply.Summary.Contains("6 foodRawMeat") && pack[0].count == 6 &&
            a.Tile.Queue.All(q => q == null) && !CraftHistory.For(world).Jobs.Any(), "Unsafe supply preview " + supply.Summary);
        pack[0].count = 4;
        var partial = QuoteSupply();
        Check(partial.Crafts == 2 && partial.Summary.Contains("Still short 1") && pack[0].count == 4 &&
            !CraftHistory.For(world).Jobs.Any(), "Partial supply quote should leave the target and inputs intact");
        pack[0].count = 2;
        Check(Survey.Dispatch(world, 42, order, Both(), bins, 1) == null && pack[0].IsEmpty() &&
            a.Tile.Queue.All(q => q == null) && b.Tile.Queue.Last().Recipe == large &&
            b.Tile.Queue.Last().Multiplier == 1 && CraftHistory.For(world).Jobs.Single().Total == 1,
            "Submission did not switch to the affordable recipe and track its actual craft count");
        Settings.Set(15, 1, 0);
        Check(QuoteSupply().Summary.Contains("Already queued"), "Repeated restock offered duplicate crafting");
        Console.WriteLine("Recipe choice passed queue time, equal output, stock, station capacity and dispatch.");
    }

    static void CheckBandageTree()
    {
        string[] names = { "", "medicalFirstAidBandage", "medicalAloeCream", "medicalBandage",
            "resourceCropAloeLeaf", "resourceCloth", "resourceCropCottonPlant", "medicalSkillMagazine" };
        ItemClass.list = names.Select(name => {
            var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
            item.pName = name;
            item.localizedName = name;
            item.Stacknumber = new DataItem<int>(500);
            return item;
        }).ToArray();
        ItemClass.list[7].Unlocks = "craftingMedical";
        ItemClass.list[7].localizedName = "Medical Journal";
        var medical = (ProgressionClass)FormatterServices.GetUninitializedObject(typeof(ProgressionClass));
        typeof(ProgressionClass).GetField("Name").SetValue(medical, "craftingMedical");
        var entry = medical.AddDisplayData(names[1], new[] { 5, 10 }, null, null, null, false);
        entry.Enabled = true;
        entry.AddUnlockData(names[1], 0, null);
        var reason = Requirements.Skill(medical, "Medical", names[1], 2);
        Check(reason.Contains("Medical level 5") && reason.Contains("you have 2") &&
            reason.Contains("Medical Journal"), "Missing medical unlock details: " + reason);
        ItemStack Stack(int type, int count) => new ItemStack(new ItemValue(0, false) { type = type }, count);
        Recipe MakeItem(int type, params ItemStack[] ingredients)
        {
            var r = Make(1);
            r.itemValueType = type;
            r.count = 1;
            r.ingredients = ingredients.ToList();
            return r;
        }
        var firstAid = MakeItem(1, Stack(2, 1), Stack(3, 1));
        var cream = MakeItem(2, Stack(4, 4));
        var bandage = MakeItem(3, Stack(5, 10));
        var cloth = MakeItem(5, Stack(6, 1));
        var station = new List<CraftStation>();
        var grid = new ItemStackGrid { items = new[] { Stack(4, 40), Stack(5, 100), Stack(2, 3), Stack(3, 6), Stack(6, 8) } };
        grid.SetSlotLocks(new PackedBoolArray(5));
        grid.SetLocked(2, true);
        grid.SetLocked(3, true);
        var order = new CraftRequest { Error = reason, Options = { new RecipeOption(firstAid, firstAid, 10) } };
        XUiC_WorkshopPlan.Edit(true, false, firstAid, 10, 1);
        var clinic = new WorkshopBase("Clinic", default, 15);
        var yard = new WorkshopBase("Yard", default, 10);
        string creamLock = null;
        CraftRow Preview(params Recipe[] catalog)
        {
            var requested = new List<Recipe> { firstAid };
            var tree = new IngredientTree(requested, catalog, r => r, r => r == cream ? creamLock : null);
            var stock = new Dictionary<string, List<Survey.Source>>();
            Survey.IncludeBackpack(stock, grid, new HashSet<string>(requested.SelectMany(r => r.ingredients)
                .Select(i => i.itemValue.ItemClass.GetItemName())));
            var snapshot = new BaseStock(clinic);
            snapshot.Stations.AddRange(station);
            foreach (var pair in stock) snapshot.Bins.Add(pair.Key, pair.Value);
            return CraftPlan.Preview(new List<BaseStock> { snapshot }, new List<CraftRequest> { order }, tree).Single();
        }
        var row = Preview(cream, bandage, cloth);
        Check(row.Warning == reason && row.Assignments.Count == 0 &&
            row.Tree.Select(i => i.Need).SequenceEqual(new long[] { 10, 40, 10, 100 }) &&
            row.Tree.Select(i => i.Have).SequenceEqual(new long[] { 0, 40, 0, 100 }) &&
            row.Tree[1].Depth == 1 && row.Tree[1].Action == "In stock", "Locked tree or stock missing");
        grid.SetLocked(2, false);
        grid.SetLocked(3, false);
        grid[1].count = 25;
        row = Preview(cream, bandage, cloth);
        Check(row.Tree.Select(i => i.Need).SequenceEqual(new long[] { 10, 28, 10, 40, 15 }) &&
            row.Tree.Last().Action == "Short 7" && grid[1].count == 25 && grid[2].count == 3,
            "Failed to net intermediates or mutated ingredients");
        creamLock = "Requires a schematic";
        cream.count = 2;
        row = Preview(cream, bandage, cloth);
        Check(row.Tree[0].Blocked && row.Tree[0].Action == creamLock && row.Tree[1].Need == 16,
            "Missing prerequisite unlock or incorrect batch rounding");
        creamLock = null;
        var cycle = Preview(cream, bandage, MakeItem(5, Stack(3, 1)));
        Check(cycle.Tree.Last().Action == "Recipe cycle", "Did not stop a recursive recipe");

        var world = (World)FormatterServices.GetUninitializedObject(typeof(World));
        var tile = (TileEntityWorkstation)FormatterServices.GetUninitializedObject(typeof(TileEntityWorkstation));
        tile.isModuleUsed = new bool[(int)TileEntityWorkstation.Module.Count];
        tile.output = new[] { ItemStack.Empty, ItemStack.Empty };
        tile.queue = new RecipeQueueItem[4];
        tile.bDisableModifiedCheck = true;
        tile.isBurning = true;
        cream.count = 1;
        grid[0] = Stack(4, 500);
        grid[1] = Stack(5, 500);
        grid[2] = grid[3] = ItemStack.Empty;
        order.Options[0] = new RecipeOption(firstAid, firstAid, 12);
        var treeForSubmit = new IngredientTree(new List<Recipe>{firstAid}, new[]{cream, bandage}, r => r, r => null);
        int slots = 4;
        string Submit(bool steps, CraftContinuation continuation = null)
        {
            var bins = new Dictionary<string, List<Survey.Source>>();
            Survey.IncludeBackpack(bins, grid, new HashSet<string>(names));
            var bench = new CraftStation { Tile = tile, Name = "Workbench", FreeSlots = slots, Accepts = r => true };
            return Survey.Dispatch(world, 42, order, new List<CraftStation>{bench}, bins, 1, steps ? treeForSubmit : null, 1, continuation, clinic);
        }
        Settings.Set(15, 1, 0);
        Check(Submit(true) == reason, "Bypassed locked parent");
        order.Error = null;
        Settings.Set(15, 0, 0);
        Check(Submit(true).Contains("pickup"), "Ignored manual pickup");
        Settings.Set(15, 1, 0);
        slots = 1;
        Check(Submit(true) != null && tile.queue.Last() == null && grid[0].count == 500, "Partial component commit");
        slots = 4;
        XUiC_WorkshopPlan.SetQuantity(0, "12");
        station.Add(new CraftStation { Tile = tile, Name = "Workbench", FreeSlots = slots, Accepts = r => true });
        row = Preview(cream, bandage);
        Check(row.Warning == null && row.Summary.Contains("2 ingredient jobs") &&
            grid[0].count == 500 && grid[1].count == 500 && tile.queue.Last() == null,
            "Unlocked preview missing or spent stock");
        Check(Submit(true) == null && grid[0].count == 452 && grid[1].count == 380 &&
            tile.queue[3].Recipe == cream && tile.queue[2].Recipe == bandage, "Component queue or withdrawal failed");
        var history = CraftHistory.For(world);
        var nearby = new HashSet<TileEntityWorkstation>{tile};
        void Tick()
        {
            history.Collect(nearby, grid, clinic);
            history.FinishIngredients((r, n, t, plan, remaining) =>
            {
                Check(remaining.Root.Site == clinic, "Continuation switched bases");
                return Submit(false, remaining);
            }, clinic);
        }
        tile.queue = new RecipeQueueItem[4];
        tile.output = new[] { Stack(2, 12), Stack(3, 12) };
        history.Collect(nearby, grid, yard);
        Check(tile.output[0].count == 12 && history.NeedsBase(clinic) && !history.NeedsBase(yard),
            "Another base collected the clinic's intermediate output");
        grid.SetLocked(3, true);
        Tick();
        Check(tile.queue.Last() == null && history.AwaitingPickup, "Started before both pickups");
        grid.SetLocked(3, false);
        Tick();
        Tick();
        Check(tile.queue.Last()?.Recipe == firstAid && tile.queue.Last().Multiplier == 12 &&
            tile.queue.Count(q => q?.Multiplier > 0) == 1 && grid[2].IsEmpty() && grid[3].IsEmpty() &&
            history.Jobs.Single().Components.Count == 2, "Final job missing or repeated");
        tile.queue = new RecipeQueueItem[4];
        Check(Submit(true) == null, "Second plan failed");
        tile.queue = new RecipeQueueItem[4];
        Tick();
        Check(history.Jobs.Count == 2 && history.Jobs.Last().Stopped && history.Jobs.Last().Status == "Ingredient pickup unconfirmed. Check Output before resuming." && tile.queue.Last() == null,
            "Cancelled components triggered final job");
        var cancelled = history.Jobs.Last();
        Check(history.CanResume(cancelled), "Unconfirmed pickup has no manual recovery");
        grid[2] = Stack(2, 12);
        grid[3] = Stack(3, 12);
        Tick();
        Check(cancelled.Stopped && tile.queue.Last() == null, "Unconfirmed work restarted without consent");
        history.Resume(cancelled);
        history.Resume(cancelled);
        Tick();
        Tick();
        Check(!history.CanResume(cancelled) && !cancelled.Stopped && cancelled.Stations.Count == 1 &&
            tile.queue.Count(q => q?.Multiplier > 0) == 1 && tile.queue.Last().Recipe == firstAid,
            "Manual recovery duplicated or lost the order");
        Console.WriteLine("Two ingredient queues, atomic shortage, blocked pickup, final craft and cancellation passed.");
        var shutdown = new ModEvents.SWorldShuttingDownData();
        XUiC_WorkshopPlan.ResetPlan(ref shutdown);
        Console.WriteLine("Locked medical recipe, skill, magazine, ingredient tree, stock, shortages and cycles passed.");
    }

    static void CheckRepairKits()
    {
        string[] names = { "", "Kit", "Iron", "Tape", "Glue", "Cloth", "Bone", "Water", "Cotton", "Corn" };
        ItemClass.list = names.Select(name => {
            var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
            item.pName = item.localizedName = name;
            item.Stacknumber = new DataItem<int>(1000);
            return item;
        }).ToArray();
        ItemStack Stack(int type, int count) => new ItemStack(new ItemValue(0, false) { type = type }, count);
        Recipe Product(int type, string area, params ItemStack[] costs)
        {
            var recipe = Make(1);
            recipe.itemValueType = type;
            recipe.craftingArea = area;
            recipe.count = 1;
            recipe.ingredients = costs.ToList();
            return recipe;
        }
        var kit = Product(1, "", Stack(2, 1), Stack(3, 1));
        var tape = Product(3, "", Stack(4, 1), Stack(5, 7));
        var glue = Product(4, "chemistryStation", Stack(6, 4), Stack(7, 1));
        glue.craftingTime = 2;
        var unavailable = Product(4, "campfire", Stack(6, 1));
        var cloth = Product(5, "", Stack(8, 1));
        var tree = new IngredientTree(new List<Recipe>{kit}, new[]{tape, glue, unavailable, cloth}, r => r, r => null);
        var order = new CraftRequest { Options = { new RecipeOption(kit, kit, 20) } };
        TileEntityWorkstation Tile()
        {
            var tile = (TileEntityWorkstation)FormatterServices.GetUninitializedObject(typeof(TileEntityWorkstation));
            tile.isModuleUsed = new bool[(int)TileEntityWorkstation.Module.Count];
            tile.output = new[] { ItemStack.Empty, ItemStack.Empty };
            tile.queue = new RecipeQueueItem[4];
            tile.bDisableModifiedCheck = true;
            tile.isBurning = true;
            return tile;
        }
        var world = (World)FormatterServices.GetUninitializedObject(typeof(World));
        var history = CraftHistory.For(world);
        var bench = Tile();
        var lab = Tile();
        bench.chunk = lab.chunk = (Chunk)FormatterServices.GetUninitializedObject(typeof(Chunk));
        bench.chunk.m_BlockLayers = new ChunkBlockLayer[64];
        bench.chunk.chnDamage = new ChunkBlockChannel(0, 2);
        bench.chunkPos = new Vector3i(1, 2, 3);
        lab.chunkPos = new Vector3i(4, 5, 6);
        var directory = System.IO.Directory.CreateDirectory("recovery").FullName;
        var recipes = new[] { kit, glue, tape, cloth };
        Bases.Open(directory, world, 15);
        Check(Diagnostics.FirstBaseAction == "Pin my first base", "Missing Home shortcut in a new world");
        Bases.Add("Workshop", new UnityEngine.Vector3(3, 4, 5), 15);
        Check(Diagnostics.FirstBaseAction == null, "Home still offers a first base after saving one");
        var site = Bases.Selected;
        history.Open(directory, recipes);
        void Reload()
        {
            world = (World)FormatterServices.GetUninitializedObject(typeof(World));
            Bases.Open(directory, world, 15);
            site = Bases.Selected;
            history = CraftHistory.For(world);
            history.Open(directory, recipes);
            history.Open(directory, recipes);
            Check(history.Warning == null, "Unable to restore craft history");
        }
        lab.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] = true;
        lab.fuel = new[] { ItemStack.Empty };
        lab.currentBurnTimeLeft = 600;
        var bag = new ItemStackGrid { items = new[] { Stack(2,434), Stack(3,2), Stack(4,6), Stack(5,82),
            Stack(6,772), Stack(7,93), Stack(8,43), ItemStack.Empty } };
        bag.SetSlotLocks(new PackedBoolArray(8));
        bool benchInRange = true, tapeAvailable = true;
        int freeSlots = 4;
        string Submit(CraftContinuation allowed, bool preview = false, Action<RecipeOption> supplyPreview = null)
        {
            var bins = new Dictionary<string, List<Survey.Source>>();
            Survey.IncludeBackpack(bins, bag, new HashSet<string>(names));
            var stations = new List<CraftStation> {
                new CraftStation { Tile = bench, Name = "Bench", FreeSlots = freeSlots, Accepts = r => benchInRange && (r != tape || tapeAvailable) && r.craftingArea == "" },
                new CraftStation { Tile = lab, Name = "Lab", FreeSlots = 4, Accepts = r => r == glue }
            };
            if (preview)
            {
                XUiC_WorkshopPlan.Edit(true, false, kit, 20, 1);
                var stock = new BaseStock(new WorkshopBase("Tools", default, 15));
                stock.Stations.AddRange(stations);
                foreach (var pair in bins) stock.Bins.Add(pair.Key, pair.Value);
                var empty = new BaseStock(new WorkshopBase("Empty", default, 10));
                XUiC_WorkshopPlan.Edit(true, false, tape, 1, 1);
                var later = new CraftRequest { Options = { new RecipeOption(tape, tape, 1) } };
                var draftRows = CraftPlan.Preview(new List<BaseStock>{ empty, stock }, new List<CraftRequest>{order, later}, tree);
                var row = draftRows.First();
                Check(draftRows.Last().Warning != null, "Draft offered glue already needed for tape");
                XUiC_WorkshopPlan.Remove(1, 2);
                Check(row.Site == stock.Site && row.Choices[0].Warning != null, "Recursive plan chose an empty site");
                XUiC_WorkshopPlan.Edit(true, true, null, 0, 0);
                Check(row.Warning == null && row.Tree.Single(i => i.Name == "Tape").Action.StartsWith("Later") &&
                    row.Tree.Count(i => i.Action.StartsWith("First")) == 2, "Wrong stage labels");
                return row.Warning;
            }
            return Survey.Dispatch(world, 42, order, stations, bins, 1, tree, 1, allowed, site, preview: supplyPreview);
        }
        void Tick()
        {
            history.Collect(new HashSet<TileEntityWorkstation>{bench, lab}, bag, site);
            history.FinishIngredients((r, n, t, plan, allowed) => { Check(r == kit && n == 20 && t == 1 && allowed.Root.Site == site, "Lost assembly or base"); return Submit(allowed); }, site);
        }
        void Complete(TileEntityWorkstation station, Recipe recipe, int count)
        {
            Check(station.queue.Last()?.Recipe == recipe && station.queue.Last().Multiplier == count,
                "Wrong stage for " + names[recipe.itemValueType]);
            station.queue = new RecipeQueueItem[4];
            station.output[0] = Stack(recipe.itemValueType, count);
        }
        var cornGlue = Product(4, "chemistryStation", Stack(9, 2), Stack(7, 1));
        var bellows = Product(1, "", Stack(3, 5));
        var alternatives = new IngredientTree(new List<Recipe>{bellows}, new[]{tape, cornGlue, glue, unavailable}, r => r, r => null);
        List<IngredientRow> Bellows(int water, int bones, int corn)
        {
            var supplies = new ItemStackGrid { items = new[] { Stack(5, 35), Stack(6, bones), Stack(7, water), Stack(9, corn) } };
            supplies.SetSlotLocks(new PackedBoolArray(4));
            var bins = new Dictionary<string, List<Survey.Source>>();
            Survey.IncludeBackpack(bins, supplies, new HashSet<string>(names));
            var stations = new List<CraftStation> {
                new CraftStation { Tile = bench, Name = "Bench", FreeSlots = 4, Accepts = r => r == tape || r == bellows },
                new CraftStation { Tile = lab, Name = "Lab", FreeSlots = 4, Accepts = r => r == glue || r == cornGlue }
            };
            return alternatives.Describe(new RecipeOption(bellows, bellows, 1), new CraftPlanner(stations, bins));
        }
        var dry = Bellows(0, 100, 0);
        Check(dry.Single(r => r.Blocked).Name == "Water" && dry.Single(r => r.Name == "Water").Action == "Short 5" &&
            dry.Any(r => r.Name == "Bone" && r.Need == 20), "Bellows should ask for water alone");
        var blockedBellows = new CraftRow { Name = "Bellows", Tree = dry };
        var blockedKits = new CraftRow { Name = "Kits", Tree = Bellows(0, 20, 0) };
        var drafts = new List<CraftRow> { blockedBellows, blockedKits };
        Check(CraftPlan.ShortageHint(drafts, blockedBellows).Contains("Also short of Water in Kits"), "Shared shortage hidden");
        blockedKits.Tree = Bellows(5, 100, 0);
        Check(!CraftPlan.ShortageHint(drafts, blockedBellows).Contains("Kits"), "Ready job flagged as short");
        Check(Bellows(5, 100, 0).All(r => !r.Blocked), "Water did not unblock bone glue");
        Check(Bellows(5, 0, 10).Single(r => r.Name == "Glue").Step.Original == cornGlue, "Available corn glue was skipped");
        string error = Submit(null);
        Check(error != null && error.Contains("Cotton") && error.Contains("Short 1 for Cloth") &&
            bag[4].count == 772 && !history.Jobs.Any(), "Missing leaf spent resources or wrong message: " + error);
        RecipeOption partial = null;
        Check(Submit(null, supplyPreview: choice => partial = choice) == null && partial?.Crafts == 19 &&
            !history.Jobs.Any() && bag[6].count == 43, "Partial recursive loadout quote spent stock or missed 19 kits");
        bag[6].count = 44;
        RecipeOption proposed = null;
        Check(Submit(null, supplyPreview: choice => proposed = choice) == null && proposed?.Prepared == kit &&
            proposed.Crafts == 20 && !history.Jobs.Any() && bag[6].count == 44 && bag[4].count == 772 &&
            bench.queue.All(q => q == null) && lab.queue.All(q => q == null), "Supply preview started dependency jobs");
        Check(Submit(null, true) == null && bag[6].count == 44 && !history.Jobs.Any(), "Preview mutated stock");
        Check(Submit(null) == null && bag[4].count == 724 && bag[5].count == 81 && bag[6].IsEmpty(),
            "Parallel ingredient costs wrong");
        Reload();
        var root = history.Jobs.Single();
        Check(root.Site == site && site.Name == "Workshop", "Lost named base");
        var competing = new Dictionary<string, List<Survey.Source>>();
        Survey.IncludeBackpack(competing, bag, new HashSet<string>(names));
        var rival = Product(1, "", Stack(3, 1));
        Check(Survey.Dispatch(world, 42, new CraftRequest { Options = { new RecipeOption(rival, rival, 1) } },
            new List<CraftStation> { new CraftStation { Tile = bench, Name = "Bench", FreeSlots = 3, Accepts = r => true } },
            competing, 2, site: site)?.Contains("Short") == true && bag[1].count == 2,
            "Another order spent the saved tape during glue production");
        Check(history.Held(site)[4] == 6 && history.Held(site)[5] == 82 && history.Held(site)[2] == 20,
            "Reservation counted undelivered output or lost stocked ingredients");
        history.Collect(new HashSet<TileEntityWorkstation>(), bag, site);
        Check(history.NeedsBase(site) && !root.Stopped, "Unloaded station lost tracking");
        lab.queue.Last().StartingEntityId = 99;
        Tick();
        Check(root.Stopped && history.CanResume(root) && lab.queue.Last().StartingEntityId == 99,
            "Adopted another player's order");
        Check(root.Status == "Check the queue and Output at Lab. Then select Resume.", "Missing station recovery instructions");
        root.Status = "Check Lab queue and tray. Resume checks again without reordering.";
        history.Save();
        lab.queue.Last().StartingEntityId = 42;
        Reload();
        root = history.Jobs.Single();
        Check(history.CanResume(root) && root.Status == "Check the queue and Output at Lab. Then select Resume." &&
            root.Components.SelectMany(c => c.Stations).Any(p => p.State == "Check queue and Output"),
            "Lost stopped order or restored outdated instructions");
        root.Status = "Ingredient pickup unconfirmed. Check trays before resuming.";
        history.Save();
        Reload();
        root = history.Jobs.Single();
        Check(root.Status == "Ingredient pickup unconfirmed. Check Output before resuming.", "Restored outdated pickup instructions");
        history.Resume(root);
        var tapeBranch = root.Branches.Single(b => b.Name == "Tape");
        var glueBranch = root.Branches.Single(b => b.Name == "Glue");
        Check(history.ActiveOrders == 1 && root.Name == "Kit" && root.Components.Count == 2 && tapeBranch.Waiting &&
            glueBranch.Jobs.Single().Stations.Single().Name == "Lab" && root.Branches.Count == 7,
            "Ingredient jobs leaked into the root list or lost their station");
        Check(root.VisibleBranches(new HashSet<int>{1}).SequenceEqual(new[]{0,1}) &&
            root.VisibleBranches(new HashSet<int>{2}).SequenceEqual(new[]{0,1,2,5,6}) &&
            root.VisibleBranches(new HashSet<int>()).Count() == 7, "Collapsing a branch hid siblings or lost children");
        Tick();
        Check(root.PlannedWork == 106 && root.FinishedWork == 0 && root.Estimate == 82,
            "Wrong total work or parallel ETA");
        Check(bag[4].count == 724 && lab.queue.Count(q => q?.Multiplier > 0) == 1, "Reload repeated ingredient work");
        Complete(lab, glue, 12);
        Tick();
        Check(bag[2].count == 18 && bag[3].count == 82 && bench.queue.Count(q => q?.Multiplier > 0) == 1,
            "Advanced before cloth pickup");
        Check(history.Jobs.Single() == root && root.FinishedWork == 24 &&
            glueBranch.Jobs.Single().Done == 12 && root.Done == 0, "Ingredient work missing before assembly");
        Complete(bench, cloth, 44);
        benchInRange = false;
        Tick();
        Tick();
        Check(!root.Stopped && !history.CanResume(root) && history.AwaitingPickup &&
            root.Status.Contains("workbench") && root.Components.Count == 2 && bag[2].count == 18 &&
            bag[3].count == 126 && bench.queue.Last() == null, "Missing bench lost the order or consumed stock");
        benchInRange = true;
        freeSlots = 0;
        Tick();
        Check(!root.Stopped && root.Status.Contains("full") && bench.queue.Last() == null,
            "Full bench did not wait");
        freeSlots = 4;
        tapeAvailable = false;
        Tick();
        Check(!root.Stopped && root.Status.Contains("Tape") && root.Status.Contains("workbench"),
            "Unavailable intermediate station stopped the order");
        tapeAvailable = true;
        Tick();
        Tick();
        Check(bag[2].IsEmpty() && bag[3].IsEmpty() && bag[0].count == 434, "Tape withdrawals wrong");
        Check(history.Jobs.Single() == root && !tapeBranch.Waiting && tapeBranch.Jobs.Single().Total == 18 &&
            root.PlannedWork == 106 && root.FinishedWork == 68, "Lost the tree at the second stage");
        Complete(bench, tape, 18);
        freeSlots = 0;
        Tick();
        Check(!root.Stopped && bench.queue.Last() == null && bag[1].count == 20, "Assembly did not wait");
        freeSlots = 4;
        bag.SetLocked(1, true);
        Tick();
        Check(history.StoppedOrders == 1 && root.Stopped && history.CanResume(root) && !history.AwaitingPickup && bag[0].count == 434,
            "Stock failure should wait for manual resume");
        var blockedTrip = new Expedition("Building", root.Plan);
        var needsKit = new LoadoutReadiness(new Loadout { Belt = new SavedItem[] { null } },
            bag.items, Array.Empty<ItemStack>(), n => n);
        Check(blockedTrip.Update(0, history, needsKit)?.Contains("stopped") == true &&
            blockedTrip.Update(1, history, needsKit) == null, "Stopped order warning missing or repeated");
        Reload();
        root = history.Jobs.Single();
        bag.SetLocked(1, false);
        Tick();
        Check(bench.queue.Last() == null && root.Stopped, "Restored supplies restarted a stopped order");
        history.Resume(root);
        Check(history.AwaitingPickup && !history.CanResume(root), "Resume did not wake the scheduler");
        Tick();
        Tick();
        Check(bench.queue.Count(q => q?.Multiplier > 0) == 1 && root.Status == null && !root.Stopped,
            "Resume repeated the final job or retained the warning");
        Console.WriteLine("Station loss, queue capacity, intermediate wait and manual stock recovery passed.");
        Check(bag[0].count == 414 && bag[1].IsEmpty() && history.Jobs.Single().Components.Count == 3, "Kit costs or progress wrong");
        Check(history.Jobs.Single() == root && root.FinishedWork == 86 && root.Stations.Single().Name == "Bench",
            "Assembly replaced the submitted root");
        history.Expedition = new Expedition("Building", root.Plan);
        root.LoadoutName = "Building";
        root.BeltOrder = new SupplyCraft { Name = "Kit", Slots = { [0] = 5 } };
        history.Save();
        Complete(bench, kit, 20);
        bag[1] = Stack(1, 993);
        for (int i = 2; i < bag.Length; i++) bag.SetLocked(i, true);
        Reload();
        Tick();
        Check(history.Expedition?.Loadout == "Building" && history.Expedition.Plan == history.Jobs.Single().Plan,
            "Lost preparation after loading a saved order");
        Check(history.OrdersInTray == 1 && history.Jobs.Single().Stations.Single().State == "In Output   /   13 left" && history.StoppedOrders == 0 && bag[1].count == 1000 && bench.output[0].count == 13 && history.AwaitingPickup,
            "Partial pickup did not respect locked slots");
        Check(history.Expedition.Update(10, history, needsKit)?.Contains("pickup") == true &&
            history.Expedition.Update(12, history, needsKit) == null, "Partial pickup announced readiness or repeated");
        bag[1] = Stack(1, 7);
        for (int i = 2; i < bag.Length; i++) bag.SetLocked(i, false);
        Reload();
        root = history.Jobs.Single();
        Tick();
        Tick();
        Check(history.OrdersInTray == 0 && history.ActiveOrders == 0 && !history.AwaitingPickup && bag.items.Any(s => s.itemValue.type == 1 && s.count == 20),
            "Final pickup failed");
        Reload();
        root = history.Jobs.Single();
        var belt = new ItemStackGrid { items = new[] { ItemStack.Empty } };
        belt.SetSlotLocks(new PackedBoolArray(1));
        root.DeliverToBelt(new Loadout { Name = "Building", Belt = new[] { new SavedItem { Name = "Kit", Count = 10 } } }, bag, belt);
        Check(belt[0].count == 5 && bag.items.Any(s => s.itemValue.type == 1 && s.count == 15),
            "Restored toolbelt delivery missed its slot or exceeded the saved deficit");
        var carried = new LoadoutReadiness(new Loadout { Belt = new[] { SavedItem.Capture(belt[0]) } },
            bag.items, belt.items, n => n);
        Check(history.Expedition.Update(30, history, carried) == "Building ready.",
            "Missing expedition notification after belt delivery");
        history.Save();
        bag[2] = Stack(4, 20);
        bag[3] = Stack(5, 140);
        Check(Submit(new CraftContinuation(history.Jobs.Single(), new Dictionary<int,long>())) != null && bag[2].count == 20 && bench.queue.Last() == null,
            "Lost intermediate triggered replacement");
        Check(root.ExtraCost != null && root.ExtraCost.Contains("20 Tape") && root.ExtraCost.Contains("140 Cloth"),
            "No replacement costs before extra work: " + root.ExtraCost);
        Check(root.FinishedWork == root.PlannedWork && root.Estimate == 0 && root.Branches.Count == 7,
            "Completed tree missing or total incorrect");
        var fresh = CraftHistory.For((World)FormatterServices.GetUninitializedObject(typeof(World)));
        fresh.Open(directory, recipes);
        Check(!fresh.Jobs.Any() && fresh.Warning == null, "Completed pickup was replayed");
        XUiC_WorkshopPlan.OpenDraft(directory, recipes);
        XUiC_WorkshopPlan.Edit(true, false, kit, 1, 2);
        XUiC_WorkshopPlan.Jobs.Single().Location = site;
        XUiC_WorkshopPlan.SetQuantity(0, "23");
        var shutdown = new ModEvents.SWorldShuttingDownData();
        XUiC_WorkshopPlan.ResetPlan(ref shutdown);
        XUiC_WorkshopPlan.OpenDraft(directory, recipes);
        var draft = XUiC_WorkshopPlan.Jobs.Single();
        Check(draft.Count == 23 && draft.Tier == 2 && draft.Recipe == kit && draft.Location == site, "Lost draft on reload");
        XUiC_WorkshopPlan.Remove(0, 1);
        XUiC_WorkshopPlan.ResetPlan(ref shutdown);
        XUiC_WorkshopPlan.OpenDraft(directory, recipes);
        Check(!XUiC_WorkshopPlan.Jobs.Any(), "Removed draft returned");
        XUiC_WorkshopPlan.ResetPlan(ref shutdown);
        Console.WriteLine("Draft, queued dependencies, stopped assembly and tray recovery passed.");
        // Two missing branches share cloth. The first route for cloth has a missing raw input.
        var cheaper = Product(5, "", Stack(9, 1));
        var alternate = Product(5, "", Stack(8, 2));
        var wrap = Product(3, "", Stack(5, 1));
        var patch = Product(4, "", Stack(5, 2));
        var bundle = Product(1, "", Stack(3, 1), Stack(4, 1));
        tree = new IngredientTree(new List<Recipe>{bundle}, new[]{wrap, patch, cheaper, alternate}, r => r, r => null);
        order.Options[0] = new RecipeOption(bundle, bundle, 1);
        bag[2] = bag[3] = ItemStack.Empty;
        bag[6] = Stack(8, 6);
        Check(Submit(null) == null && bench.queue.Last()?.Recipe == alternate && bench.queue.Last().Multiplier == 3 &&
            bench.queue.Count(q => q?.Multiplier > 0) == 1 && bag[6].IsEmpty(), "Shared dependency was not combined");
        var shared = history.Jobs.Last();
        Check(history.Jobs.Count == 2 && history.Jobs.First() == root && shared != root &&
            shared.Components.Count == 1 && shared.PlannedWork == 6 &&
            shared.Branches.Count(b => b.Jobs.Contains(shared.Components.Single())) == 2,
            "Same-plan orders merged or shared work counted twice");
        var incompatible = CraftHistory.For((World)FormatterServices.GetUninitializedObject(typeof(World)));
        incompatible.Open(directory, Array.Empty<Recipe>());
        Check(incompatible.Unreadable && !incompatible.Save() && !incompatible.Jobs.Any(),
            "Missing recipe allowed partial recovery or overwrote active orders");
        recipes = new[] { bundle, wrap, patch, cheaper, alternate };
        Reload();
        Check(history.Jobs.Single().Branches.Count(b => b.Jobs.Contains(history.Jobs.Single().Components.Single())) == 2,
            "Recovery lost the shared dependency");
        world = (World)FormatterServices.GetUninitializedObject(typeof(World));
        history = CraftHistory.For(world);
        bench.queue = new RecipeQueueItem[4];
        tree = new IngredientTree(new List<Recipe>{kit}, new[]{tape, glue, cloth}, r => r, r => null);
        order.Options[0] = new RecipeOption(kit, kit, 20);
        bag[0] = Stack(2,20);
        bag[1] = Stack(3,1);
        bag[2] = Stack(4,18);
        bag[3] = Stack(5,140);
        Check(Submit(null) == null, "Cannot start replacement scenario");
        root = history.Jobs.Single();
        bag[1] = ItemStack.Empty;
        Complete(lab, glue, 1);
        bag[2].count++;
        Tick();
        Check(root.Stopped && root.ExtraCost == "1 Tape   /   1 Glue, 7 Cloth" && bench.queue.Last() == null,
            "Missing tape spent before approval: " + root.ExtraCost + root.Status);
        history.Resume(root, true);
        Tick();
        Check(bench.queue.Last()?.Recipe == tape && bench.queue.Last().Multiplier == 20 && bag[3].IsEmpty(),
            "Approved tape did not resume with the existing glue");
        Complete(bench, tape, 20);
        Tick();
        Check(bench.queue.Last()?.Recipe == kit && history.Jobs.Single() == root, "Replacement lost root order");
        Console.WriteLine("Progress passed stable roots, branch collapse, station links, weighted work and parallel ETA.");
        Console.WriteLine("Repair kits passed raw shortage, chemistry, parallel cloth, tape, assembly and pickup.");
    }

    static void Main()
    {
        var slot = new UnityEngine.Rect(12, 181, 48, 48);
        var square = Diagnostics.IconTile(slot, 1);
        Check(square.Bounds.Equals(slot) && square.Tint.Equals(UnityEngine.Color.white) &&
            square.Background.a == 1 && square.Background.maxColorComponent < .1f,
            "Storage icons need full colour and an opaque dark backing on alternating rows");
        Check(Diagnostics.IconTile(slot, 2).Bounds.Equals(new UnityEngine.Rect(12, 193, 48, 24)) &&
            Diagnostics.IconTile(slot, .5f).Bounds.Equals(new UnityEngine.Rect(24, 181, 24, 48)),
            "Wide and tall tools should stay centred and undistorted");
        string release = "v" + typeof(Diagnostics).Assembly.GetName().Version.ToString(3);
        Check(Diagnostics.Header("Revision 3     Auto Off") == ("", "Auto-load Off    " + release + "+r3") &&
            Diagnostics.Header("Revision 1") == ("", release + "+r1") &&
            Diagnostics.Header("Base 9/9 chunks     Auto On   5/5 working") == ("Base 9/9 chunks", "Auto-load On   5/5 working    " + release) &&
            Diagnostics.Header("Update failed - stale data") == ("Update failed - stale data", release),
            "Keep warnings and base coverage visible with the loaded version after Auto");
        var world = (World)FormatterServices.GetUninitializedObject(typeof(World));
        var rememberedPanels = Diagnostics.SelectionFor(world);
        rememberedPanels.Inventory = InventoryPage.Homes;
        rememberedPanels.Visit(WorkshopTabs.Forges);
        rememberedPanels.Visit(WorkshopTabs.Bases);
        Check(Diagnostics.SelectionFor(world).Destination(Section.Crafting) == WorkshopTabs.Forges &&
            Diagnostics.SelectionFor(world).Inventory == InventoryPage.Homes &&
            Diagnostics.SelectionFor((World)FormatterServices.GetUninitializedObject(typeof(World))).Inventory == InventoryPage.Stash,
            "Reloading a view lost the chosen panels or carried them into another world");
        var chunks = (ChunkManager)FormatterServices.GetUninitializedObject(typeof(ChunkManager));
        world.m_ChunkManager = chunks;
        chunks.m_ObservedEntities = new List<ChunkManager.ChunkObserver>();
        var home = new UnityEngine.Vector3(-17.125f, 64.75f, 31.875f);
        var away = new UnityEngine.Vector3(900, 61, 244);
        var other = chunks.AddChunkObserver(away, true, 6, -1);
        var save = System.IO.Directory.CreateDirectory("save-one").FullName;
        var secondSave = System.IO.Directory.CreateDirectory("save-two").FullName;
        System.IO.File.WriteAllText(System.IO.Path.Combine(save, "WorkshopBase.txt"), "-17.125 64.75 31.875");
        Bases.Open(save, world, 15);
        var firstBase = Bases.Selected;
        Check(firstBase.Name == "Home Base" && firstBase.Origin(away).Equals(home), "Lost the legacy pin");
        Bases.Add("Mine", away, 30);
        var mine = Bases.Selected;
        var delta = new UnityEngine.Vector3(20, 0, 0);
        Check(Settings.CanDeliver(away + delta, away, mine) && !Settings.CanDeliver(home + delta, home, firstBase),
            "Pickup ignored the assigned base radius");
        Check(!InventorySurvey.InReach(away, firstBase, false) && InventorySurvey.InReach(away, firstBase, true) &&
            InventorySurvey.InReach(home, firstBase, false) && InventorySurvey.InReach(away, Bases.Nearby, false),
            "Inventory ignored the remote transfer switch or applied it to Nearby");
        Bases.Select(firstBase);
        Check(StockSearch.Areas(away, false).SequenceEqual(new[] { mine, Bases.Nearby }) &&
            StockSearch.Areas(away, true).Count() == 3 && Bases.Selected == firstBase,
            "Find loaded a distant base without remote access or changed the selected base");
        void InventoryAtDistance(bool remote) => Bases.Manage(world, true, false,
            InventorySurvey.InReach(away, Bases.Selected, remote), _ => false);
        InventoryAtDistance(false);
        Check(!firstBase.Active && !mine.Active, "Local inventory woke a remote base");
        InventoryAtDistance(true);
        Check(firstBase.Active && !mine.Active && firstBase.Origin(away).Equals(home),
            "Remote inventory did not load the selected base at its saved position");
        Bases.Select(Bases.Nearby);
        InventoryAtDistance(true);
        Check(!firstBase.Active && !mine.Active && Bases.Selected.Origin(away).Equals(away),
            "Nearby reached remote storage without a selected base");
        Bases.Select(mine);
        Bases.SetReserve(3);
        void Manage(bool solo, bool planning, bool busy) =>
            Bases.Manage(world, solo, planning, false, site => busy && site == firstBase);
        Manage(true, true, false);
        Manage(true, true, false);
        Check(chunks.m_ObservedEntities.Count == 3 && !chunks.m_ObservedEntities[1].bBuildVisualMeshAround &&
            mine.Origin(home).Equals(away) && mine.RequiredChunks == 25, "Scanning duplicated observers");
        var keys = (from x in Enumerable.Range(-3, 3) from z in Enumerable.Range(0, 3)
                    select WorldChunkCache.MakeChunkKey(x, z)).ToArray();
        Check(firstBase.CountReady(new ArraySegment<long>(keys), (x, z) => true) == 9 &&
            firstBase.CountReady(new ArraySegment<long>(keys, 1, 8), (x, z) => true) == 8 &&
            firstBase.CountReady(new ArraySegment<long>(keys), (x, z) => x != -2) == 6,
            "Base needs both active and loaded chunks, including negative coordinates");
        var stove = (TileEntityWorkstation)FormatterServices.GetUninitializedObject(typeof(TileEntityWorkstation));
        stove.isBurning = stove.isPlayerPlaced = true;
        stove.isModuleUsed = new bool[(int)TileEntityWorkstation.Module.Count];
        stove.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] = true;
        stove.queue = new RecipeQueueItem[4];
        stove.chunk = (Chunk)FormatterServices.GetUninitializedObject(typeof(Chunk));
        stove.chunk.m_X = -2;
        stove.chunk.m_Z = 1;
        stove.chunkPos = new Vector3i(14, 64, 15);
        var observed = new HashSet<TileEntityWorkstation> { stove };
        void Watch(int from, int through)
        {
            for (int t = from; t <= through; t++)
                firstBase.CheckIdle(t, observed, station => station.isBurning = false);
        }
        Check(firstBase.ShutDownIdle && mine.ShutDownIdle && !firstBase.Automatic, "Idle shutdown defaults");
        stove.fuel = new[] { ItemStack.Empty };
        stove.currentBurnTimeLeft = 60;
        var idle = Survey.StationStatus(stove, "Campfire", false);
        Check(idle.Activity == "Idle fire" && idle.Fuel == "1:00" && idle.Shutdown == "10 sec", "Idle fire display");
        Check(Survey.StationStatus(stove, "Campfire", true).Activity == "In use", "Busy station exposed queue details");
        Watch(0, 9);
        Check(stove.isBurning, "Manual fire lost its grace period");
        stove.queue = Survey.Append(stove.queue, Make(1), 1, 42);
        Check(Survey.StationStatus(stove, "Campfire", false).Working, "Station job missing");
        stove.isBurning = false;
        Check(Survey.StationStatus(stove, "Campfire", false).Paused, "Unlit queued job shown as active");
        stove.isBurning = true;
        Watch(10, 23);
        stove.queue = new RecipeQueueItem[4];
        Watch(24, 33);
        Check(stove.isBurning, "Interrupted a queued recipe or failed to reset grace");
        Watch(34, 34);
        Check(!stove.isBurning, "Idle stove stayed lit without Auto");
        stove.isBurning = true;
        stove.isModuleUsed[(int)TileEntityWorkstation.Module.Material_Input] = true;
        stove.input = new[] { ItemStack.Empty, new ItemStack(new ItemValue(0, false) { type = 1 }, 1) };
        Watch(35, 49);
        Check(stove.isBurning, "Interrupted smelting in second slot");
        stove.input[1] = ItemStack.Empty;
        Watch(50, 58);
        stove.bUserAccessing = true;
        Watch(59, 70);
        stove.bUserAccessing = false;
        Watch(71, 77);
        Watch(100, 109);
        Check(stove.isBurning, "Access or suspension counted toward idle time");
        Watch(110, 110);
        Check(!stove.isBurning, "Idle forge stayed lit");
        stove.isBurning = true;
        stove.isPlayerPlaced = false;
        Watch(111, 122);
        stove.isPlayerPlaced = true;
        stove.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] = false;
        Watch(123, 134);
        Check(stove.isBurning, "Changed an unmanaged station");
        stove.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] = true;
        string sharedBox = "-18,64,31/box";
        string mineBox = "900,61,244/box";
        Bases.Storage.Pin(sharedBox, "iron");
        Bases.Storage.Pin(mineBox, "lead");
        Bases.Storage.Save();
        Bases.Add("Quiet override", home, 5, false);
        Watch(135, 147);
        Check(stove.isBurning, "Overlapping base ignored the disabled setting");
        Bases.Remove(false);
        Check(Bases.Storage.Observe(sharedBox, Array.Empty<string>(), 0, 10).ContainsKey("iron"),
            "Removing one base forgot another base's shared storage");
        Watch(148, 158);
        Check(!stove.isBurning, "Removing the overlap did not restore shutdown");
        stove.isBurning = true;
        var automation = new Jobs();
        Bases.Select(mine);
        Bases.Toggle(automation);
        Bases.Select(firstBase);
        Bases.Toggle(automation);
        Bases.SetReserve(2);
        Manage(true, false, true);
        Check(firstBase.Active && firstBase.Automatic && mine.Automatic && mine.Active && mine.Reserve == 75,
            "One base changed another base's automation or unloaded active work");
        Manage(true, false, false);
        Check(firstBase.Active && mine.Active, "Changing reserve unloaded an active base");
        Bases.Restore(new Jobs(), true);
        firstBase.Run.Tick(world, true, false, 1);
        mine.Run.Tick(world, true, false, 1);
        Check(firstBase.Run.Status.EndsWith(" 50") && mine.Run.Status == "On   Mine 75",
            "Reload ran the wrong base or reserve");
        Bases.Toggle(automation);
        Manage(true, false, false);
        Check(!firstBase.Active && mine.Active, "Idle base retained chunks");
        Manage(false, false, false);
        Check(chunks.m_ObservedEntities.Single() == other && !mine.Automatic, "Observer or Auto leaked into multiplayer");
        Bases.Restore(automation);
        Check(!mine.Automatic && mine.AutoPause != null, "Reload cleared the solo safety pause");
        try { Bases.Edit("Hilltop", 30, true, false); throw new Exception("Changed radius during an order"); }
        catch (ArgumentException) { }
        Bases.Edit("Hilltop", 30, false, false);
        Watch(159, 170);
        Check(stove.isBurning, "Disabled base turned off a station");
        Manage(true, true, false);
        var expanded = (from x in Enumerable.Range(-4, 5) from z in Enumerable.Range(-1, 5)
                        select WorldChunkCache.MakeChunkKey(x, z)).ToArray();
        Check(firstBase.CountReady(new ArraySegment<long>(expanded), (x, z) => true) == 25, "Radius edit lost coverage");
        try { Bases.Add("  MINE ", home, 10); throw new Exception("Duplicate name"); }
        catch (ArgumentException) { }
        try { Bases.Remove(true); throw new Exception("Removed active base"); }
        catch (ArgumentException) { }
        Bases.Suspend();
        Check(!firstBase.Active && !mine.Active && Bases.Selected == firstBase, "Suspending lost assigned locations");
        Manage(true, false, true);
        Check(firstBase.Active && !mine.Active, "Suspended order did not regain its base");
        Bases.Close();
        Check(chunks.m_ObservedEntities.Single() == other, "Observer leaked across worlds");
        Bases.Open(secondSave, world, 15);
        Check(Bases.Locations.Count == 1 && Bases.Selected.Origin(away).Equals(away), "Cross-save base leak");
        Bases.Close();
        System.IO.File.WriteAllText(System.IO.Path.Combine(secondSave, "WorkshopBases.txt"), "Old pin\t1 2 3\t15\t75");
        Bases.Open(secondSave, world, 15);
        Bases.Restore(automation);
        Check(!Bases.Selected.AutoWater && !Bases.Selected.Automatic && Bases.Selected.ShutDownIdle && Bases.Selected.Reserve == 75 && Bases.Selected.Name == "Old pin",
            "Existing saved bases should default to idle shutdown");
        Bases.Close();
        Bases.Open(save, world, 5);
        Check(Bases.Selected.Name == "Hilltop" && Bases.Selected.Radius == 30 && Bases.Selected.Reserve == 50 &&
            !Bases.Selected.ShutDownIdle && Bases.Locations[2].ShutDownIdle && Bases.Locations[2].Name == "Mine" && Bases.Locations[2].Reserve == 75 &&
            Bases.Locations.All(b => !b.Active && !b.Automatic), "Base settings did not persist independently");
        Bases.Restore(automation);
        Check(!Bases.Selected.Automatic && Bases.Locations[2].Automatic && !Bases.Nearby.Automatic,
            "Saved automation did not resume independently");
        Bases.Select(Bases.Locations[2]);
        var blockedFile = System.IO.Path.Combine(save, "WorkshopBases.txt.tmp");
        System.IO.Directory.CreateDirectory(blockedFile);
        try { Bases.ToggleWater(); throw new Exception("Enabled dew without saving"); }
        catch (Exception error) when (error is UnauthorizedAccessException || error is System.IO.IOException) {}
        Check(!Bases.Selected.AutoWater, "Failed save enabled water transfers");
        try { Bases.Toggle(automation); throw new Exception("Disabled Auto-load without saving"); }
        catch (Exception error) when (error is UnauthorizedAccessException || error is System.IO.IOException) {}
        finally { System.IO.Directory.Delete(blockedFile); }
        Check(Bases.Selected.Automatic && Bases.Selected.AutoLoad, "Failed save changed the running preference");
        Bases.Toggle(automation);
        Bases.ToggleWater();
        Bases.Select(Bases.Nearby);
        Bases.ToggleWater();
        Bases.Toggle(automation);
        Bases.Close();
        Bases.Open(save, world, 5);
        Bases.Restore(automation);
        Check(Bases.Locations.All(b => !b.Automatic), "Explicit stop or session-only Nearby lost");
        Check(Bases.Locations[2].CollectingWater && !Bases.Selected.AutoWater && !Bases.Nearby.AutoWater,
            "Dew automation did not resume independently");
        Bases.Select(Bases.Locations[2]);
        try { Bases.Remove(false); throw new Exception("Removed active dew base"); }
        catch (ArgumentException) {}
        Bases.ToggleWater();
        Bases.Select(Bases.Locations[1]);
        XUiC_WorkshopPlan.Edit(true, false, Make(1), 1, 0);
        XUiC_WorkshopPlan.Jobs[0].Location = Bases.Selected;
        try { Bases.Remove(false); throw new Exception("Removed assigned location"); }
        catch (ArgumentException) { }
        XUiC_WorkshopPlan.Edit(true, true, null, 0, 0);
        Bases.Remove(false);
        Check(!Bases.Storage.Observe(sharedBox, Array.Empty<string>(), 0, 10).ContainsKey("iron") &&
            Bases.Storage.Observe(mineBox, Array.Empty<string>(), 0, 10).ContainsKey("lead"),
            "Removing a base retained its exclusive pins or cleared a different base");
        Bases.Select(Bases.Locations.Last());
        Bases.Remove(false);
        Bases.Close();
        Bases.Open(save, world, 5);
        Check(Bases.Locations.Count == 1, "Deleted legacy pin came back");
        Bases.Close();
        Bases.Open("missing/save", world, 15);
        try { Bases.Add("Test", home, 15); throw new Exception("Pin succeeded without save directory"); }
        catch (System.IO.DirectoryNotFoundException) { }
        Check(Bases.Locations.Count == 1, "Failed pin changed catalog");
        Bases.Close();
        Console.WriteLine("Named base migration, independent automation, observer lifetime, rename and removal passed.");

        Settings.Set(2, 99, -1);
        Check(Settings.Radius == 15 && Settings.Sources == Ingredients.StorageFirst &&
            Settings.CanDeliver(home, home) && !Settings.CanDeliver(away, home), "Unsafe delivery defaults");
        Settings.Set(30, 1, 0);
        Check(Settings.CanDeliver(home + new UnityEngine.Vector3(18, 24, 0), home) &&
            !Settings.CanDeliver(home + new UnityEngine.Vector3(18, 24, 1), home), "Base radius boundary");
        Settings.Set(5, 2, 0);
        Check(Settings.CanDeliver(away, home), "Remote delivery blocked");
        Settings.Set(5, 0, 0);
        Check(!Settings.CanDeliver(home, home), "Leave in Output ignored");
        Settings.Set(15, 1, 0);

        var item = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
        item.pName = "resourceCement";
        item.localizedName = "Cement";
        item.Stacknumber = new DataItem<int>(100);
        ItemClass.list = new[] { item, item };
        ItemClass.MaxStackSizeModifier = 1;
        var mix = Make(2);
        mix.itemValueType = 1;
        mix.count = 1;
        var dinner = Make(5);
        var jobs = XUiC_WorkshopPlan.Jobs;
        XUiC_WorkshopPlan.Edit(false, false, mix, 6, 0);
        XUiC_WorkshopPlan.Edit(true, false, null, 1, 0);
        XUiC_WorkshopPlan.Edit(true, false, mix, 0, 0);
        Check(jobs.Count == 0, "Accepted multiplayer or missing selection");
        XUiC_WorkshopPlan.Edit(true, false, mix, 1, 0);
        Check(XUiC_WorkshopPlan.SetQuantity(0, "500") && jobs[0].Count == 500, "Typed batch size lost");
        Check(XUiC_WorkshopPlan.SetQuantity(0, "6"), "Cannot raise a single craft without inventory");
        XUiC_WorkshopPlan.Edit(true, false, dinner, 3, 1);
        Check(jobs.Count == 2 && jobs[0].Recipe == mix && jobs[1].Tier == 1, "Lost selection");
        var stations = new List<CraftStation> {
            new CraftStation { Name = "Mixer A", Seconds = 4, FreeSlots = 1, Accepts = r => r == mix },
            new CraftStation { Name = "Mixer B", FreeSlots = 1, Accepts = r => r == mix },
            new CraftStation { Name = "Grill", FreeSlots = 1, Accepts = r => r == dinner },
            new CraftStation { Name = "Full", FreeSlots = 0, Accepts = r => true }
        };
        string[] Plan(int i) => CraftPlan.Split(stations, jobs[i].Recipe, jobs[i].Count,
            jobs[i].Recipe.craftingTime, s => 100).Select(p => $"{p.Key.Name}    x{p.Value}").ToArray();
        Check(Plan(0).SequenceEqual(new[] { "Mixer A    x2", "Mixer B    x4" }), "Uneven mixer finish times");
        Check(Plan(0).Length == 0, "Overbooked mixer");
        Check(Plan(1).Single() == "Grill    x3", "Mixers blocked cooking");
        stations[0].FreeSlots = stations[1].FreeSlots = 1;
        Check(CraftPlan.Split(stations, mix, 6, 2, s => 2).Count == 0 &&
            stations[0].FreeSlots == 1 && stations[1].FreeSlots == 1, "Partial submission");
        var constrained = CraftPlan.Split(stations, mix, 6, 2, s => s == stations[0] ? 1 : 5);
        Check(constrained[stations[0]] == 1 && constrained[stations[1]] == 5, "Output overflow");
        var tile = (TileEntityWorkstation)FormatterServices.GetUninitializedObject(typeof(TileEntityWorkstation));
        tile.isModuleUsed = new bool[(int)TileEntityWorkstation.Module.Count];
        tile.queue = Survey.Append(new RecipeQueueItem[4], mix, 2, 42);
        tile.HandleRecipeQueue(.5f);
        Check(tile.queue[3].CraftingTimeLeft == 1.5f && tile.queue[3].IsCrafting &&
            tile.queue[3].StartingEntityId == 42, "Native workstation did not advance first job");
        var appended = Survey.Append(tile.queue, dinner, 3, 42);
        Check(appended[3] == tile.queue[3] && appended[2].Multiplier == 3 && !appended[2].IsCrafting,
            "Appending reset the running recipe");
        tile.output = new[] { new ItemStack(new ItemValue(0, false) { type = 1 }, 94) };
        Check(Survey.OutputCapacity(tile, mix, 2) == 2, "Pending outputs not reserved");
        var grid = new ItemStackGrid { items = new[] {
            new ItemStack(new ItemValue(0, false) { type = 1 }, 3),
            new ItemStack(new ItemValue(0, false) { type = 1 }, 25),
            new ItemStack(new ItemValue(0, false) { type = 1 }, 2) } };
        grid.SetSlotLocks(new PackedBoolArray(3));
        grid.SetLocked(1, true);
        var sources = Survey.CraftSupplies(null, grid, new HashSet<string> { item.pName }).ToList();
        var bins = new Dictionary<string, List<Survey.Source>> { [item.pName] = sources };
        var cost = new ItemStack(new ItemValue(0, false) { type = 1 }, 2);
        mix.ingredients = new List<ItemStack> { cost };
        List<CraftStation> Available() => new List<CraftStation> {
            new CraftStation { Tile = tile, Name = "Mixer", FreeSlots = 3, Accepts = r => r == mix }
        };
        CraftRequest Order(Recipe selected, int count) =>
            new CraftRequest { Options = { new RecipeOption(selected, selected, count) } };
        Check(Survey.Dispatch(world, 42, Order(mix, 3), Available(), bins, 1).Contains("Short") &&
            grid[0].count == 3 && grid[2].count == 2 && tile.queue[2].Multiplier == 0,
            "Short job spent inventory or entered the queue");
        var pack = new ItemStackGrid { items = new[] {
            new ItemStack(new ItemValue(0, false) { type = 1 }, 8),
            new ItemStack(new ItemValue(0, false) { type = 1 }, 11) } };
        pack.SetSlotLocks(new PackedBoolArray(2));
        pack.SetLocked(1, true);
        var needed = new HashSet<string> { item.pName };
        foreach (var priority in new[] { Ingredients.StorageOnly, Ingredients.BackpackFirst, Ingredients.StorageFirst })
        {
            Settings.Set(15, 1, (int)priority);
            var pool = new Dictionary<string, List<Survey.Source>>();
            Survey.AddSupplies(pool, sources);
            Survey.IncludeBackpack(pool, pack, needed);
            var take = new Survey.ForgeTransfer(pool);
            if (priority == Ingredients.StorageOnly)
            {
                Check(!take.Take(cost, 3), "Storage-only reached into the backpack");
                continue;
            }
            Check(take.Take(cost, 3) && !take.Take(cost, 4), "Locked backpack ingredients were counted");
            take = new Survey.ForgeTransfer(pool);
            Check(take.Take(cost, 3), "Could not combine backpack and storage");
            var writes = take.StorageChanges();
            writes.Add((() => throw new InvalidOperationException("queue"), () => {}));
            try { Transfers.Commit(writes); throw new Exception("Missing queue failure"); }
            catch (AggregateException) {}
            Check(pack[0].count == 8 && grid[0].count == 3 && grid[2].count == 2, "Ingredient rollback failed");
            Transfers.Commit(take.StorageChanges());
            Check(pack[0].count == (priority == Ingredients.StorageFirst ? 7 : 2) && pack[1].count == 11,
                "Wrong source priority or locked slot changed");
            pack[0] = new ItemStack(new ItemValue(0, false) { type = 1 }, 8);
            grid[0] = new ItemStack(new ItemValue(0, false) { type = 1 }, 3);
            grid[2] = new ItemStack(new ItemValue(0, false) { type = 1 }, 2);
        }
        var draw = new Survey.ForgeTransfer(bins);
        Check(draw.Take(cost, 2) && !draw.Take(cost, 1), "Ingredient reservation double spent");
        draw = new Survey.ForgeTransfer(bins);
        Check(draw.Take(cost, 2), "Could not draw across stacks");
        Transfers.Commit(draw.SlotChanges());
        Check(grid[0].IsEmpty() && grid[1].count == 25 && grid[2].count == 1, "Explicit jobs must spend below Auto limits and skip locks");

        tile.bDisableModifiedCheck = true;
        tile.isModuleUsed[(int)TileEntityWorkstation.Module.Material_Input] = true;
        tile.input = new[] { new ItemStack(new ItemValue(0, false) { type = 1 }, 5) };
        mix.materialBasedRecipe = true;
        Check(Survey.SmeltedCapacity(tile, mix) == 2 && Survey.SmeltedCapacity(tile, mix, type => 2) == 1,
            "Earlier planned crafts must reduce available smelted units");
        Check(Survey.Dispatch(world, 42, Order(mix, 2), Available(), bins, 1) == null &&
            tile.queue[2].Multiplier == 2 && tile.input[0].count == 1 && grid[1].count == 25,
            "Smelted job did not debit the station");
        Check(Survey.Dispatch(world, 42, Order(mix, 1), Available(), bins, 1) != null &&
            tile.input[0].count == 1, "Spent smelted units twice");
        var history = CraftHistory.For(world);
        Check(history.Jobs.Single().Total == 2 && history.NextPlan == 2 &&
            CraftHistory.For((World)FormatterServices.GetUninitializedObject(typeof(World))).Jobs.Count == 0,
            "Progress included failed jobs or crossed worlds");
        var mixers = Enumerable.Range(1, 6).Select(i => {
            var mixer = (TileEntityWorkstation)FormatterServices.GetUninitializedObject(typeof(TileEntityWorkstation));
            mixer.queue = new RecipeQueueItem[4];
            mixer.output = new[] { new ItemStack(new ItemValue(0, false) { type = 1 }, 7) };
            mixer.isModuleUsed = new bool[(int)TileEntityWorkstation.Module.Count];
            return new CraftStation { Name = $"Mixer {i}", Tile = mixer, FreeSlots = 2, Accepts = r => true };
        }).ToList();
        var local = new HashSet<TileEntityWorkstation>(mixers.Select(m => m.Tile));
        var split = CraftPlan.Split(mixers, mix, 1000, 2, s => 500);
        var sand = new SubmittedJob(2, mix, split);
        history.Record(sand);
        foreach (var part in split)
            part.Key.Tile.queue = Survey.Append(part.Key.Tile.queue, mix, part.Value, 42);
        var first = mixers[0].Tile;
        var repeat = Make(3);
        repeat.itemValueType = 1;
        repeat.count = 2;
        var later = new SubmittedJob(3, repeat, new Dictionary<CraftStation, int> { [mixers[0]] = 2 });
        history.Record(later);
        first.queue = Survey.Append(first.queue, repeat, 2, 42);
        first.HandleRecipeQueue(.5f);
        history.Update(local);
        var head = sand.Stations[0];
        var next = later.Stations.Single();
        Check(history.Jobs[0] == later && sand.Total == 1000 && head.Total == 167 &&
            sand.Stations.Last().Total == 166 && head.State == "Crafting" && head.Seconds == 333.5 &&
            next.State == "Queued" && next.Seconds == 339.5, "Lost split, queue position or time ahead");
        var prep = new Expedition("Hunting", 3);
        var needsBelt = new Loadout { Belt = new SavedItem[] { null } };
        var missing = new LoadoutReadiness(needsBelt, Array.Empty<ItemStack>(), Array.Empty<ItemStack>(), n => n);
        var ready = new LoadoutReadiness(needsBelt, Array.Empty<ItemStack>(), new[] { ItemStack.Empty }, n => n);
        Check(prep.Update(0, history, missing) == null && prep.Update(6, history, missing).Contains("6m") &&
            prep.Update(7, history, missing) == null, "Expected a single first estimate for Hunting");
        first.queue[3].Multiplier -= 10;
        first.output[0].count += 10;
        history.Update(local);
        Check(sand.Done == 10 && later.Done == 0, "Repeated recipe counted twice");
        first.queue[3].Multiplier -= 10;
        first.output[0].count += 10;
        history.Update(local);
        Check(prep.Update(46, history, missing).Contains("5m") && prep.Update(90, history, missing) == null,
            "Missing or repeated five minute update");
        local.Remove(first);
        history.Update(local);
        Check(prep.Update(120, history, missing) == null && prep.Status.Contains("waiting"),
            "Offline station reported an estimate");
        Check(head.State == "Unavailable" && sand.Done == 20 && head.Seconds == null, "Lost offline count");
        local.Add(first);
        first.queue[3].Multiplier -= 125;
        first.output[0].count += 125;
        history.Update(local);
        Check(prep.Update(296, history, missing).Contains("1m"), "Missing final minute after station returned");
        first.queue[3].Multiplier = 0;
        first.cycleRecipeQueue();
        first.output[0].count += 22;
        first.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel] = true;
        history.Update(local);
        Check(head.State == "Complete" && sand.Done == 167 && next.State == "Fire off" &&
            next.Seconds == null, "Did not follow queue shift or fire");
        Check(prep.Update(343, history, missing)?.Contains("Fire off") == true &&
            prep.Update(344, history, missing) == null, "Repeated or absent fire warning");
        first.isBurning = true;
        history.Update(local);
        Check(next.State == "Crafting" && next.Seconds == 6, "No progress after ignition");
        first.queue = new RecipeQueueItem[4];
        history.Update(local);
        first.output[0].count += 4;
        history.Update(local);
        Check(next.State == "Unconfirmed" && later.Done == 0, "Credited cancelled work");
        Check(prep.Update(350, history, missing)?.Contains("Unconfirmed") == true && prep.Update(351, history, missing) == null,
            "A stopped expedition needs one warning");
        Check(prep.Update(352, history, ready) == "Hunting ready." && prep.Update(353, history, ready) == null,
            "Actual readiness should finish tracking once");
        foreach (var mixer in mixers.Skip(1))
        {
            mixer.Tile.output[0].count += split[mixer];
            mixer.Tile.queue = new RecipeQueueItem[4];
        }
        history.Update(local);
        Check(sand.Done == 1000, "Mixer totals failed to converge");
        Console.WriteLine("Progress passed six mixers, repeat jobs, pause, return, completion and cancellation.");
        var delivery = new CraftHistory();
        first.bDisableModifiedCheck = true;
        first.output[0].count = 7;
        var one = new SubmittedJob(1, mix, new Dictionary<CraftStation, int> { [mixers[0]] = 3 });
        delivery.Record(one);
        first.queue = Survey.Append(first.queue, mix, 3, 42);
        var two = new SubmittedJob(2, repeat, new Dictionary<CraftStation, int> { [mixers[0]] = 2 });
        delivery.Record(two);
        first.queue = Survey.Append(first.queue, repeat, 2, 42);
        first.output[0].count += 3;
        first.queue[3].Multiplier = 0;
        first.cycleRecipeQueue();
        pack[0].count = 98;
        delivery.Collect(new HashSet<TileEntityWorkstation>(), pack);
        Check(first.output[0].count == 10 && pack[0].count == 98, "Collected out of range");
        delivery.Collect(local, pack);
        delivery.Collect(local, pack);
        Check(one.Done == 3 && two.Done == 0 && pack[0].count == 100 && pack[1].count == 11 &&
            first.output[0].count == 8, "Full backpack lost overflow or changed a locked stack");
        pack[0] = ItemStack.Empty;
        delivery.Collect(local, pack);
        Check(pack[0].count == 1 && first.output[0].count == 7, "Overflow retry took existing output");
        first.queue = new RecipeQueueItem[4];
        first.output[0].count += 4;
        delivery.Collect(local, pack);
        delivery.Collect(local, pack);
        Check(two.Done == 2 && !delivery.AwaitingPickup && pack[0].count == 5 && first.output[0].count == 7 &&
            two.Stations[0].State == "In backpack", "Repeat multi-output job lost or duplicated");
        // A saved station whose finished items were removed before pickup.
        using (var record = new System.IO.MemoryStream())
        {
            var writer = new System.IO.BinaryWriter(record);
            foreach (int value in new[] { 1, 2, 3, 0, 42 }) writer.Write(value);
            writer.Write("Mixer");
            foreach (int value in new[] { 1, 1, 2, 2, 0 }) writer.Write(value);
            writer.Write(2L);
            writer.Write(false);
            writer.Write("Tray changed");
            writer.Write(false);
            writer.Write(0);
            record.Position = 0;
            var saved = new StationProgress(new System.IO.BinaryReader(record), 1);
            Check(saved.State == "Output changed" && saved.PickupFinished, "Old Output warning or duplicate pickup");
        }
        var raw = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
        raw.pName = "foodRawMeat";
        raw.Stacknumber = new DataItem<int>(125);
        var cooked = (ItemClass)FormatterServices.GetUninitializedObject(typeof(ItemClass));
        cooked.pName = "foodCharredMeat";
        cooked.localizedName = "Charred Meat";
        cooked.Stacknumber = new DataItem<int>(10);
        ItemClass.list = new[] { item, item, raw, cooked };
        var meat = Make(4);
        meat.itemValueType = 3;
        meat.count = 1;
        meat.ingredients = new List<ItemStack> { new ItemStack(new ItemValue(0, false) { type = 2 }, 5) };
        pack[0] = meat.ingredients.Single();
        var cooking = new Dictionary<string, List<Survey.Source>>();
        Survey.IncludeBackpack(cooking, pack, new HashSet<string> { "foodRawMeat" });
        first.output = new[] { ItemStack.Empty };
        first.fuel = new[] { ItemStack.Empty };
        first.currentBurnTimeLeft = 600;
        var kitchen = (World)FormatterServices.GetUninitializedObject(typeof(World));
        Check(Survey.Dispatch(kitchen, 42, Order(meat, 1),
            new List<CraftStation> { mixers[0] }, cooking, 1) == null &&
            first.Queue.Last().Recipe == meat && pack[0].IsEmpty(), "Backpack-only charred meat submission failed");
        first.queue = new RecipeQueueItem[4];
        first.output[0] = new ItemStack(new ItemValue(0, false) { type = 3 }, 1);
        var orders = CraftHistory.For(kitchen);
        first.bUserAccessing = true;
        orders.Collect(local, pack);
        Check(pack[0].IsEmpty() && first.output[0].count == 1, "Took from a busy campfire");
        first.bUserAccessing = false;
        orders.Collect(local, pack);
        Check(pack[0].itemValue.type == 3 && pack[0].count == 1 && first.output[0].IsEmpty(),
            "Charred meat did not return to the empty backpack slot");

        Console.WriteLine("Backpack sources, priority, locks, delivery modes, overflow and repeated pickup passed.");
        Check(XUiC_WorkshopPlan.SetQuantity(1, "32767") && XUiC_WorkshopPlan.SetQuantity(1, "125"),
            "Bulk count entry failed");
        foreach (var value in new[] { "0", "-1", "3.5", "", "32768", "xyz", "999999999999" })
            Check(!XUiC_WorkshopPlan.SetQuantity(1, value) && jobs[1].Count == 125, "Invalid quantity changed job");
        Check(jobs[0].Count == 6 && jobs[1].Tier == 1 && jobs[1].Recipe == dinner,
            "Editing an order changed another job, recipe or tier");
        XUiC_WorkshopPlan.Edit(true, false, dinner, 2, 1);
        Check(!XUiC_WorkshopPlan.Remove(1, 2) && !XUiC_WorkshopPlan.Remove(-1, 3) &&
            !XUiC_WorkshopPlan.Remove(3, 3) && jobs.Count == 3, "Stale removal changed the plan");
        var original = jobs[1];
        Check(XUiC_WorkshopPlan.Remove(1, 3) && XUiC_WorkshopPlan.UndoRemoval() &&
            jobs.Count == 3 && jobs[1] == original && jobs[1].Count == 125 && !XUiC_WorkshopPlan.UndoRemoval(),
            "Undo must restore the exact proposal once at its original position");
        Check(XUiC_WorkshopPlan.Remove(1, 3) && jobs.Count == 2 && jobs[0].Recipe == mix &&
            jobs[1].Recipe == dinner && jobs[1].Count == 2 && jobs[1].Tier == 1, "Removed wrong duplicate");
        var target = new Jobs();
        var results = XUiC_WorkshopPlan.SubmitPlan(target);
        Check(!XUiC_WorkshopPlan.UndoRemoval(), "Submission left a stale undo");
        Check(results.Count == 2 && results[0].Contains("Out of cement") && results[1].Contains("Queued"),
            "Blocked job prevented next job");
        XUiC_WorkshopPlan.SubmitPlan(target);
        Check(jobs.Count == 1 && jobs[0].Recipe == mix && target.successful == 1 && target.submitted == 2, "Duplicate dispatch on retry");
        XUiC_WorkshopPlan.Edit(true, false, dinner, 3, 1);
        XUiC_WorkshopPlan.Edit(true, true, null, 0, 0);
        Check(jobs.Count == 1 && jobs[0].Recipe == mix, "Undo removed wrong job");
        Check(XUiC_WorkshopPlan.Remove(0, 1) && jobs.Count == 0 && XUiC_WorkshopPlan.SubmitPlan(target).Count == 0 &&
            target.successful == 1, "Removing the last blocked proposal changed submitted work");
        XUiC_WorkshopPlan.Edit(true, false, dinner, 3, 1);
        Console.WriteLine("Removing duplicate and blocked proposals, stale requests and empty plan passed.");
        var shutdown = new ModEvents.SWorldShuttingDownData();
        XUiC_WorkshopPlan.ResetPlan(ref shutdown);
        Check(jobs.Count == 0, "Jobs crossed worlds");
        CheckRecipeChoices();
        CheckBandageTree();
        CheckRepairKits();
        Console.WriteLine("Craft plans passed selection, access, mixer split, independent cooking, undo and world reset.");
    }
}
