using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly string[] storageViews = { "In box", "Backpack", "Pinned", "Remembered" };
        StorageView storageView;
        ItemCategories categories;
        CategoryFilter filter;
        readonly Dictionary<InventoryPage, string> filters = new Dictionary<InventoryPage, string>();

        void SelectCategory(string category)
        {
            filters[navigation.Inventory] = category;
            ResetInventory();
        }

        bool DrawCategoryFilter()
        {
            if (filter == null || showingReceipt || (navigation.Inventory == InventoryPage.Loadouts &&
                loadoutView != LoadoutView.Supplies)) return false;
            return Selector(new Rect(166, 49, 394, 38), filter.Selected, () => filter.Picker(SelectCategory));
        }

        bool ItemWithCategory(Rect area, string name)
        {
            Text(new Rect(area.x, area.y, area.width, 33), ItemLabel(name), 15, Color.white, wrap: true);
            var link = new Rect(area.x, area.y + 33, area.width, 18);
            if (GUI.enabled && link.Contains(Event.current.mousePosition)) Fill(link, Selected);
            Text(link, categories.For(name) + "  ...", 14, Secondary);
            if (!GUI.Button(link, GUIContent.none, GUIStyle.none)) return false;
            string[] choices = categories.Names.ToArray();
            void Set(string category)
            {
                CheckInventoryAccess(GameManager.Instance.World.GetPrimaryPlayer());
                categories.Assign(name, category);
                SelectCategory(filter.Selected == ItemCategories.All ? ItemCategories.All : categories.For(name));
            }
            string original = ItemCategories.Default(ItemClass.GetItemClass(name, false));
            picker = new InventoryPicker("Category for " + ItemLabel(name),
                new[] { "Default (" + original + ")" }.Concat(choices),
                Array.IndexOf(choices, categories.For(name)) + 1,
                i => Set(i == 0 ? null : choices[i])) { Create = Set, CanCreate = categories.CanCreate };
            GUI.FocusControl(null);
            focusSearch = Typing = true;
            return true;
        }

        bool DrawStorageControls(StorageGrid box, string key)
        {
            for (int i = 0; i < storageViews.Length; i++)
            {
                if (!Button(new Rect(6 + i * 232, 145, 229, 31), storageViews[i], i == (int)storageView)) continue;
                storageView = (StorageView)i;
                ResetInventory();
                return true;
            }
            if (homeItems.Count == 0)
                Text(new Rect(16, 200, 900, 40), filter.Selected == ItemCategories.All ?
                    "No eligible items in this view." : "No matches. Select All categories to see other items.", 17, Secondary);

            int count = storageView == StorageView.Contents ? homeItems.Count(r => r.Local?.Pinned != true) : 0;
            if (count > 0 && Button(new Rect(711, 515, 220, 49),
                filter.Selected == ItemCategories.All ? $"Pin all contents ({count})" : $"Pin filtered ({count})"))
            {
                var player = GameManager.Instance.World.GetPrimaryPlayer();
                CheckInventoryAccess(player);
                var current = new InventorySurvey(GameManager.Instance.World, player, inventorySite, inventoryOptions);
                var fresh = current.Containers.FirstOrDefault(c => c.Key == key);
                if (fresh == null || current.Boxes[fresh.Index].Grid != box.Grid)
                    throw new InvalidOperationException("Box unavailable. Refresh to review.");
                int added = StorageRow.PinContents(current.Memory, key, current.Boxes[fresh.Index], homeItems);
                ResetInventory();
                inventoryMessage = $"Pinned {added} item types to {box.Label}.";
                return true;
            }
            if (string.IsNullOrEmpty(inventoryMessage))
            {
                Text(new Rect(14, 515, 690, 24), "Pins make this box a preferred Stash and Restock location. Click a category to edit it.", 15);
                Text(new Rect(14, 539, 690, 24), loadouts.Active == null ?
                    "Restock tops up existing stacks. Set Keep in Loadouts to refill from zero." :
                    "Restock follows Keep quantities from " + loadouts.Active.Name + ".", 15, Secondary);
            }
            return false;
        }
    }
}
