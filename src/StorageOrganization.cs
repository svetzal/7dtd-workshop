using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class StorageOrganization
    {
        readonly StorageGrid[] boxes;
        public readonly List<(string Item, int Count, string From, string To, string Reason)> Moves = new List<(string, int, string, string, string)>();
        public int Waiting { get; private set; }
        public int Freed => boxes.Sum(b => b.After.Count(s => s.IsEmpty()) - b.Before.Count(s => s.IsEmpty()));

        public StorageOrganization(IEnumerable<StorageGrid> storage, CategoryFilter filter)
        {
            boxes = storage.Where(b => !b.Overflow).OrderBy(b => b.Label, StringComparer.Ordinal).ToArray();
            if (boxes.Select(b => b.Grid).Distinct().Count() != boxes.Length)
                throw new InvalidOperationException("Duplicate storage box. Refresh before organizing.");

            // Compact only within a box. Never infer a destination from a stray stack.
            var items = new SortedDictionary<string, List<(StorageGrid Box, int Slot)>>(StringComparer.Ordinal);
            foreach (var box in boxes)
            for (int i = 0; i < box.After.Length; i++)
            {
                var stack = box.After[i];
                if (box.Locked[i] || !StorageGrid.Pinnable(stack)) continue;
                string name = stack.itemValue.ItemClass.GetItemName();
                if (!filter.Include(name)) continue;
                if (!items.TryGetValue(name, out var sources))
                    items[name] = sources = new List<(StorageGrid, int)>();
                sources.Add((box, i));
                if (!StorageGrid.Plain(stack) || stack.count >= stack.itemValue.ItemClass.MaxCount) continue;
                for (int j = 0; j < i && !box.After[i].IsEmpty(); j++)
                    if (!box.Locked[j] && !box.After[j].IsEmpty())
                        Move(name, box, i, box, j, "Combine");
            }

            foreach (var item in items)
            {
                string name = item.Key;
                bool Pinned(StorageGrid b) => b.Homes.TryGetValue(name, out var home) && home.Pinned;
                var pins = boxes.Where(Pinned).ToArray();
                var rules = boxes.Where(b => !Pinned(b) && b.StashCategory?.Invoke(name) != null).ToArray();
                if (pins.Length + rules.Length == 0) continue;
                foreach (var (box, i) in item.Value)
                {
                    if (box.After[i].IsEmpty() || pins.Contains(box)) continue;
                    Route(name, box, i, pins, "Pinned");
                    if (rules.Contains(box)) continue;
                    Route(name, box, i, rules, "Category");
                    if (!box.After[i].IsEmpty()) Waiting++;
                }
            }
        }

        void Route(string name, StorageGrid source, int slot, StorageGrid[] targets, string reason)
        {
            for (int pass = 0; pass < 2; pass++)
            foreach (var target in targets)
            for (int i = 0; i < target.After.Length; i++)
            {
                if (source.After[slot].IsEmpty()) return;
                if (!target.Locked[i] && target.After[i].IsEmpty() == (pass == 1))
                    Move(name, source, slot, target, i, reason);
            }
        }

        void Move(string name, StorageGrid source, int slot, StorageGrid target, int index, string reason)
        {
            int count = InventoryPlan.Move(source, slot, target, index, int.MaxValue);
            if (count > 0) Moves.Add((name, count, $"{source.Label}  #{slot + 1}", $"{target.Label}  #{index + 1}", reason));
        }

        public bool Changed { get; private set; }
        public readonly Dictionary<int, string> PreviousDestinations = new Dictionary<int, string>();

        public bool Apply(StorageOrganization preview)
        {
            Changed = preview == null || !Moves.SequenceEqual(preview.Moves) || boxes.Length != preview.boxes.Length;
            for (int i = 0; !Changed && i < boxes.Length; i++)
            {
                var box = boxes[i];
                var old = preview.boxes[i];
                if (box.Grid != old.Grid || box.Label != old.Label || !box.Locked.SequenceEqual(old.Locked) ||
                    !box.Before.Zip(old.Before, StorageGrid.Same).All(same => same))
                { Changed = true; break; }
            }
            if (Changed)
            {
                if (preview == null) return false;
                // Pair only rerouted moves, leaving unchanged split destinations alone.
                var old = preview.Moves.ToList();
                foreach (var move in Moves)
                {
                    int index = old.FindIndex(m => m.Item == move.Item && m.From == move.From && m.To == move.To);
                    if (index >= 0) old.RemoveAt(index);
                }
                for (int i = 0; i < Moves.Count; i++)
                {
                    var move = Moves[i];
                    if (preview.Moves.Any(m => m.Item == move.Item && m.From == move.From && m.To == move.To)) continue;
                    int index = old.FindIndex(m => m.Item == move.Item && m.From == move.From);
                    if (index < 0) continue;
                    PreviousDestinations.Add(i, old[index].To);
                    old.RemoveAt(index);
                }
                return false;
            }
            var writes = new List<(Action, Action)>();
            foreach (var box in boxes) box.Prepare(writes);
            Transfers.Commit(writes);
            return true;
        }
    }
}
