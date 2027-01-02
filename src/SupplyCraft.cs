using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal static class SupplyNames
    {
        public static string Display(ItemClass item)
        {
            var key = item.GetItemName();
            if (key != null && key.EndsWith(":VariantHelper", StringComparison.Ordinal))
            {
                var localized = Localization.Get(key);
                if (!string.IsNullOrEmpty(localized) && localized != key) return localized;
            }
            return item.GetLocalizedItemName();
        }
    }

    internal sealed class SupplyCraft
    {
        public Recipe Recipe;
        public int Crafts;
        public Recipe HandRecipe;
        public string Name, Summary;
        public readonly Dictionary<int, int> Slots = new Dictionary<int, int>();

        public static SupplyCraft Preview(string name, int shortage, IEnumerable<Recipe> recipes,
            CraftHistory history, WorkshopBase site, Func<Recipe, int> yield,
            Func<Recipe, int, Action<RecipeOption>, string> check, Func<string, string> label,
            XUiC_CraftingQueue queue = null, Func<Recipe, Recipe> prepare = null, IEnumerable<StorageGrid> sources = null, Dictionary<int, long> earlierInputs = null)
        {
            string need = $"Need {shortage:N0}";
            bool gather = name == "resourceWood" || Survey.RawItems.ContainsKey(name);
            string missing = gather
                ? $"Gather {shortage:N0} more" : $"{need}   /   Find more or add to storage";
            var result = new SupplyCraft { Name = name, Summary = missing };
            string handBlocker = null;
            foreach (var recipe in recipes)
            {
                if (recipe == null || recipe.IsScrap || recipe.isChallenge || recipe.isQuest ||
                    recipe.ingredients == null || recipe.ingredients.Count == 0 ||
                    recipe.wildcardCampfireCategory || recipe.wildcardForgeCategory) continue;
                var output = recipe.GetOutputItemClass();
                if (output == null || output.GetItemName() != name || output.HasQuality ||
                    output.MaxCount <= 1 || output.IsQuestItem) continue;
                var pending = history.Jobs.FirstOrDefault(job => job.Site == site && job.Product == recipe.itemValueType &&
                    (job.Stations.Count == 0 || job.Stations.Any(s => !s.PickupFinished)));
                if (pending != null)
                {
                    result.Summary = $"Plan {pending.Plan}   /   " + (pending.Stopped ? "Stopped. Check Progress" : "Already queued");
                    return result;
                }
                if (HandCraft.Pending(queue, recipe))
                {
                    result.Summary = "Already in player queue";
                    return result;
                }
                int batch = yield(recipe);
                if (batch <= 0) continue;
                int count = 1 + (shortage - 1) / batch;
                if (count > short.MaxValue) { result.Summary = "Reduce the Carry quantity"; continue; }
                RecipeOption chosen = null;
                string error = check(recipe, count, option => chosen = option);
                if (error != null && prepare != null && HandCraft.Eligible(recipe))
                {
                    var prepared = prepare(recipe);
                    if (prepared != null)
                    {
                        var held = history.Held(site);
                        if (earlierInputs != null)
                            foreach (var pair in earlierInputs)
                            {
                                held.TryGetValue(pair.Key, out long countHeld);
                                held[pair.Key] = countHeld + pair.Value;
                            }
                        error = HandCraft.Plan(queue, prepared, count, sources, crafts =>
                            chosen = new RecipeOption(recipe, prepared, crafts), held);
                        if (error != null) handBlocker = error;
                        else result.HandRecipe = prepared;
                    }
                }
                if (error != null || chosen == null)
                {
                    // A forge can recover raw materials, but the player can also gather them.
                    result.Summary = handBlocker == null && recipe.materialBasedRecipe && gather
                        ? missing : $"{need}   /   {handBlocker ?? error ?? "Cannot craft here"}";
                    continue;
                }
                result.Recipe = recipe;
                result.Crafts = chosen.Original == recipe ? chosen.Crafts : count;
                if (earlierInputs != null && !chosen.Original.materialBasedRecipe)
                    foreach (var stack in chosen.Prepared.ingredients)
                    {
                        earlierInputs.TryGetValue(stack.itemValue.type, out long used);
                        earlierInputs[stack.itemValue.type] = used + (long)stack.count * chosen.Crafts;
                    }
                string inputs = string.Join(", ", chosen.Prepared.ingredients.Select(stack =>
                    $"{(long)stack.count * chosen.Crafts:N0} {label(stack.itemValue.ItemClass.GetItemName())}"));
                long made = (long)chosen.Crafts * chosen.Prepared.count;
                string action = result.HandRecipe == null ? "Craft" : "Hand craft";
                string gap = made < shortage ? $"   /   Still short {shortage - made:N0}" : "";
                result.Summary = $"{action} {made:N0}{gap}   /   {inputs}";
                break;
            }
            return result;
        }

        // Only fill the approved slot deficits. Never replace anything placed there during crafting.
        public void Equip(Loadout active, StorageGrid bag, StorageGrid belt)
        {
            foreach (var pair in Slots)
            {
                int i = pair.Key;
                if (i >= belt.After.Length || i >= active.Belt.Length || active.Belt[i]?.Name != Name || belt.Locked[i]) continue;
                var current = belt.After[i];
                if (!current.IsEmpty() && (!StorageGrid.Plain(current) || current.itemValue.ItemClass.GetItemName() != Name)) continue;
                int remaining = Math.Min(pair.Value, active.Belt[i].Count - current.count);
                for (int j = 0; j < bag.After.Length && remaining > 0; j++)
                {
                    var stack = bag.After[j];
                    if (!bag.Locked[j] && StorageGrid.Plain(stack) && stack.itemValue.ItemClass.GetItemName() == Name)
                        remaining -= InventoryPlan.Move(bag, j, belt, i, remaining);
                }
            }
            var writes = new List<(Action, Action)>();
            bag.Prepare(writes);
            belt.Prepare(writes);
            Transfers.Commit(writes);
        }
    }

    internal sealed partial class SubmittedJob
    {
        public void DeliverToBelt(Loadout active, ItemStackGrid bag, ItemStackGrid belt)
        {
            if (Stations.All(p => p.Delivered) && active != null && active.Name == LoadoutName && active.CraftMissing)
                BeltOrder.Equip(active, new StorageGrid(bag, "Backpack"), new StorageGrid(belt, "Toolbelt"));
            BeltOrder = null;
        }
    }

    public sealed partial class Diagnostics
    {
        readonly Dictionary<int, long> supplyInputs = new Dictionary<int, long>();
        readonly List<SupplyCraft> supplyCrafts = new List<SupplyCraft>();
        bool CanCraft => supplyCrafts.Any(order => order.Recipe != null);

        XUiC_CraftingQueue PlayerQueue => HandCraft.Queue(ui);

        SupplyCraft PreviewSupply(EntityPlayerLocal player, string name, int shortage)
        {
            var order = SupplyCraft.Preview(name, shortage, CraftingManager.GetAllRecipes(), history, inventorySite,
                recipe => XUiM_Recipes.GetRecipeCraftOutputCount(ui, recipe),
                (recipe, count, show) => Survey.Submit(GameManager.Instance.World, player, recipe, count, 1,
                    history.NextPlan, inventorySite, preview: show, earlierInputs: supplyInputs), ItemLabel, PlayerQueue,
                recipe => CraftRequest.Restriction(recipe, player, 1) == null ? Survey.Prepare(recipe, player, 1) : null,
                HandCraft.Sources(inventory.Bag, inventory.Boxes, Settings.Sources), supplyInputs);
            supplyCrafts.Add(order);
            return order;
        }

        string QueueSupplies(string message)
        {
            if (!CanCraft) return message;
            var world = GameManager.Instance.World;
            var player = world.GetPrimaryPlayer();
            int number = history.NextPlan;
            var failures = new List<string>();
            var hand = new List<string>();
            foreach (var order in supplyCrafts.Where(o => o.Recipe != null))
            {
                if (order.HandRecipe != null)
                {
                    string problem = CraftRequest.Restriction(order.Recipe, player, 1);
                    if (problem == null)
                    {
                        var fresh = new InventorySurvey(world, player, inventorySite, inventoryOptions, categories);
                        problem = HandCraft.Plan(PlayerQueue, order.HandRecipe, order.Crafts,
                            HandCraft.Sources(fresh.Bag, fresh.Boxes, Settings.Sources), null, history.Held(inventorySite));
                    }
                    if (problem == null) hand.Add($"{order.Crafts * order.HandRecipe.count} {ItemLabel(order.Name)}");
                    else failures.Add(ItemLabel(order.Name) + "   /   " + problem);
                    continue;
                }
                string error = Survey.Submit(world, player, order.Recipe, order.Crafts, 1, number, inventorySite);
                if (error != null) { failures.Add(ItemLabel(order.Name) + "   /   " + error); continue; }
                if (order.Slots.Count > 0 && Settings.Pickup != Delivery.Manual)
                {
                    var job = history.Jobs.Single(j => j.Plan == number && j.Product == order.Recipe.itemValueType);
                    job.LoadoutName = loadouts.Active.Name;
                    job.BeltOrder = order;
                    history.Save();
                }
            }
            plan = history.NextPlan;
            inventoryWarning = failures.Count > 0;
            string receipt = plan > number ? $"Plan {number} queued. See Progress." : message;
            if (hand.Count > 0) receipt = (plan > number ? receipt + " " : "") + "Player queue   /   " + string.Join(", ", hand);
            return failures.Count == 0 ? receipt : receipt + "   /   " + string.Join("   /   ", failures);
        }

        void FinishBeltDeliveries(EntityPlayerLocal player)
        {
            foreach (var job in history.Jobs.Where(j => j.BeltOrder != null))
            {
                var parts = job.Stations;
                if (parts.Count == 0 || parts.Any(p => !p.PickupFinished)) continue;
                if (player.inventory.IsHoldingItemActionRunning() || LocalPlayerUI.AnyCursorWindowOpen()) continue;
                var active = (loadouts ?? Loadouts.Read(GameIO.GetSaveGameDir())).Active;
                job.DeliverToBelt(active, player.bag.ItemGrid, player.inventory.ItemGrid);
                history.Save();
            }
        }
    }
}
