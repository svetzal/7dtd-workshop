using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    // Price the player's queue against the inventory as it will be after Prepare or Restock.
    internal static class HandCraft
    {
        public static XUiC_CraftingQueue Queue(XUi ui) =>
            ui.FindWindowGroupByName("crafting")?.GetChildByType<XUiC_CraftingQueue>();

        public static bool Eligible(Recipe recipe) => string.IsNullOrEmpty(recipe.craftingArea) &&
            !recipe.materialBasedRecipe && recipe.craftingToolType <= 0;

        internal static int FreeSlots(XUiC_CraftingQueue queue) => queue.GetRecipesToCraft()
            .Count(s => s != null && !s.HasRecipe() && !s.IsCrafting && s.AmountToRepair == 0);

        public static bool Pending(XUiC_CraftingQueue queue, Recipe recipe) =>
            queue != null && queue.GetRecipesToCraft().Any(slot => slot?.GetRecipe()?.itemValueType == recipe.itemValueType);

        public static IEnumerable<StorageGrid> Sources(StorageGrid bag, List<StorageGrid> boxes, Ingredients mode)
        {
            if (mode == Ingredients.BackpackFirst) yield return bag;
            foreach (var box in boxes) yield return box;
            if (mode == Ingredients.StorageFirst) yield return bag;
        }

        public static string Plan(XUiC_CraftingQueue queue, Recipe recipe, int requested,
            IEnumerable<StorageGrid> sources, Action<int> preview, Dictionary<int, long> held = null)
        {
            if (queue == null) return "Player crafting unavailable";
            if (Pending(queue, recipe)) return "Already in player queue";
            if (FreeSlots(queue) == 0)
                return "Player crafting queue full";
            var grids = sources.ToList();
            var costs = recipe.ingredients.GroupBy(i => i.itemValue.type).Select(g =>
                (Item: g.First().itemValue, Count: g.Sum(i => i.count))).ToList();
            if (costs.Count == 0 || costs.Any(c => c.Count <= 0)) return "Check recipe costs";
            int crafts = requested;
            var withdrawals = new List<(StorageGrid Grid, int Index, int Amount)>();
            foreach (var cost in costs)
            {
                long needed = (long)requested * cost.Count;
                long available = 0, reserved = 0, locked = 0, committed = 0, incompatible = 0;
                if (held != null) held.TryGetValue(cost.Item.type, out reserved);
                foreach (var grid in grids)
                for (int i = 0; i < grid.After.Length && available < needed; i++)
                {
                    var stack = grid.After[i];
                    if (stack == null || stack.IsEmpty() || stack.itemValue.type != cost.Item.type) continue;
                    if (grid.Locked[i]) { locked += stack.count; continue; }
                    if (stack.itemValue.HasQuality || stack.itemValue.HasMods() || stack.itemValue.Metadata?.Count > 0 ||
                        !cost.Item.EqualsForMerging(stack.itemValue)) { incompatible += stack.count; continue; }
                    long keep = Math.Min(stack.count, reserved);
                    reserved -= keep;
                    committed += keep;
                    int take = (int)Math.Min(stack.count - keep, needed - available);
                    if (take == 0) continue;
                    withdrawals.Add((grid, i, take));
                    available += take;
                }
                if (available < cost.Count)
                {
                    string item = SupplyNames.Display(cost.Item.ItemClass);
                    string reason = locked > 0 ? $"{locked:N0} locked" :
                        committed > 0 ? $"{committed:N0} reserved" :
                        incompatible > 0 ? $"{incompatible:N0} incompatible" :
                        Settings.Sources == Ingredients.StorageOnly ? "Storage only" : null;
                    return $"Hand craft needs {needed:N0} {item}" +
                        (reason == null ? $" ({available:N0} usable)" : $" ({reason})");
                }
                crafts = Math.Min(crafts, (int)(available / cost.Count));
            }
            if (preview != null) { preview(crafts); return null; }
            if (crafts != requested) return "Ingredients changed. Preview again.";

            foreach (var (grid, index, amount) in withdrawals)
            {
                var stack = grid.After[index];
                if (stack.count == amount) grid.After[index] = ItemStack.Empty;
                else stack.count -= amount;
            }
            var writes = new List<(Action, Action)>();
            foreach (var grid in grids) grid.Prepare(writes);
            return Commit(queue, recipe, crafts, writes);
        }

        internal static string Commit(XUiC_CraftingQueue queue, Recipe recipe, int crafts, List<(Action, Action)> writes)
        {
            var slots = queue.GetRecipesToCraft().Where(s => s != null && !s.HasRecipe()).ToArray();
            // Enqueue last. If the native queue rejects the batch, restore every input.
            writes.Add((() =>
            {
                if (!queue.AddRecipeToCraft(recipe, crafts, -1, true, -1))
                    throw new InvalidOperationException("Player queue changed");
            }, () =>
            {
                foreach (var slot in slots)
                    if (ReferenceEquals(slot.GetRecipe(), recipe))
                    {
                        slot.IsCrafting = false;
                        slot.ClearRecipe();
                    }
            }));
            try { Transfers.Commit(writes); }
            catch (AggregateException failure) when (failure.InnerExceptions.Count == 1)
            { return "Could not queue hand craft. Preview again."; }
            return null;
        }
    }
}
