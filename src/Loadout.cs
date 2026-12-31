using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Workshop
{
    internal sealed class BeltItem
    {
        public string Name;
        public int Count;
        public ushort Seed, Quality;

        public int StackLimit
        {
            get
            {
                var item = ItemClass.GetItemClass(Name, false);
                return item == null || item.HasQuality || item.IsQuestItem ? 1 : item.MaxCount;
            }
        }

        public BeltItem AdjustCount(int delta)
        {
            int limit = StackLimit;
            if (limit <= 1) return this;
            int count = (int)Math.Max(1L, Math.Min(limit, (long)Count + delta));
            // Duplicate loadouts share unchanged entries.
            return new BeltItem { Name = Name, Count = count, Seed = Seed, Quality = Quality };
        }

        public static BeltItem Capture(ItemStack stack) => stack.IsEmpty() ? null : new BeltItem {
            Name = stack.itemValue.ItemClass.GetItemName(), Count = stack.count,
            Seed = stack.itemValue.Seed, Quality = stack.itemValue.Quality
        };
    }

    internal sealed class Loadout
    {
        public string Name;
        public bool Upgrades = true, CraftMissing = true;
        public BeltItem[] Belt = Array.Empty<BeltItem>();
        public Dictionary<string, int> Keep = new Dictionary<string, int>();

        public HashSet<string> Limits = new HashSet<string>();

        public void SelectSupply(string name)
        {
            if (!Keep.ContainsKey(name)) Keep.Add(name, 1);
            else if (!Limits.Remove(name)) Limits.Add(name);
        }

        public void RemoveSupply(string name)
        {
            Keep.Remove(name);
            Limits.Remove(name);
        }

        public InventoryPicker FindSupply(IEnumerable<string> available, Func<string, string> label, Action<string> selected)
        {
            var names = Keep.Keys.Concat(available).Distinct().OrderBy(label).ToArray();
            return new InventoryPicker("Find or add a supply", names.Select(name =>
                (Keep.ContainsKey(name) ? "Edit   /   " : "Add   /   ") + label(name)), -1, index =>
            {
                string name = names[index];
                if (!Keep.ContainsKey(name)) SelectSupply(name);
                selected(name);
            });
        }

        public static Loadout Capture(StorageGrid bag, StorageGrid belt, bool lockedOnly)
        {
            var result = new Loadout { Belt = belt.Before.Select(BeltItem.Capture).ToArray() };
            for (int i = 0; i < bag.Before.Length; i++)
            {
                var stack = bag.Before[i];
                if ((lockedOnly && !bag.Locked[i]) || !StorageGrid.Plain(stack)) continue;
                string name = stack.itemValue.ItemClass.GetItemName();
                result.Keep.TryGetValue(name, out int count);
                result.Keep[name] = count + stack.count;
            }
            return result;
        }

        public Loadout Copy() => new Loadout { Belt = (BeltItem[])Belt.Clone(), Upgrades = Upgrades, CraftMissing = CraftMissing,
            Keep = new Dictionary<string, int>(Keep), Limits = new HashSet<string>(Limits) };
    }

    internal sealed class Loadouts
    {
        public readonly List<Loadout> All = new List<Loadout>();
        public Loadout Active;

        public void Name(Loadout entry, string name)
        {
            name = name.Trim();
            if (name.Length == 0 || All.Any(other => other != entry && string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Enter a unique loadout name.");
            entry.Name = name;
            if (!All.Contains(entry)) All.Add(entry);
            Active = entry;
        }

        public static Loadouts Read(string directory)
        {
            var result = new Loadouts();
            string path = Path.Combine(directory, "WorkshopLoadouts.bin");
            if (!File.Exists(path)) return result;
            using var input = new BinaryReader(File.OpenRead(path));
            int version = input.ReadInt32();
            if (version < 1 || version > 3) throw new InvalidOperationException("Unknown loadout format.");
            string active = input.ReadString();
            while (input.BaseStream.Position < input.BaseStream.Length)
            {
                var entry = new Loadout { Name = input.ReadString(), Upgrades = input.ReadBoolean() };
                entry.CraftMissing = version == 1 || input.ReadBoolean();
                entry.Belt = new BeltItem[input.ReadUInt16()];
                for (int i = 0; i < entry.Belt.Length; i++)
                    if (input.ReadBoolean()) entry.Belt[i] = new BeltItem { Name = input.ReadString(),
                        Count = input.ReadInt32(), Quality = input.ReadUInt16(), Seed = input.ReadUInt16() };
                int count = input.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    string item = input.ReadString();
                    entry.Keep.Add(item, input.ReadInt32());
                    if (version >= 3 && input.ReadBoolean()) entry.Limits.Add(item);
                }
                result.All.Add(entry);
                if (entry.Name == active) result.Active = entry;
            }
            return result;
        }

        public void Save(string directory)
        {
            string path = Path.Combine(directory, "WorkshopLoadouts.bin");
            using (var output = new BinaryWriter(File.Create(path + ".tmp")))
            {
                bool hasLimits = All.Any(entry => entry.Limits.Count > 0);
                output.Write(hasLimits ? 3 : 2);
                output.Write(Active?.Name ?? "");
                foreach (var entry in All)
                {
                    output.Write(entry.Name);
                    output.Write(entry.Upgrades);
                    output.Write(entry.CraftMissing);
                    output.Write(checked((ushort)entry.Belt.Length));
                    foreach (var item in entry.Belt)
                    {
                        output.Write(item != null);
                        if (item == null) continue;
                        output.Write(item.Name);
                        output.Write(item.Count);
                        output.Write(item.Quality);
                        output.Write(item.Seed);
                    }
                    output.Write(entry.Keep.Count);
                    foreach (var pair in entry.Keep)
                    {
                        output.Write(pair.Key);
                        output.Write(pair.Value);
                        if (hasLimits) output.Write(entry.Limits.Contains(pair.Key));
                    }
                }
            }
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
        }
    }
}
