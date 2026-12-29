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
            Dictionary<MaterialKind, long> stock)
        {
            var orders = forges.Where(f => f.Unavailable == null)
                .ToDictionary(f => f, f => new LoadOrder { Finish = f.Melt });
            foreach (var b in SmallBatches.Plan(forges, stock))
            {
                var order = orders[b.Forge];
                order.Inputs.Add(b.Slot, (b.Material, b.Count));
                order.Finish = Math.Max(order.Finish, b.Seconds);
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
