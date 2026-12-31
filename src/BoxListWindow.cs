using System;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        internal static string Occupancy(StorageGrid box)
        {
            int used = box.Before.Count(stack => !stack.IsEmpty());
            int free = box.Before.Where((stack, i) => stack.IsEmpty() && !box.Locked[i]).Count();
            string state = used == box.Before.Length ? "Full" : free == 0 ? "No free slots" : $"{free} free";
            return $"{used}/{box.Before.Length}   {state}";
        }

        void DrawBoxList(int offset, int rows)
        {
            void Open(int i)
            {
                PlayerPrefs.SetString(BoxPreference, boxChoices[i].Key);
                boxDetail = true;
                storageView = StorageView.Contents;
                filters.Remove(InventoryPage.Homes);
                ResetInventory();
            }

            if (Button(new Rect(320, 100, 610, 41), $"Find a box   ({boxChoices.Length})"))
            {
                focusSearch = true;
                picker = new InventoryPicker("Select storage", boxChoices.Select(b => b.Label), boxIndex, Open);
                return;
            }
            Text(new Rect(14, 145, 340, 32), "BOX", 15, bold: true);
            Text(new Rect(366, 145, 165, 32), "SLOTS", 15, bold: true);
            Text(new Rect(540, 145, 380, 32), "ACCEPTED CATEGORIES", 15, bold: true);
            for (int i = offset; i < Math.Min(boxChoices.Length, offset + rows); i++)
            {
                var choice = boxChoices[i];
                var box = inventory.Boxes[choice.Index];
                int y = 179 + (i - offset) * 55;
                var area = new Rect(5, y, 929, 52);
                Fill(area, area.Contains(Event.current.mousePosition) ? Selected : i % 2 == 0 ? Slate : Ink);
                Text(new Rect(14, y, 345, 52), choice.Label, 16, wrap: true);
                Text(new Rect(366, y, 170, 52), Occupancy(box), 15, Secondary);
                var rules = categories.Names.Where(n => categories.RoutesTo(choice.Key, n)).ToArray();
                string summary = rules.Length == 0 ? "None" : string.Join(", ", rules.Take(2)) +
                    (rules.Length > 2 ? $"   +{rules.Length - 2}" : "");
                Text(new Rect(540, y, 345, 52), box.Overflow ? "Overflow" : box.General ? "General storage   /   " + summary : summary, 15, wrap: true);
                Text(new Rect(895, y, 30, 52), ">", 17);
                if (GUI.Button(area, GUIContent.none, GUIStyle.none)) { Open(i); return; }
            }
            Text(new Rect(14, 515, 910, 49), "Choose a box to see its contents, pin items or change accepted categories.", 16, Secondary);
        }
    }
}
