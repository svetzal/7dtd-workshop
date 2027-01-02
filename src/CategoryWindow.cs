using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly string[] storageViews = { "In box", "Backpack", "Pinned", "Previously stored here", "Accepted categories" };
        string[] ruleNames = Array.Empty<string>();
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
            if (filter == null || showingReceipt ||
                (navigation.Inventory == InventoryPage.Homes && (!boxDetail || storageView == StorageView.Rules)) ||
                (navigation.Inventory == InventoryPage.Loadouts && loadoutView != LoadoutView.Supplies)) return false;
            return Selector(navigation.Inventory == InventoryPage.Loadouts ? new Rect(128, 49, 278, 38) : new Rect(166, 49, 394, 38), filter.Selected, () => filter.Picker(SelectCategory));
        }

        bool ItemWithCategory(Rect area, string name, string detail = null)
        {
            Text(new Rect(area.x, area.y, area.width, 33), ItemLabel(name), 15, Color.white, wrap: true);
            var link = new Rect(area.x, area.y + 33, area.width, 18);
            if (GUI.enabled && link.Contains(Event.current.mousePosition)) Fill(link, Selected);
            Text(link, categories.For(name) + "  ..." + (detail == null ? "" : "    " + detail), 14, Secondary);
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

        StorageGrid CheckBox(StorageGrid box, string key)
        {
            var player = GameManager.Instance.World.GetPrimaryPlayer();
            CheckInventoryAccess(player);
            if (inventorySite != Bases.Selected || !Bases.IsCurrent(inventory.Memory))
                throw new InvalidOperationException("Box unavailable. Refresh to review.");
            var current = new InventorySurvey(GameManager.Instance.World, player, inventorySite, inventoryOptions, categories);
            var fresh = current.Containers.FirstOrDefault(c => c.Key == key);
            if (fresh == null || current.Boxes[fresh.Index].Grid != box.Grid || current.Boxes[fresh.Index].Overflow)
                throw new InvalidOperationException("Box unavailable. Refresh to review.");
            return current.Boxes[fresh.Index];
        }

        void DrawRules(StorageGrid box, string key, int offset, int rows)
        {
            int assigned = ruleNames.Count(n => categories.RoutesTo(key, n));
            Text(new Rect(172, 49, 390, 38), $"{assigned} categories routed here", 16, Secondary);
            for (int i = offset; i < Math.Min(ruleNames.Length, offset + rows); i++)
            {
                int y = 179 + (i - offset) * 55;
                string category = ruleNames[i];
                bool here = categories.RoutesTo(key, category);
                var others = boxChoices.Where(b => b.Key != key && !inventory.Boxes[b.Index].Overflow &&
                    categories.RoutesTo(b.Key, category)).Select(b => b.Label).ToArray();
                string status = here ? "This box" : "No rule here";
                if (others.Length > 0)
                    status = (here ? "This box and " : "Routes to ") + others[0] +
                        (others.Length > 1 ? $" +{others.Length - 1}" : "");
                Fill(new Rect(5, y, 929, 52), i % 2 == 0 ? Slate : Ink);
                Text(new Rect(17, y, 232, 52), category, 16, Color.white, bold: true, wrap: true);
                Text(new Rect(255, y, 435, 52), status, 15, here ? Complete : Secondary, wrap: true);
                if (!Button(new Rect(700, y + 5, 226, 42), here ? "Remove rule here" : "Route here")) continue;
                CheckBox(box, key);
                categories.SetRoute(key, category, !here);
                RefreshInventory();
                inventoryMessage = here ? $"Removed {category} rule from {box.Label}." : $"Stash routes {category} to {box.Label}.";
                return;
            }
            if (inventoryMessage != null) return;
            Text(new Rect(14, 515, 604, 49), "Changes save immediately. General storage takes unmatched loot.", 15, Secondary, wrap: true);
            if (Button(new Rect(625, 515, 305, 49), box.General ? "Stop general storage" : "Use as general storage"))
            {
                CheckBox(box, key);
                categories.SetGeneral(key, !box.General);
                ResetInventory();
            }
        }

        bool DrawStorageControls(StorageGrid box, string key)
        {
            for (int i = 0; i < storageViews.Length; i++)
            {
                if (!Button(new Rect(6 + i * 155 + (i > 3 ? 78 : 0), 145, i < 3 ? 152 : 230, 31), storageViews[i], i == (int)storageView)) continue;
                storageView = (StorageView)i;
                ResetInventory();
                return true;
            }
            if (storageView == StorageView.Rules) return false;
            if (homeItems.Count == 0)
                Text(new Rect(16, 200, 900, 40), filter.Selected == ItemCategories.All ?
                    "No eligible items in this view." : "No matches. Select All categories to see other items.", 17, Secondary);

            int count = storageView == StorageView.Contents ? homeItems.Count(r => r.Local?.Pinned != true) : 0;
            if (count > 0 && FooterAction(filter.Selected == ItemCategories.All ? $"Pin all contents ({count})" : $"Pin filtered ({count})"))
            {
                var current = CheckBox(box, key);
                int added = StorageRow.PinContents(inventory.Memory, key, current, homeItems);
                ResetInventory();
                inventoryMessage = $"Pinned {added} item types to {box.Label}.";
                return true;
            }
            if (string.IsNullOrEmpty(inventoryMessage))
            {
                Text(new Rect(14, 515, 690, 24), "Pin here saves immediately. No items move. Equipment pins apply to Stash only.", 15);
                Text(new Rect(14, 539, 690, 24), loadouts.Active == null ?
                    "Restock tops up existing stacks. Set Carry in Loadouts to refill from zero." :
                    "Restock follows Carry quantities from " + loadouts.Active.Name + ".", 15, Secondary);
            }
            return false;
        }
    }
}
