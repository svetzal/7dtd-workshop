using System;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        InventoryPicker picker;
        bool focusSearch;

        bool Selector(Rect area, string caption, Func<InventoryPicker> choices)
        {
            int direction = 0;
            var e = Event.current;
            if (GUI.enabled && e.type == EventType.ScrollWheel && area.Contains(e.mousePosition) && e.delta.y != 0)
            {
                direction = Math.Sign(e.delta.y);
                e.Use();
            }
            if (Button(new Rect(area.x, area.y, 39, area.height), "<")) direction = -1;
            if (Button(new Rect(area.xMax - 39, area.y, 39, area.height), ">")) direction = 1;
            var center = new Rect(area.x + 40, area.y, area.width - 80, area.height);
            bool open = Button(center, "");
            Text(new Rect(center.x + 5, center.y, center.width - 31, center.height), caption,
                15, Color.white, TextAnchor.MiddleCenter, true, true);
            Text(new Rect(center.xMax - 25, center.y, 23, center.height), "...", 16, Secondary, TextAnchor.MiddleCenter, true);
            if (!open && direction == 0) return false;
            var list = choices();
            if (direction != 0) list.Step(direction);
            else
            {
                picker = list;
                GUI.FocusControl(null);
                focusSearch = true;
                Typing = true;
            }
            return true;
        }

        void DrawPicker()
        {
            var list = picker;
            Typing = true;
            Text(new Rect(15, 45, 390, 46), list.Title, 20, Color.white, bold: true);
            Text(new Rect(406, 45, 71, 46), "Search", 16, Secondary);
            GUI.SetNextControlName("WorkshopPicker");
            baseField ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            string search = GUI.TextField(new Rect(480, 50, 263, 36), list.Search, 64, baseField);
            if (focusSearch && Event.current.type == EventType.Repaint)
            {
                GUI.FocusControl("WorkshopPicker");
                focusSearch = false;
            }
            if (Button(new Rect(748, 50, 79, 36), "Clear")) search = "";
            if (search != list.Search) list.Filter(search);
            if (Button(new Rect(832, 50, 98, 36), "Back"))
            {
                picker = null;
                GUI.FocusControl(null);
                Typing = false;
                return;
            }
            var e = Event.current;
            if (GUI.enabled && e.type == EventType.ScrollWheel && e.delta.y != 0 &&
                new Rect(5, 94, 930, 470).Contains(e.mousePosition))
            {
                list.Turn(Math.Sign(e.delta.y));
                e.Use();
            }
            int start = list.Page * list.PageSize;
            int count = Math.Min(list.PageSize, list.Matches.Length - start);
            if (count == 0)
                Text(new Rect(16, 150, 900, 48), list.Labels.Length == 0 ? "No choices available." : "No matches. Clear the search to see all choices.", 18, Secondary, TextAnchor.MiddleCenter);
            int columns = list.Columns;
            int height = 408 / list.Rows;
            int width = 924 / columns;
            for (int cell = 0; cell < count; cell++)
            {
                int index = list.Matches[start + cell];
                var rect = new Rect(10 + cell % columns * width, 101 + cell / columns * height, width - 5, height - 4);
                bool active = index == list.Selected;
                bool clicked = Button(rect, "", active);
                Text(new Rect(rect.x + 7, rect.y + 2, rect.width - 14, rect.height - 4), list.Labels[index],
                    17, active ? Ink : Color.white, TextAnchor.MiddleCenter, true, true);
                if (clicked)
                {
                    picker = null;
                    Typing = false;
                    GUI.FocusControl(null);
                    list.Choose(cell);
                    return;
                }
            }
            if (list.Create != null)
            {
                if (list.CanCreate(search))
                {
                    if (Button(new Rect(16, 517, 640, 42), "Create category   /   " + search.Trim()))
                    {
                        picker = null;
                        Typing = false;
                        GUI.FocusControl(null);
                        list.Create(search.Trim());
                        return;
                    }
                }
                else Text(new Rect(16, 519, 680, 40), "Choose a category or type a new name (1 to 24 characters).", 16, Secondary);
            }
            else Text(new Rect(16, 519, 690, 40), list.Hint ?? $"{list.Matches.Length} of {list.Labels.Length}   /   Gold marks the current choice", 16, Secondary);
            if (list.Pages <= 1) return;
            if (list.Page > 0 && Button(new Rect(718, 517, 50, 42), "<")) list.Turn(-1);
            Text(new Rect(770, 517, 105, 42), $"{list.Page + 1} / {list.Pages}", 16, Secondary, TextAnchor.MiddleCenter);
            if (list.Page + 1 < list.Pages && Button(new Rect(878, 517, 50, 42), ">")) list.Turn(1);
        }
    }
}
