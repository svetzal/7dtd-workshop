using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class LoadOrder
    {
        public readonly Dictionary<int, (MaterialKind Material, int Count)> Inputs =
            new Dictionary<int, (MaterialKind, int)>();
        public double Finish;

        public static Dictionary<Forge, LoadOrder> Plan(List<Forge> forges,
            Dictionary<MaterialKind, long> stock, int? percent, int ironStack, int clayStack)
        {
            var orders = forges.Where(f => f.Unavailable == null)
                .ToDictionary(f => f, f => new LoadOrder { Finish = f.Melt });
            if (!percent.HasValue)
            {
                foreach (var b in SmallBatches.Plan(forges, stock))
                {
                    var order = orders[b.Forge];
                    order.Inputs.Add(b.Slot, (b.Material, b.Count));
                    order.Finish = Math.Max(order.Finish, b.Seconds);
                }
                return orders;
            }

            int Target(int stack) => (int)Math.Ceiling(stack * percent.Value / 100d);
            foreach (var row in ForgePlan.Distribute(forges, stock[MaterialKind.Iron], stock[MaterialKind.Clay],
                         Target(ironStack), Target(clayStack)))
            {
                var forge = row.Forge;
                if (!orders.TryGetValue(forge, out var order)) continue;
                order.Finish = row.Finish;
                void Add(MaterialKind material, int count)
                {
                    if (count == 0) return;
                    var feed = forge.Feeds[material];
                    int slot = feed.Loaded > 0 ? feed.Slot :
                        Enumerable.Range(0, forge.Slots.Length).First(i => forge.Slots[i] == null && !order.Inputs.ContainsKey(i));
                    order.Inputs.Add(slot, (material, count));
                }
                Add(MaterialKind.Iron, row.Iron);
                Add(MaterialKind.Clay, row.Clay);
            }
            return orders;
        }

        public double FuelNeeded(Forge forge) => Math.Max(0, Math.Max(Finish, forge.Queue) - forge.Fuel);

        public static int FuelItems(double deficit, int seconds, int available) =>
            deficit <= 0 || seconds <= 0 ? 0 : (int)Math.Min(available, Math.Ceiling(deficit / seconds));
    }

    internal static class Transfers
    {
        // Every write has an undo action, including a setter whose notification throws.
        public static void Commit(IReadOnlyList<(Action Apply, Action Undo)> writes)
        {
            int i = 0;
            try
            {
                for (; i < writes.Count; i++) writes[i].Apply();
            }
            catch (Exception failure)
            {
                var errors = new List<Exception> { failure };
                for (; i >= 0; i--)
                {
                    try { writes[i].Undo(); }
                    catch (Exception error) { errors.Add(error); }
                }
                throw new AggregateException("Forge transfer stopped", errors);
            }
        }
    }
}
