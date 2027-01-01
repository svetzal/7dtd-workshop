using System;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly string[] carryChoices = { "Carry", "Up to" };
        string editingNumber, numberText;
        Action commitNumber;
        Rect editingField;

        void FinishQuantity()
        {
            if (commitNumber == null) return;
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (!enter && (e.type != EventType.MouseDown || editingField.Contains(e.mousePosition))) return;
            var commit = commitNumber;
            commitNumber = null;
            editingNumber = null;
            GUI.FocusControl(null);
            if (enter) e.Use();
            commit();
        }

        // Craft drafts replan as the player types. Persistent settings commit on Enter or click-away.
        void QuantityInput(Rect field, string key, int current, int minimum, int maximum, Action<int> update,
            string draft = null, bool invalid = false)
        {
            float width = draft == null ? 50 : 40;
            if (Button(new Rect(field.x - width - 5, field.y, width, field.height), "-"))
                update(Math.Max(minimum, current - 1));
            number ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            Fill(new Rect(field.x - 2, field.y - 2, field.width + 4, field.height + 4), invalid ? Red : Gold);
            Fill(field, Ink);
            GUI.SetNextControlName(key);
            string text = GUI.TextField(field, draft ?? (editingNumber == key ? numberText : current.ToString()), 10, number);
            bool focused = GUI.GetNameOfFocusedControl() == key;
            if (draft != null)
            {
                Typing = focused;
                if (text != draft) SetCount(text);
                var e = Event.current;
                if (focused && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
                {
                    GUI.FocusControl(null);
                    e.Use();
                }
            }
            else if (focused)
            {
                Typing = true;
                if (editingNumber != key)
                {
                    editingField = field;
                    editingNumber = key;
                    commitNumber = () => update(Loadout.Quantity(numberText, current, minimum, maximum));
                }
                numberText = text;
            }
            if (Button(new Rect(field.xMax + 5, field.y, width, field.height), "+"))
                update(current >= maximum ? maximum : current + 1);
        }

        bool RemoveButton(Rect rect)
        {
            bool click = Button(rect, "");
            var color = rect.Contains(Event.current.mousePosition) ? Warn : Color.white;
            float x = rect.center.x - 12, y = rect.center.y - 13;
            Fill(new Rect(x + 7, y, 9, 3), color);
            Fill(new Rect(x, y + 4, 23, 3), color);
            Fill(new Rect(x + 3, y + 9, 17, 16), color);
            for (int i = 0; i < 3; i++) Fill(new Rect(x + 6 + 5 * i, y + 11, 2, 11), Ink);
            return click;
        }

        void SaveStatus(Rect area, bool dirty, string detail = "")
        {
            Text(area, (dirty ? "Unsaved changes" : "Saved") + detail, 17, dirty ? Warn : Secondary, bold: true);
        }

        void ResultPanel(string message, bool warning)
        {
            Fill(new Rect(5, 515, 701, 49), warning ? Blocked : Slate);
            Text(new Rect(15, 515, 680, 49), message, 16, Color.white, wrap: true);
        }

        void Replacement(Rect area, string before, string after)
        {
            Text(area, before, 15, Warn);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(area.x, area.center.y, Math.Min(area.width, label.CalcSize(new GUIContent(before)).x), 2), Warn);
            Text(new Rect(area.xMax + 4, area.y, 322, area.height), ">  " + after, 15, Complete);
        }

        void ChangedPreview((string Before, string After) change, string message)
        {
            Fill(new Rect(5, 515, 701, 49), Blocked);
            Text(new Rect(15, 515, 680, 24), message, 15, Color.white);
            Replacement(new Rect(15, 539, 335, 25), change.Before, change.After);
        }

        bool FooterAction(string caption) => Button(new Rect(711, 515, 220, 49), caption);

        int Choice(Rect area, string[] choices, int selectedIndex, int gap = 6)
        {
            float step = (area.width + gap) / choices.Length;
            for (int i = 0; i < choices.Length; i++)
                if (Button(new Rect(area.x + i * step, area.y, step - gap, area.height), choices[i], selectedIndex == i)) return i;
            return selectedIndex;
        }
    }
}
