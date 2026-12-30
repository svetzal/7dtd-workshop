using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Workshop
{
    internal sealed class ItemCategories
    {
        public const string All = "All categories";
        static readonly string[] defaults = { "Ammunition", "Weapons", "Tools", "Mods", "Armour",
            "Food", "Drinks", "Medical", "Resources", "Building", "Books", "Other" };

        readonly string path;
        Dictionary<string, string> assignments = new Dictionary<string, string>();
        public IEnumerable<string> Names => defaults.Concat(assignments.Values).Distinct().OrderBy(s => s);

        public ItemCategories(string directory)
        {
            path = Path.Combine(directory, "WorkshopCategories.txt");
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadLines(path))
            {
                var fields = line.Split('\t');
                if (fields.Length == 2 && Valid(fields[1])) assignments[fields[0]] = fields[1];
            }
        }

        public static string Default(ItemClass item)
        {
            if (item == null) return "Other";
            if (item is ItemClassModifier) return "Mods";
            string name = item.GetItemName();
            bool Prefix(string value) => name.StartsWith(value, StringComparison.OrdinalIgnoreCase);
            bool Group(string value) => item.Groups?.Contains(value, StringComparer.OrdinalIgnoreCase) == true;
            if (Group("Resources") && Group("Chemicals")) return "Resources";
            if (Group("Ammo") || Prefix("ammo")) return "Ammunition";
            if (Group("Medical") || Group("CFMedical") || Prefix("medical")) return "Medical";
            if (Group("Books") || Group("BooksOnly") || Group("SchematicsOnly") || Group("TCReading")) return "Books";
            if (Group("Armour") || Group("Armor") || Group("Clothing")) return "Armour";
            if (Prefix("drink") || Group("CFDrink/Cooking")) return "Drinks";
            if (Prefix("food") || Group("Food/Cooking")) return "Food";
            if (Group("Tools/Traps") || Prefix("tool")) return "Tools";
            if (Group("Ranged Weapons") || Group("Melee Weapons") || Group("Ammo/Weapons")) return "Weapons";
            if (Group("Resources") || Group("Chemicals") || Prefix("resource")) return "Resources";
            if (Group("Building") || Group("advBuilding") || item.IsBlock()) return "Building";
            return "Other";
        }

        public string For(string name) => assignments.TryGetValue(name, out string category)
            ? category : Default(ItemClass.GetItemClass(name, false));

        static bool Valid(string name) => name.Length > 0 && name.Length <= 24 && !name.Any(char.IsControl) &&
            !string.Equals(name, All, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(name, "Default", StringComparison.OrdinalIgnoreCase);

        public bool CanCreate(string name) => Valid(name.Trim()) && !Names.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

        public void Assign(string item, string category)
        {
            var updated = new Dictionary<string, string>(assignments);
            if (category == null) updated.Remove(item);
            else
            {
                category = category.Trim();
                if (!Valid(category)) throw new InvalidOperationException("Choose a category name with 1 to 24 characters.");
                updated[item] = Names.FirstOrDefault(n => string.Equals(n, category, StringComparison.OrdinalIgnoreCase)) ?? category;
            }
            string temp = path + ".tmp";
            File.WriteAllLines(temp, updated.Select(p => p.Key + "\t" + p.Value));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
            assignments = updated;
        }
    }

    // Count distinct item types before the transfer planner reserves slots or ingredients.
    internal sealed class CategoryFilter
    {
        readonly Dictionary<string, string> items = new Dictionary<string, string>();
        readonly ItemCategories categories;
        public readonly string Selected;

        public CategoryFilter(ItemCategories categories, string selected)
        {
            this.categories = categories;
            Selected = selected;
        }

        public bool Include(string item)
        {
            if (!items.TryGetValue(item, out string group)) items[item] = group = categories.For(item);
            return Selected == ItemCategories.All || group == Selected;
        }

        public InventoryPicker Picker(Action<string> choose)
        {
            var names = new[] { ItemCategories.All }.Concat(categories.Names).ToArray();
            var counts = items.Values.ToLookup(s => s);
            return new InventoryPicker("Filter by category",
                names.Select(n => $"{n}  ({(n == ItemCategories.All ? items.Count : counts[n].Count())})"),
                Array.IndexOf(names, Selected), i => choose(names[i]));
        }
    }
}
