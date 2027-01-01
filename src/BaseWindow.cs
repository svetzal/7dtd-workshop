using System;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        GUIStyle baseField;
        bool comparing, adding, confirming, shutDownIdle;
        int choicePage, editRadius;
        WorkshopBase editing;
        string baseName, baseError;

        void Assign(CraftRow row, WorkshopBase site)
        {
            craftChange = null;
            row.Proposal.Location = site;
            XUiC_WorkshopPlan.SaveDraft();
            Changed = true;
            comparing = false;
            detailPage = 0;
            results = null;
        }

        InventoryPicker CraftLocations(CraftRow row)
        {
            var labels = new System.Collections.Generic.List<string> { "Auto" };
            foreach (var option in row.Choices) labels.Add(option.Site.Name);
            return new InventoryPicker("Select crafting location", labels,
                row.Choices.FindIndex(option => option.Site == row.Proposal.Location) + 1,
                index => Assign(row, index == 0 ? null : row.Choices[index - 1].Site));
        }

        void DrawLocations(CraftRow row)
        {
            Text(new Rect(350, 102, 570, 36), "CRAFT " + row.Name + " AT", 17, Color.white, bold: true);
            bool automatic = row.Proposal.Location == null;
            if (Button(new Rect(345, 145, 173, 42), "Auto", automatic)) Assign(row, null);
            Text(new Rect(530, 145, 396, 42), Bases.Locations.Count == 1 ?
                "Pin a location in Bases to compare sites." :
                Settings.Preference == RecipePreference.Fastest ? "Fastest eligible saved base" :
                "Fewest inputs, then fastest saved base", 15);
            const int size = 5;
            int pages = Math.Max(1, (row.Choices.Count + size - 1) / size);
            choicePage = Math.Min(choicePage, pages - 1);
            for (int i = 0; i < size; i++)
            {
                int index = choicePage * size + i;
                if (index >= row.Choices.Count) break;
                var option = row.Choices[index];
                int y = 195 + 53 * i;
                Fill(new Rect(345, y, 584, 50), option.Warning == null ? Ink : Blocked);
                if (Button(new Rect(345, y, 211, 50), option.Site.Name, row.Site == option.Site))
                    Assign(row, option.Site);
                Text(new Rect(566, y, 353, 50), option.Warning ??
                    $"Ready   /   {option.Inputs:N0} inputs   /   ~{Report.Duration(option.Seconds)}",
                    14, option.Warning == null ? Complete : Color.white, wrap: true);
            }
            if (Button(new Rect(345, 464, 208, 42), "Manage bases")) OpenLocations();
            if (pages > 1 && Button(new Rect(742, 464, 187, 42), $"More {choicePage + 1}/{pages}  >"))
                choicePage = (choicePage + 1) % pages;
        }

        void BeginEdit(bool create)
        {
            editing = Bases.Selected;
            adding = create;
            baseName = adding ? "" : editing.Name;
            shutDownIdle = adding || editing.ShutDownIdle;
            editRadius = adding ? Radius : editing.Radius;
            baseError = null;
            confirming = false;
            GUI.FocusControl(null);
        }

        void SaveBase(bool remove)
        {
            var player = GameManager.Instance.World?.GetPrimaryPlayer();
            if (player == null || player.IsDead() || GameManager.Instance.IsPaused() ||
                !Application.isFocused || !ConnectionManager.Instance.IsSinglePlayer) return;
            try
            {
                bool busy = history.Uses(editing);
                if (remove) Bases.Remove(busy);
                else if (adding) Bases.Add(baseName, player.position, editRadius, shutDownIdle);
                else Bases.Edit(baseName, editRadius, busy, shutDownIdle);
                if (!adding)
                {
                    XUiC_WorkshopPlan.SaveDraft();
                    history.Save();
                }
                BeginEdit(remove);
                Changed = true;
                results = null;
            }
            catch (Exception error)
            {
                baseError = error is ArgumentException ? error.Message : "Could not save bases. Check the game log.";
                if (!(error is ArgumentException)) Debug.LogException(error);
            }
        }

        void DrawBases(int offset, int rows)
        {
            if (editing != Bases.Selected) BeginEdit(Bases.Selected == Bases.Nearby);
            if (!adding && Button(new Rect(714, 49, 213, 38), "New base")) BeginEdit(true);
            Fill(new Rect(2, 96, 347, 470), Slate);
            Fill(new Rect(354, 96, 584, 470), Slate);
            for (int i = offset; i < Math.Min(Bases.Locations.Count, offset + rows); i++)
            {
                var site = Bases.Locations[i];
                int y = 100 + 77 * (i - offset);
                var rect = new Rect(6, y, 339, 73);
                Fill(rect, site == editing ? Selected : rect.Contains(Event.current.mousePosition) ? Cell : Ink);
                Text(new Rect(16, y, 228, 36), site.Name, 18, Color.white, bold: true);
                Text(new Rect(246, y, 90, 36), $"{site.Radius} m", 16, Secondary, TextAnchor.MiddleRight);
                string status = site.AutoPause != null ? "Auto paused" : site.Automatic ? "Auto-load on" : site.Active ? "Active" : "Idle";
                Text(new Rect(16, y + 34, 319, 32), (site == Bases.Nearby ? "Around you" : site.Coordinates) +
                    $"   /   {status}   /   {site.Reserve}%", 14, Secondary);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    Bases.Select(site);
                    BeginEdit(site == Bases.Nearby);
                    Changed = true;
                }
            }

            bool dirty = !adding && (baseName != editing.Name || editRadius != editing.Radius || shutDownIdle != editing.ShutDownIdle);
            var heading = new Rect(374, 106, 390, 41);
            if (adding) Text(heading, "New base at your location", 19, Color.white, bold: true);
            else SaveStatus(heading, dirty, $"   /   Active {editing.Radius} m");
            if (dirty && Button(new Rect(769, 106, 143, 41), "Discard")) { BeginEdit(false); return; }
            GUI.SetNextControlName("WorkshopBaseName");
            baseField ??= new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            baseName = GUI.TextField(new Rect(374, 154, 538, 46), baseName, 20, baseField);
            Typing = GUI.GetNameOfFocusedControl() == "WorkshopBaseName";
            Text(new Rect(374, 204, 538, 34), "Unique name, up to 20 characters", 15, Secondary);
            Text(new Rect(374, 247, 538, 34), "Workstations and storage within", 17);
            for (int i = 1; i <= 6; i++)
                if (Button(new Rect(374 + (i - 1) * 91, 286, 83, 42), $"{5 * i} m", editRadius == 5 * i))
                    editRadius = 5 * i;
            Text(new Rect(374, 339, 396, 44), "Turn off idle stations after 10 seconds", 17);
            if (Button(new Rect(782, 339, 130, 44), shutDownIdle ? "ON" : "OFF", shutDownIdle))
                shutDownIdle = !shutDownIdle;
            if (confirming)
            {
                if (Button(new Rect(374, 397, 259, 44), "Cancel")) confirming = false;
            }
            else if (Button(new Rect(374, 397, 259, 44), adding ? "Pin base here" : "Save changes")) SaveBase(false);
            if (!adding && Button(new Rect(646, 397, 266, 44), confirming ? "Remove this base" : "Remove base"))
            {
                if (confirming) SaveBase(true);
                else confirming = true;
            }
            if (baseError != null)
            {
                Fill(new Rect(366, 447, 559, 60), Blocked);
                Text(new Rect(378, 447, 535, 60), baseError, 15, Color.white, wrap: true);
            }
            else Text(new Rect(374, 447, 538, 60), "Select a location on the left to set its reserve and Auto-load in Forges. Assign each order separately in Plan.", 16, Color.white, wrap: true);
            if (Button(new Rect(374, 512, 538, 44), "Forges   /   " + editing.Name + "   >")) RequestedTab = WorkshopTabs.Forges;
        }
    }
}
