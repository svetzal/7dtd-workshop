using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        static readonly Color Gold = new Color(.92f, .84f, .63f);
        static readonly Color Secondary = new Color(.83f, .83f, .83f);
        static readonly Color Ink = new Color(.045f, .045f, .045f, .97f);
        static readonly Color Slate = new Color(.22f, .22f, .22f, .97f);
        static readonly Color Cell = new Color(.34f, .34f, .34f, .96f);
        static readonly Color Selected = new Color(.42f, .38f, .26f);
        static readonly Color Blocked = new Color(.24f, .012f, .018f);
        static readonly Color Red = new Color(1f, .18f, .14f);
        static readonly Color Warn = new Color(1f, .65f, .36f);
        readonly Dictionary<string, (Material Material, Rect UV, float Aspect)> icons = new Dictionary<string, (Material, Rect, float)>();
        readonly Dictionary<MaterialKind, string> materialIcons = new Dictionary<MaterialKind, string>();
        string MaterialIcon(MaterialKind material)
        {
            if (!materialIcons.TryGetValue(material, out string name))
                materialIcons[material] = name = Survey.MaterialIcon(material);
            return name;
        }

        GUIStyle label, number;
        int selected = -1, detailPage, resultIndex;
        string quantity;

        static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Text(Rect rect, string value, int size = 17, Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            label ??= new GUIStyle(GUI.skin.label) { richText = false, clipping = TextClipping.Clip };
            label.normal.textColor = color ?? Color.white;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = align;
            label.wordWrap = wrap;
            GUI.Label(rect, value, label);
        }

        bool Button(Rect rect, string value, bool active = false)
        {
            bool over = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Fill(rect, Ink);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), active ? Gold : over ? Selected : Cell);
            Text(rect, value, 17, active ? Ink : Color.white, TextAnchor.MiddleCenter, true);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        void Icon(Rect box, string name)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(name)) return;
            if (!icons.TryGetValue(name, out var icon) || !icon.Material)
            {
                var atlas = ui.GetAtlasByName("ItemIconAtlas", name);
                var sprite = atlas?.GetSprite(name);
                var material = atlas?.spriteMaterial;
                if (sprite == null || !material || sprite.height <= 0 || sprite.width <= 0) return;
                var sheet = material.mainTexture;
                if (!sheet) return;
                float w = sheet.width, h = sheet.height;
                icon = (material, new Rect(sprite.x / w, 1 - (sprite.y + sprite.height) / h,
                    sprite.width / w, sprite.height / h), (float)sprite.width / sprite.height);
                icons[name] = icon;
            }
            var texture = icon.Material.mainTexture;
            if (!texture) return;
            var tile = IconTile(box, icon.Aspect);
            Fill(box, tile.Background);
            // Use the game's sprite shader without tinting the artwork or changing the shared material.
            Graphics.DrawTexture(tile.Bounds, texture, icon.UV, 0, 0, 0, 0, tile.Tint, icon.Material);
        }

        internal static (Rect Bounds, Color Background, Color Tint) IconTile(Rect box, float aspect)
        {
            var center = box.center;
            if (box.width > box.height * aspect) box.width = box.height * aspect;
            else box.height = box.width / aspect;
            box.center = center;
            return (box, new Color(Ink.r, Ink.g, Ink.b, 1f), Color.white);
        }

        static readonly string Release = "v" + typeof(Diagnostics).Assembly.GetName().Version.ToString(3);

        internal static (string Context, string Indicator) Header(string status)
        {
            // The loader sends either a session revision, base coverage or a warning, then optional Auto status.
            const string separator = "     Auto ";
            int split = status.IndexOf(separator, StringComparison.Ordinal);
            string context = split < 0 ? status : status.Substring(0, split);
            string auto = split < 0 ? "" : "Auto-load " + status.Substring(split + separator.Length) + "    ";
            const string prefix = "Revision ";
            if (context.StartsWith(prefix, StringComparison.Ordinal))
                return ("", auto + Release + "+r" + context.Substring(prefix.Length));
            return (context, auto + Release);
        }

        public void Draw(int tab, int offset, int rows, string status)
        {
            if (tab == WorkshopTabs.Craft && GUI.enabled && !Changed && !craftChange.HasValue && Time.unscaledTime >= nextPreview)
            {
                nextPreview = Time.unscaledTime + 1;
                RefreshPanel(0);
            }
            if (live.Due(tab, GUI.enabled, Time.unscaledTime, navigation.Stations)) RefreshPanel(tab);
            DrawFrame(tab, offset, rows, status);
        }

        void DrawFrame(int tab, int offset, int rows, string status)
        {
            float scale = WorkshopLayout.Scale(Screen.width, Screen.height);
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 940 * scale) / 2,
                (Screen.height - 614 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            try
            {
                GUI.color = Color.white;
                if (tab != navigation.Current && picker != null) RefreshInventory();
                if (tab != navigation.Current) review = null;
                DrawNavigation(tab, status);
                Fill(new Rect(2, 44, 936, 48), Slate);
                if (review != null)
                {
                    if (requested.HasValue) review = null;
                    else { DrawUpgradeReview(); return; }
                }
                if (tab != WorkshopTabs.Inventory && !inventoryNeedsScan) RefreshInventory();
                if ((tab == WorkshopTabs.Home || tab == WorkshopTabs.Dew || tab == WorkshopTabs.Craft) && picker != null) { DrawPicker(); return; }
                if (tab != WorkshopTabs.Home && picker == null) Text(new Rect(17, 44, tab == WorkshopTabs.Craft ? 191 : 350, 48), PanelTitle(tab), 22, Color.white, bold: true);
                if (tab == WorkshopTabs.Settings)
                {
                    Typing = false;
                    if (navigation.Settings == SettingsPage.Inventory) { FinishQuantity(); DrawInventoryOptions(); }
                    else if (navigation.Settings == SettingsPage.Shortcuts) DrawShortcuts();
                    else DrawSettings();
                    Text(new Rect(16, 574, 800, 32), navigation.Settings == SettingsPage.Inventory && editOverflow != inventoryOptions.Overflow ? "Unsaved box name. Save or discard it. Other changes save immediately." : "Changes save immediately.", 16, Secondary);
                    Text(new Rect(800, 574, 124, 32), "Esc close", 16, Secondary, TextAnchor.MiddleRight);
                    return;
                }
                if (tab != WorkshopTabs.Craft) Typing = false;
                if (tab == WorkshopTabs.Home) { DrawHome(); return; }
                if (tab == WorkshopTabs.Craft) DrawJobs(offset, rows);
                else if (tab == WorkshopTabs.Dew) DrawDew(offset, rows);
                else if (tab == WorkshopTabs.Forges) DrawForges(offset, rows);
                else if (tab == WorkshopTabs.Bases && navigation.Stations) DrawWorkstations(offset, rows);
                else if (tab == WorkshopTabs.Bases) DrawBases(offset, rows);
                else if (tab == WorkshopTabs.Inventory)
                {
                    DrawInventory(offset, rows);
                    if (picker != null) return;
                }
                else DrawProgress(offset, rows);
                int count = LineCount(tab);
                int last = Math.Max(1, (count + rows - 1) / rows);
                if (offset > 0 && Button(new Rect(10, 575, 40, 31), "<")) PageStep = -1;
                Text(new Rect(52, 575, 74, 31), $"{offset / rows + 1} / {last}", 16, Secondary, TextAnchor.MiddleCenter);
                if (offset + rows < count && Button(new Rect(128, 575, 40, 31), ">")) PageStep = 1;
                int skipped = tab == WorkshopTabs.Forges ? forgeSkipped : tab == WorkshopTabs.Craft ? scanSkipped : 0;
                bool failed = refreshFailed;
                string hint = tab == WorkshopTabs.Craft ? "Draft auto-saves. Submit spends materials." :
                    tab == WorkshopTabs.Dew ? "Storage only    /    Locked slots protected" :
                    tab == WorkshopTabs.Inventory && navigation.Inventory == InventoryPage.Find ? "Read only    /    Refreshes every 2 seconds" :
                    tab == WorkshopTabs.Inventory ? "Stash   " + InventoryKeys.Label(false) + "      Restock   " + InventoryKeys.Label(true) :
                    tab == WorkshopTabs.Bases ? (navigation.Stations ? "Player and selected base" : "Select a location to manage its forges") :
                    tab == WorkshopTabs.Progress && watched < 0 && PlayerRows > 0 ? "Player queue    /    Game handles delivery" :
                    tab == WorkshopTabs.Progress ? "Live station queues    /    " + deliveryChoices[(int)Settings.Pickup] :
                    "Alt+Up reserve     Alt+\\ Auto-load";
                if (skipped > 0) hint = $"Skipped {skipped} unreadable stations or boxes";
                if (failed) hint = "Live update failed. Retrying...";
                Text(new Rect(180, 574, 410, 32), hint, 15, failed || skipped > 0 ? Warn : Secondary);
                Text(new Rect(594, 574, 330, 32), "Alt+Down refresh      Esc close", 16, Secondary, TextAnchor.MiddleRight);
            }
            finally { GUI.color = color; GUI.matrix = matrix; }
        }

        void SelectJob(int index)
        {
            comparing = false;
            selected = index;
            quantity = jobs[index].Count.ToString();
            InvalidQuantity = false;
            detailPage = 0;
            GUI.FocusControl(null);
        }

        void SetCount(string value)
        {
            craftChange = null;
            quantity = value;
            InvalidQuantity = !XUiC_WorkshopPlan.SetQuantity(selected, value);
            if (InvalidQuantity) return;
            Changed = true;
            detailPage = 0;
            results = null;
        }

        void RemoveProposal(int index)
        {
            if (!XUiC_WorkshopPlan.Remove(index, jobs.Count)) return;
            craftChange = null;
            jobs.RemoveAt(index);
            results = null;
            resultIndex = 0;
            Changed = true;
            if (index < selected) selected--;
            else if (index == selected)
            {
                Typing = InvalidQuantity = false;
                GUI.FocusControl(null);
                if (jobs.Count == 0) selected = -1;
                else SelectJob(Math.Min(index, jobs.Count - 1));
            }
        }

        void DrawJobs(int offset, int rows)
        {
            Fill(new Rect(2, 96, 330, 418), Slate);
            Fill(new Rect(337, 96, 601, 418), Slate);
            Text(new Rect(16, 98, 292, 36), "PLANNED JOBS", 16, Color.white, TextAnchor.MiddleLeft, true);
            string removeHint = null;
            if (jobs.Count == 0)
            {
                if (Button(new Rect(393, 49, 320, 38), "Manage bases")) OpenLocations();
                Text(new Rect(16, 146, 300, 42), "No pending jobs", 21);
                Text(new Rect(362, 227, 547, 50), "Choose a recipe in Crafting", 24, Color.white, TextAnchor.MiddleCenter, true);
                Text(new Rect(349, 278, 577, 38), "Click the hammer at the right of the recipe title.", 18, Color.white, TextAnchor.MiddleCenter);
                Text(new Rect(349, 315, 577, 36), "Set the quantity here before submitting.", 17, Color.white, TextAnchor.MiddleCenter);
            }
            else
            {
                // The loader clamps the page on the update after the last row is removed.
                if (offset >= jobs.Count) return;
                if (selected < offset || selected >= offset + rows || selected >= jobs.Count) SelectJob(offset);
                for (int i = offset; i < Math.Min(offset + rows, jobs.Count); i++)
                {
                    var job = jobs[i];
                    int y = 138 + (i - offset) * 62;
                    var rect = new Rect(3, y, 328, 60);
                    Fill(rect, i == selected ? Selected : rect.Contains(Event.current.mousePosition) ? Cell : Ink);
                    if (job.Warning != null) Fill(new Rect(65, y + 30, 219, 27), Blocked);
                    if (i == selected || job.Warning != null) Fill(new Rect(3, y, 4, 60), job.Warning == null ? Gold : Red);
                    Icon(new Rect(11, y + 5, 50, 50), job.Icon);
                    Text(new Rect(68, y + 2, 216, 29), job.Name, 17, Color.white, TextAnchor.MiddleLeft, true);
                    Text(new Rect(68, y + 29, 216, 25), $"{(job.ActualCrafts > 0 ? job.ActualCrafts : job.Count):N0} crafts    /    " +
                        job.Site.Name, 14, job.Warning == null ? Secondary : Color.white);
                    var remove = new Rect(289, y + 11, 37, 38);
                    if (remove.Contains(Event.current.mousePosition)) removeHint = "Remove " + job.Name + " from this plan only.";
                    if (RemoveButton(remove))
                    {
                        RemoveProposal(i);
                        return;
                    }
                    if (GUI.Button(new Rect(3, y, 282, 60), GUIContent.none, GUIStyle.none)) SelectJob(i);
                }
                var row = jobs[selected];
                if (Selector(new Rect(393, 49, 320, 38),
                    (row.Proposal.Location == null ? "Auto   /   " : "Base   /   ") + row.Site.Name,
                    () => CraftLocations(row))) return;
                if (Button(new Rect(212, 49, 174, 38), comparing ? "Back to job" : "Compare bases"))
                {
                    comparing = !comparing;
                    choicePage = 0;
                    GUI.FocusControl(null);
                    Typing = false;
                }
                if (comparing) DrawLocations(row);
                else DrawJob(row);
            }
            Fill(new Rect(2, 518, 936, 48), Cell);
            if ((history.Warning ?? XUiC_WorkshopPlan.DraftWarning) is string warning)
                Text(new Rect(16, 518, 910, 48), warning, 16, Color.white, bold: true, wrap: true);
            else if (craftChange.HasValue)
                ChangedPreview(craftChange.Value, "Nothing queued. Review the plan before submitting again.");
            else if (XUiC_WorkshopPlan.CanUndoRemoval)
            {
                Text(new Rect(16, 518, 680, 48), removeHint ?? "Job removed. Submitted orders are unchanged.", 16);
                if (FooterAction("Undo removal") && XUiC_WorkshopPlan.UndoRemoval())
                {
                    selected = -1;
                    Changed = true;
                    comparing = false;
                    GUI.FocusControl(null);
                }
            }
            else if (jobs.Count > 0 && !comparing && (Typing || new Rect(639, 138, 107, 46).Contains(Event.current.mousePosition)))
                Text(new Rect(16, 518, 910, 48), "Click the outlined number to type a quantity. Press Enter to finish.", 16);
            else if (removeHint != null) Text(new Rect(16, 518, 910, 48), removeHint, 16);
            else if (jobs.Count > 0 && jobs[selected].Tree != null && (results == null || results.Count == 0))
                Text(new Rect(16, 518, 910, 48), jobs[selected].Warning == null ? "Leave unlocked backpack space for pickup. Follow each step in Progress." : CraftPlan.ShortageHint(jobs, jobs[selected]), 16, Secondary, wrap: true);
            else if (results != null && results.Count > 0)
            {
                ResultPanel(results[resultIndex], false);
                if (results.Count > 1 && FooterAction($"Result {resultIndex + 1}/{results.Count}  >"))
                    resultIndex = (resultIndex + 1) % results.Count;
            }
            else if (jobs.Count > 0 && jobs[selected].Comparison != null)
                Text(new Rect(16, 518, 910, 48), jobs[selected].Comparison, 15, Secondary);
            else Text(new Rect(16, 518, 910, 48), "Add jobs with the recipe hammer. Use the trash button to remove a planned job. Submit checks stock and fuel.", 16);
        }

        void DrawJob(CraftRow row)
        {
            Fill(new Rect(339, 98, 90, 91), Cell);
            Icon(new Rect(343, 102, 82, 82), row.Icon);
            Text(new Rect(441, 96, 484, 45), row.Name, 22, Color.white, TextAnchor.MiddleLeft, true);
            Text(new Rect(441, 140, 96, 42), "Crafts", 16, Color.white, bold: true);
            int count = row.Count;
            if (Button(new Rect(540, 140, 50, 42), "-10")) SetCount(Math.Max(1, count - 10).ToString());
            QuantityInput(new Rect(641, 140, 103, 42), "WorkshopQuantity", count, 1, short.MaxValue,
                value => SetCount(value.ToString()), quantity, InvalidQuantity);
            if (Button(new Rect(795, 140, 55, 42), "+10")) SetCount(Math.Min(short.MaxValue, count + 10).ToString());
            if (Button(new Rect(854, 140, 74, 42), "+100")) SetCount(Math.Min(short.MaxValue, count + 100).ToString());
            Fill(new Rect(338, 192, 599, 35), Ink);
            if (row.Tree != null && !InvalidQuantity)
            {
                DrawRequirements(row);
                return;
            }
            Text(new Rect(349, 192, 278, 35), "INGREDIENTS", 15, Color.white, TextAnchor.MiddleLeft, true);
            Text(new Rect(629, 192, 301, 35), "STATION SPLIT", 15, Color.white, TextAnchor.MiddleLeft, true);
            if (InvalidQuantity)
            {
                Text(new Rect(356, 278, 555, 40), "Enter a whole number of crafts from 1 to 32,767.", 18, Warn);
                return;
            }
            for (int j = 0; j < 6; j++)
            {
                int i = detailPage * 6 + j;
                int y = 229 + j * 39;
                Fill(new Rect(339, y, 277, 37), Cell);
                Fill(new Rect(619, y, 317, 37), Cell);
                if (i < row.Ingredients.Count)
                {
                    var item = row.Ingredients[i];
                    Icon(new Rect(342, y + 1, 35, 35), item.Icon);
                    Text(new Rect(381, y, 152, 37), item.Name, 15);
                    Text(new Rect(531, y, 79, 37), item.Total.ToString("N0"), 15, Color.white, TextAnchor.MiddleRight, true);
                }
                if (i < row.Assignments.Count)
                {
                    var part = row.Assignments[i];
                    Fill(new Rect(620, y + 33, 315f * part.Count / row.ActualCrafts, 4), Gold);
                    Text(new Rect(626, y, 241, 33), part.Name, 15);
                    Text(new Rect(864, y, 67, 33), part.Count.ToString("N0"), 16, Color.white, TextAnchor.MiddleRight, true);
                }
            }
            int pages = Math.Max(1, (Math.Max(row.Ingredients.Count, row.Assignments.Count) + 5) / 6);
            if (row.Warning != null) Banner(row.Warning, null, pages > 1);
            else Text(new Rect(349, 466, 421, 42), row.Summary, 15, Secondary);
            if (pages > 1 && Button(new Rect(771, 467, 157, 39), $"More {detailPage + 1}/{pages}  >"))
                detailPage = (detailPage + 1) % pages;
        }

        void Banner(string warning, string summary, bool paging)
        {
            int width = paging ? 442 : 597;
            Fill(new Rect(339, 465, width, 47), warning == null ? Ink : Blocked);
            Fill(new Rect(339, 465, 6, 47), warning == null ? Gold : Red);
            Text(new Rect(354, 465, width - 21, 47), warning ?? summary, 15, bold: true, wrap: true);
        }

        void DrawRequirements(CraftRow job)
        {
            Text(new Rect(349, 192, 224, 35), "INGREDIENT TREE", 15, Color.white, TextAnchor.MiddleLeft, true);
            Text(new Rect(572, 192, 144, 35), "HAVE / NEED", 15, Color.white, TextAnchor.MiddleRight, true);
            Text(new Rect(734, 192, 196, 35), "REQUIREMENT", 15, Color.white, TextAnchor.MiddleLeft, true);
            int pages = Math.Max(1, (job.Tree.Count + 5) / 6);
            detailPage = Math.Min(detailPage, pages - 1);
            for (int j = 0; j < 6; j++)
            {
                int i = detailPage * 6 + j;
                if (i >= job.Tree.Count) break;
                var item = job.Tree[i];
                int y = 229 + 39 * j;
                int x = 344 + Math.Min(item.Depth, 4) * 14;
                Color accent = item.Blocked ? Warn : item.Have < item.Need ? Secondary : new Color(.67f, .94f, .66f);
                Fill(new Rect(339, y, 597, 37), item.Blocked ? Blocked : item.Depth == 0 ? Cell : Ink);
                if (item.Depth > 0)
                {
                    Fill(new Rect(x - 9, y, 2, 19), Secondary);
                    Fill(new Rect(x - 9, y + 18, 9, 2), Secondary);
                }
                Icon(new Rect(x, y + 1, 35, 35), item.Icon);
                Text(new Rect(x + 39, y, 540 - x, 37), item.Name, 15);
                Text(new Rect(576, y, 140, 37), item.Need < 0 ? "" : $"{item.Have:N0} / {item.Need:N0}", 15, accent, TextAnchor.MiddleRight, true);
                Text(new Rect(731, y, 202, 37), item.Action, item.Action.Length > 24 ? 12 : 15, accent, wrap: true);
            }
            Banner(job.Warning, job.Summary, pages > 1);
            if (pages > 1 && Button(new Rect(786, 467, 142, 39), $"More {detailPage + 1}/{pages}  >"))
                detailPage = (detailPage + 1) % pages;
        }

        void DrawForges(int offset, int rows)
        {
            int index = 0;
            foreach (var material in SmallBatches.Materials)
            {
                int x = 3 + index++ * 156;
                Fill(new Rect(x, 97, 153, 59), Cell);
                Icon(new Rect(x + 3, 103, 47, 47), MaterialIcon(material));
                Text(new Rect(x + 53, 97, 98, 18), material.ToString(), 15);
                Text(new Rect(x + 53, 115, 98, 23), $"{board.Stock.Unlocked[material]:N0}", 18, Color.white, TextAnchor.MiddleLeft, true);
                Text(new Rect(x + 53, 138, 98, 17), $"Usable {board.Stock.Auto[material]:N0}", 13);
            }
            if (Bases.Selected?.AutoPause is string reason)
            {
                Fill(new Rect(3, 156, 936, 31), Blocked);
                Text(new Rect(12, 156, 920, 31), $"Paused: {reason}. Check the log. Refresh, then turn off and on to retry.", 15);
            }
            else Text(new Rect(12, 156, 920, 31), board.Summary, 16, Secondary);
            Text(new Rect(12, 184, 920, 30), board.Fuel, 16);
            if (board.Rows.Count == 0)
                Text(new Rect(15, 325, 910, 48), $"No forges within {Radius} m", 22, Secondary, TextAnchor.MiddleCenter);
            for (int i = offset; i < Math.Min(board.Rows.Count, offset + rows); i++)
            {
                var row = board.Rows[i];
                int y = 218 + (i - offset) * 58;
                Fill(new Rect(3, y, 416, 55), Slate);
                Text(new Rect(11, y, 303, 28), row.Forge.Name, 16, Color.white, TextAnchor.MiddleLeft, true);
                if (row.Forge.Unavailable != null)
                {
                    Text(new Rect(12, y + 26, 397, 27), row.Forge.Unavailable, 15, Warn);
                    continue;
                }
                Text(new Rect(311, y, 101, 28), "~" + row.Melt, 16, Secondary, TextAnchor.MiddleRight);
                Text(new Rect(11, y + 26, 403, 27), row.Fuel, 14);
                for (int slot = 0; slot < 2; slot++)
                {
                    int x = 422 + slot * 259;
                    var next = row.Proposed[slot];
                    Fill(new Rect(x, y, 256, 55), next.HasValue ? Selected : Cell);
                    Icon(new Rect(x + 4, y + 3, 49, 49), next.HasValue ? MaterialIcon(next.Value) : row.Forge.Icons[slot]);
                    Text(new Rect(x + 56, y + 1, 196, 23), next.HasValue ? "NEXT" :
                        row.Forge.Slots[slot] == null ? "EMPTY" : "LOADED", 13, Color.white, TextAnchor.MiddleLeft, true);
                    Text(new Rect(x + 56, y + 22, 196, 30), row.Slots[slot], 15);
                }
            }
        }
    }
}
