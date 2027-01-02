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
        public string Attachments = "";
        public string Declined = "";

        public SavedItem Decline(string candidate)
        {
            var copy = (SavedItem)MemberwiseClone();
            copy.Declined = candidate;
            return copy;
        }

        // Distinguish otherwise identical tools without losing a selection when the player changes a mod.
        public static string Parts(ItemValue item)
        {
            if (!item.HasMods() && !item.HasCosmetics()) return "";
            string Names(int count, Func<int, ItemValue> get) => string.Join(",",
                Enumerable.Range(0, count).Select(get).Where(part => part != null && !part.IsEmpty())
                    .Select(part => part.ItemClass.GetItemName()).OrderBy(name => name, StringComparer.Ordinal));
            return Names(item.ModificationCount, i => item.GetModification(i)) + "/" +
                Names(item.CosmeticModCount, i => item.GetCosmeticMod(i));
        }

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
            Seed = stack.itemValue.Seed, Quality = stack.itemValue.Quality, Attachments = Parts(stack.itemValue)
        };
    }

    internal sealed class EquipmentTarget
    {
        public int Count;
        public readonly List<SavedItem> Specific = new List<SavedItem>();

        public void Pin(SavedItem item)
        {
            Specific.Add(item);
            Count = Math.Max(Count, Specific.Count);
        }

        public EquipmentTarget Copy()
        {
            var copy = new EquipmentTarget { Count = Count };
            copy.Specific.AddRange(Specific);
            return copy;
        }

        // Assign each physical slot once, even if two tools have identical quality and seed.
        public IEnumerable<(int Slot, int Pin)> Select(string name, ItemStack[] items, bool[] locked = null)
        {
            var available = Enumerable.Range(0, items.Length).Where(i => StorageGrid.SingleSlot(items[i]) &&
                items[i].itemValue.HasQuality && items[i].itemValue.ItemClass.GetItemName() == name)
                .OrderByDescending(i => locked?[i] == true)
                .ThenByDescending(i => items[i].itemValue.Quality).ThenBy(i => items[i].itemValue.UseTimes).ToList();
            for (int pin = 0; pin < Specific.Count; pin++)
            {
                int index = available.FindIndex(i => LoadoutExchange.Exact(items[i], Specific[pin]) &&
                    SavedItem.Parts(items[i].itemValue) == Specific[pin].Attachments);
                if (index < 0) index = available.FindIndex(i => LoadoutExchange.Exact(items[i], Specific[pin]));
                if (index < 0) continue;
                yield return (available[index], pin);
                available.RemoveAt(index);
            }
            foreach (int slot in available.Take(Count - Specific.Count)) yield return (slot, -1);
        }
    }

    internal sealed class Loadout
    {
        public string Name;
        public bool Upgrades = true, CraftMissing = true;
        public SavedItem[] Belt = Array.Empty<SavedItem>();
        public Dictionary<string, EquipmentTarget> Equipment = new Dictionary<string, EquipmentTarget>();
        public int SupplyCount => Keep.Count + Equipment.Count;
        public bool Configured => SupplyCount > 0 || Belt.Length > 0;
        public Dictionary<string, int> Keep = new Dictionary<string, int>();

        public HashSet<string> Limits = new HashSet<string>();

        public bool WantsEquipment(ItemStack stack) => !stack.IsEmpty() &&
            Equipment.TryGetValue(stack.itemValue.ItemClass.GetItemName(), out var target) && target.Specific.Any(item => LoadoutExchange.Exact(stack, item));

        public void PinEquipment(SavedItem item)
        {
            if (!Equipment.TryGetValue(item.Name, out var target)) Equipment.Add(item.Name, target = new EquipmentTarget());
            target.Pin(item);
        }

        public bool SetLimit(string name, bool limited)
        {
            if (!Keep.ContainsKey(name)) return false;
            return limited ? Limits.Add(name) : Limits.Remove(name);
        }

        public Action RemoveSupply(string name)
        {
            bool limited = Limits.Contains(name);
            Equipment.TryGetValue(name, out var gear);
            Keep.TryGetValue(name, out int quantity);
            Equipment.Remove(name);
            Keep.Remove(name);
            Limits.Remove(name);
            return () =>
            {
                if (Equipment.ContainsKey(name) || Keep.ContainsKey(name)) return;
                if (gear != null) Equipment.Add(name, gear);
                else if (quantity > 0) Keep.Add(name, quantity);
                if (limited) Limits.Add(name);
            };
        }

        public static int Quantity(string text, int current, int minimum, int maximum)
        {
            if (!int.TryParse(text, out int value)) return current;
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        public InventoryPicker FindSupply(IEnumerable<string> available, Func<string, string> label, Action<string> selected,
            IEnumerable<(ItemStack Stack, string Location)> equipment = null, string edit = null)
        {
            var choices = new List<(string Name, string Label, Action Apply)>();
            if (edit != null)
            {
                var target = Equipment[edit];
                for (int i = 0; i < target.Specific.Count; i++)
                {
                    int pin = i;
                    choices.Add((edit, $"Use any / {label(edit)} Q{target.Specific[i].Quality} / #{i + 1}",
                        () => target.Specific.RemoveAt(pin)));
                }
            }
            else
            {
                foreach (string name in Keep.Keys.Concat(Equipment.Keys).Concat(available).Distinct())
                {
                    bool saved = Keep.ContainsKey(name) || Equipment.ContainsKey(name);
                    choices.Add((name, (saved ? "Edit" : "Add") + " / " + label(name),
                        () => { if (!saved) Keep.Add(name, 1); }));
                }
            }
            var offered = new HashSet<string>();
            var tools = (equipment ?? Array.Empty<(ItemStack Stack, string Location)>())
                .Where(c => StorageGrid.SingleSlot(c.Stack) && c.Stack.itemValue.HasQuality &&
                    (edit == null || c.Stack.itemValue.ItemClass.GetItemName() == edit) &&
                    !Belt.Any(b => b != null && LoadoutExchange.Exact(c.Stack, b))).ToArray();
            var items = tools.Select(tool => tool.Stack).ToArray();
            var chosen = Equipment.SelectMany(pair => pair.Value.Select(pair.Key, items))
                .Where(match => match.Pin >= 0).ToDictionary(match => match.Slot, match => match.Pin);
            for (int slot = 0; slot < tools.Length; slot++)
            {
                var (stack, location) = tools[slot];
                var item = SavedItem.Capture(stack);
                string name = item.Name;
                if (!Equipment.ContainsKey(name) && offered.Add(name))
                    choices.Add((name, $"Add / {label(name)} / Any", () => Equipment.Add(name, new EquipmentTarget { Count = 1 })));
                if (chosen.TryGetValue(slot, out int pin))
                {
                    if (edit != null)
                        choices[pin] = (name, $"Use any / {label(name)} Q{item.Quality} / {location}", choices[pin].Apply);
                    continue;
                }
                choices.Add((name, $"Choose / {label(name)} Q{item.Quality} / {location}", () => PinEquipment(item)));
            }
            var rows = choices.OrderBy(c => label(c.Name)).ToArray();
            return new InventoryPicker(edit == null ? "Find or add a supply" : "Choose equipment", rows.Select(c => c.Label), -1, index =>
            {
                var row = rows[index];
                row.Apply();
                selected(row.Name);
            }) { Hint = edit == null ? "Any picks the best available. Choose saves a specific item." :
                rows.Length == 0 ? "Put a tool in your backpack or unlock one in storage, then refresh." :
                "Choose saves a specific item. Use any keeps the quantity." };
        }

        public static Loadout Capture(StorageGrid bag, StorageGrid belt, bool lockedOnly)
        {
            var result = CaptureSupplies(bag, lockedOnly);
            result.Belt = belt.Before.Select(SavedItem.Capture).ToArray();
            return result;
        }

        internal static Loadout CaptureSupplies(StorageGrid bag, bool lockedOnly)
        {
            var result = new Loadout();
            for (int i = 0; i < bag.Before.Length; i++)
            {
                var stack = bag.Before[i];
                if (lockedOnly && !bag.Locked[i]) continue;
                if (StorageGrid.SingleSlot(stack) && stack.itemValue.HasQuality)
                {
                    var item = SavedItem.Capture(stack);
                    result.PinEquipment(item);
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
            Equipment = Equipment.ToDictionary(p => p.Key, p => p.Value.Copy()), Keep = new Dictionary<string, int>(Keep), Limits = new HashSet<string>(Limits) };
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
            if (version < 1 || version > 6) throw new InvalidOperationException("Unknown loadout format.");
            string active = input.ReadString();
            while (input.BaseStream.Position < input.BaseStream.Length)
            {
                var entry = new Loadout { Name = input.ReadString(), Upgrades = input.ReadBoolean() };
                entry.CraftMissing = version == 1 || input.ReadBoolean();
                entry.Belt = new SavedItem[input.ReadUInt16()];
                for (int i = 0; i < entry.Belt.Length; i++)
                    if (input.ReadBoolean()) entry.Belt[i] = new SavedItem { Name = input.ReadString(),
                        Count = input.ReadInt32(), Quality = input.ReadUInt16(), Seed = input.ReadUInt16(),
                        Declined = version >= 6 ? input.ReadString() : "" };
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
                        string name = input.ReadString();
                        var target = new EquipmentTarget { Count = version == 4 ? 1 : input.ReadInt32() };
                        int pins = version == 4 ? 1 : input.ReadUInt16();
                        if (target.Count < 1 || pins > target.Count) throw new InvalidDataException("Invalid equipment quantity.");
                        for (int pin = 0; pin < pins; pin++)
                            target.Pin(new SavedItem { Name = name, Count = 1, Quality = input.ReadUInt16(),
                                Seed = input.ReadUInt16(), Attachments = version == 4 ? "" : input.ReadString() });
                        entry.Equipment.Add(name, target);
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
                bool hasDeclines = All.Any(entry => entry.Belt.Any(item => !string.IsNullOrEmpty(item?.Declined)));
                bool hasEquipment = hasDeclines || All.Any(entry => entry.Equipment.Count > 0);
                bool hasLimits = hasEquipment || All.Any(entry => entry.Limits.Count > 0);
                output.Write(hasDeclines ? 6 : hasEquipment ? 5 : hasLimits ? 3 : 2);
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
                        if (hasDeclines) output.Write(item.Declined);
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
                    foreach (var pair in entry.Equipment)
                    {
                        output.Write(pair.Key);
                        output.Write(pair.Value.Count);
                        output.Write(checked((ushort)pair.Value.Specific.Count));
                        foreach (var item in pair.Value.Specific)
                        {
                            output.Write(item.Quality);
                            output.Write(item.Seed);
                            output.Write(item.Attachments);
                        }
                    }
                }
            }
            if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
            else File.Move(path + ".tmp", path);
        }
    }
}
