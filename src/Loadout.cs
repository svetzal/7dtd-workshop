using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Workshop
{
    internal sealed class SavedItem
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

        public SavedItem AdjustCount(int delta)
        {
            int limit = StackLimit;
            if (limit <= 1) return this;
            int count = (int)Math.Max(1L, Math.Min(limit, (long)Count + delta));
            // Duplicate loadouts share unchanged entries.
            return new SavedItem { Name = Name, Count = count, Seed = Seed, Quality = Quality };
        }

        public static SavedItem Capture(ItemStack stack) => stack.IsEmpty() ? null : new SavedItem {
            Name = stack.itemValue.ItemClass.GetItemName(), Count = stack.count,
            Seed = stack.itemValue.Seed, Quality = stack.itemValue.Quality
        };
    }

    internal sealed class Loadout
    {
        public string Name;
        public bool Upgrades = true, CraftMissing = true;
        public SavedItem[] Belt = Array.Empty<SavedItem>();
        public Dictionary<string, SavedItem> Equipment = new Dictionary<string, SavedItem>();
        public int SupplyCount => Keep.Count + Equipment.Count;
        public bool Configured => SupplyCount > 0 || Belt.Length > 0;
        public Dictionary<string, int> Keep = new Dictionary<string, int>();

        public HashSet<string> Limits = new HashSet<string>();

        public bool WantsEquipment(ItemStack stack) => !stack.IsEmpty() &&
            Equipment.TryGetValue(stack.itemValue.ItemClass.GetItemName(), out var item) && LoadoutExchange.Exact(stack, item);

        public void SelectSupply(string name)
        {
            if (!Keep.ContainsKey(name)) Keep.Add(name, 1);
            else if (!Limits.Remove(name)) Limits.Add(name);
        }

        public void RemoveSupply(string name)
        {
            Equipment.Remove(name);
            Keep.Remove(name);
            Limits.Remove(name);
        }

        public InventoryPicker FindSupply(IEnumerable<string> available, Func<string, string> label, Action<string> selected,
            IEnumerable<(ItemStack Stack, string Location)> equipment = null)
        {
            var choices = Keep.Keys.Concat(Equipment.Keys).Concat(available).Distinct()
                .Select(name => (Name: name, Item: (SavedItem)null, Label:
                    (Keep.ContainsKey(name) || Equipment.ContainsKey(name) ? "Edit" : "Add") + " / " + label(name))).ToList();
            foreach (var (stack, location) in equipment ?? Array.Empty<(ItemStack, string)>())
            {
                if (!StorageGrid.SingleSlot(stack) || !stack.itemValue.HasQuality) continue;
                var item = SavedItem.Capture(stack);
                if (Equipment.ContainsKey(item.Name) || Belt.Any(b => b != null && LoadoutExchange.Exact(stack, b))) continue;
                choices.Add((item.Name, item, $"Add / {label(item.Name)} Q{item.Quality} / {location}"));
            }
            var rows = choices.OrderBy(c => label(c.Name)).ToArray();
            return new InventoryPicker("Find or add a supply", rows.Select(c => c.Label), -1, index =>
            {
                var row = rows[index];
                if (row.Item != null) Equipment.Add(row.Name, row.Item);
                else if (!Keep.ContainsKey(row.Name) && !Equipment.ContainsKey(row.Name)) SelectSupply(row.Name);
                selected(row.Name);
            });
        }

        public static Loadout Capture(StorageGrid bag, StorageGrid belt, bool lockedOnly)
        {
            var result = new Loadout { Belt = belt.Before.Select(SavedItem.Capture).ToArray() };
            for (int i = 0; i < bag.Before.Length; i++)
            {
                var stack = bag.Before[i];
                if (lockedOnly && !bag.Locked[i]) continue;
                if (StorageGrid.SingleSlot(stack) && stack.itemValue.HasQuality)
                {
                    var item = SavedItem.Capture(stack);
                    if (!result.Equipment.ContainsKey(item.Name)) result.Equipment.Add(item.Name, item);
                    continue;
                }
                if (!StorageGrid.Plain(stack)) continue;
                string name = stack.itemValue.ItemClass.GetItemName();
                result.Keep.TryGetValue(name, out int count);
                result.Keep[name] = count + stack.count;
            }
            return result;
        }

        public Loadout Copy() => new Loadout { Belt = (SavedItem[])Belt.Clone(), Upgrades = Upgrades, CraftMissing = CraftMissing,
            Equipment = new Dictionary<string, SavedItem>(Equipment), Keep = new Dictionary<string, int>(Keep), Limits = new HashSet<string>(Limits) };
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
            if (version < 1 || version > 4) throw new InvalidOperationException("Unknown loadout format.");
            string active = input.ReadString();
            while (input.BaseStream.Position < input.BaseStream.Length)
            {
                var entry = new Loadout { Name = input.ReadString(), Upgrades = input.ReadBoolean() };
                entry.CraftMissing = version == 1 || input.ReadBoolean();
                entry.Belt = new SavedItem[input.ReadUInt16()];
                for (int i = 0; i < entry.Belt.Length; i++)
                    if (input.ReadBoolean()) entry.Belt[i] = new SavedItem { Name = input.ReadString(),
                        Count = input.ReadInt32(), Quality = input.ReadUInt16(), Seed = input.ReadUInt16() };
                int count = input.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    string item = input.ReadString();
                    entry.Keep.Add(item, input.ReadInt32());
                    if (version >= 3 && input.ReadBoolean()) entry.Limits.Add(item);
                }
                if (version >= 4)
                {
                    int equipment = input.ReadUInt16();
                    for (int i = 0; i < equipment; i++)
                    {
                        var item = new SavedItem { Name = input.ReadString(), Count = 1,
                            Quality = input.ReadUInt16(), Seed = input.ReadUInt16() };
                        entry.Equipment.Add(item.Name, item);
                    }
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
                bool hasEquipment = All.Any(entry => entry.Equipment.Count > 0);
                bool hasLimits = hasEquipment || All.Any(entry => entry.Limits.Count > 0);
                output.Write(hasEquipment ? 4 : hasLimits ? 3 : 2);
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
                    if (!hasEquipment) continue;
                    output.Write(checked((ushort)entry.Equipment.Count));
                    foreach (var item in entry.Equipment.Values)
                    {
                        output.Write(item.Name);
                        output.Write(item.Quality);
                        output.Write(item.Seed);
                    }
                }
            }
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
        }
    }
}
