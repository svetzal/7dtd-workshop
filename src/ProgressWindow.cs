using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        int watched = -1, stationPage, treePage;
        Vector2 costScroll;
        readonly HashSet<int> collapsed = new HashSet<int>();
        ProgressBranch detail;
        bool showStations;
        static readonly Color Complete = new Color(.65f, .95f, .66f);

        void Watch(int index)
        {
            watched = index;
            costScroll = Vector2.zero;
            stationPage = treePage = 0;
            collapsed.Clear();
            detail = null;
            showStations = index < 0 || history.Jobs[index].Branches.Count == 0 || history.Jobs[index].Components.Count == 0;
        }

        static string TimeLeft(SubmittedJob job)
        {
            if (job.Stopped) return "Stopped";
            if (job.InTray) return "In Output";
            if (job.Done == job.Total) return "Crafted";
            var seconds = job.Estimate;
            if (seconds.HasValue) return "~" + Report.Duration(seconds.Value) + " left";
            return job.Status == null ? "Check stations" : "Waiting";
        }

        static void Meter(int x, int y, int width, double done, double total)
        {
            Fill(new Rect(x, y, width, 5), Ink);
            if (done > 0) Fill(new Rect(x, y, width * (float)(done / total), 5), Gold);
        }

        void DrawProgress(int offset, int rows)
        {
            var submitted = history.Jobs;
            int first = PlayerRows;
            int count = submitted.Count + first;
            if (count == 0)
            {
                Fill(new Rect(2, 96, 936, 470), Slate);
                Text(new Rect(10, 250, 920, 50), "No jobs submitted yet", 24, Color.white, TextAnchor.MiddleCenter, true);
                Text(new Rect(10, 304, 920, 36), history.Warning ?? "Submit an order in Plan to watch each station here.", 18, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            Fill(new Rect(2, 96, 330, 470), Slate);
            Fill(new Rect(337, 96, 601, 470), Slate);
            Text(new Rect(16, 98, 300, 36), "CRAFTING JOBS", 16, Color.white, TextAnchor.MiddleLeft, true);
            offset = Math.Min(offset, (count - 1) / rows * rows);
            if (watched + first < offset || watched + first >= offset + rows || watched >= submitted.Count)
                Watch(offset - first);
            if (first > 0 && offset == 0)
            {
                var playerRow = new Rect(3, 138, 328, 68);
                Fill(playerRow, watched < 0 ? Selected : playerRow.Contains(Event.current.mousePosition) ? Cell : Ink);
                Text(new Rect(16, 138, 301, 32), $"Player   /   {personal.Activity}   {personal.Time}", 16, Color.white, bold: true);
                Text(new Rect(16, 169, 301, 34), personal.Current, 14, Secondary, wrap: true);
                if (GUI.Button(playerRow, GUIContent.none, GUIStyle.none)) Watch(-1);
            }
            for (int i = Math.Max(0, offset - first); i < Math.Min(offset + rows - first, submitted.Count); i++)
            {
                var job = submitted[i];
                int y = 138 + (i + first - offset) * 70;
                var rect = new Rect(3, y, 328, 68);
                Fill(rect, watched == i ? Selected : rect.Contains(Event.current.mousePosition) ? Cell : Ink);
                Icon(new Rect(10, y + 6, 50, 50), job.Icon);
                Text(new Rect(66, y, 192, 30), job.Name, 17, Color.white, TextAnchor.MiddleLeft, true);
                Text(new Rect(258, y, 62, 30), $"x{job.Total:N0}", 14, Color.white, TextAnchor.MiddleRight, true);
                var fraction = job.FinishedWork / job.PlannedWork;
                Text(new Rect(66, y + 30, 260, 25), $"{(int)(100 * fraction)}%   {TimeLeft(job)}   /   {job.Site.Name}",
                    14, job.Stopped ? Red : job.Done == job.Total ? Complete : Secondary);
                Meter(66, y + 58, 253, fraction, 1);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) Watch(i);
            }
            if (watched < 0) { DrawPlayerQueue(rows); return; }
            DrawOrder(submitted[watched], rows);
        }

        // Keep plan and station collections in the current revision. Observer
        // rewrites DrawProgress to capture clicks on the order list.
        void DrawOrder(SubmittedJob selectedJob, int rows)
        {
            double done = 0, total = 0;
            int complete = 0, orders = 0;
            foreach (var job in history.Jobs)
            {
                if (job.Plan != selectedJob.Plan) continue;
                orders++;
                if (job.Done == job.Total) complete++;
                done += job.FinishedWork;
                total += job.PlannedWork;
            }
            Text(new Rect(330, 44, 590, 38), $"Plan {selectedJob.Plan}     {complete} / {orders} orders     {(int)(100 * done / total)}%",
                19, Color.white, TextAnchor.MiddleRight, true);
            Meter(334, 82, 584, done, total);
            Icon(new Rect(348, 101, 60, 60), selectedJob.Icon);
            Text(new Rect(420, 97, 503, 34), selectedJob.Name + "   /   " + selectedJob.Site.Name, 19, Color.white, TextAnchor.MiddleLeft, true);
            if (selectedJob.Stopped)
            {
                Fill(new Rect(342, 130, 590, 42), Blocked);
                bool resume = history.CanResume(selectedJob);
                Text(new Rect(350, 130, resume ? 458 : 575, 42), selectedJob.Status, 14, Color.white, bold: true, wrap: true);
                if (resume && Button(new Rect(816, 134, 111, 34), "Resume"))
                    history.Resume(selectedJob);
                if (selectedJob.ExtraCost != null)
                {
                    Fill(new Rect(342, 174, 590, 328), Ink);
                    Text(new Rect(352, 180, 564, 34), "Missing item   /   Extra ingredients to spend", 17, Gold);
                    var style = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = false };
                    var costs = new GUIContent(selectedJob.ExtraCost);
                    var content = new Rect(0, 0, 536, style.CalcHeight(costs, 536));
                    costScroll = GUI.BeginScrollView(new Rect(352, 218, 564, 218), costScroll, content);
                    GUI.Label(content, costs, style);
                    GUI.EndScrollView();
                    if (Button(new Rect(352, 448, 280, 44), "Craft extra + resume"))
                        history.Resume(selectedJob, true);
                    return;
                }
            }
            else
            {
                string state = selectedJob.Status ?? TimeLeft(selectedJob);
                Text(new Rect(420, 129, 506, 42), $"{selectedJob.Done:N0} / {selectedJob.Total:N0}   {state}", 15, Color.white, wrap: true);
            }
            if (!showStations)
            {
                DrawBranches(selectedJob);
                return;
            }
            var stations = detail == null ? selectedJob.Stations : detail.Jobs.SelectMany(j => j.Stations).ToList();
            int pages = (stations.Count + rows - 1) / rows;
            if (selectedJob.Branches.Count > 0 && Button(new Rect(342, 173, 97, 29), "< Tree"))
                showStations = false;
            Text(new Rect(449, 172, 320, 30), (detail?.Name ?? selectedJob.Name) + $"   /   {stations.Count} stations", 15, Color.white, bold: true);
            if (stationPage > 0 && Button(new Rect(775, 173, 38, 30), "<")) stationPage--;
            if (pages > 1) Text(new Rect(814, 173, 76, 30), $"{stationPage + 1} / {pages}", 15, Secondary, TextAnchor.MiddleCenter);
            if (stationPage + 1 < pages && Button(new Rect(891, 173, 38, 30), ">")) stationPage++;
            for (int i = 0; i < rows && stationPage * rows + i < stations.Count; i++)
            {
                var s = stations[stationPage * rows + i];
                int y = 205 + i * 60;
                Fill(new Rect(339, y, 597, 58), Cell);
                Text(new Rect(348, y, 395, 29), s.Name, 16, Color.white, TextAnchor.MiddleLeft, true);
                Text(new Rect(746, y, 180, 29), $"{s.Done:N0} / {s.Total:N0}", 16, Color.white, TextAnchor.MiddleRight, true);
                Text(new Rect(348, y + 27, 340, 25), s.State, 15, s.Seconds.HasValue || s.Done == s.Total ? Secondary : Warn);
                if (s.Seconds.HasValue) Text(new Rect(718, y + 27, 208, 25), $"~{Report.Duration(s.Seconds.Value)} left", 15, Color.white, TextAnchor.MiddleRight);
                Meter(349, y + 52, 576, s.Done, s.Total);
            }
        }

        void DrawBranches(SubmittedJob root)
        {
            var visible = root.VisibleBranches(collapsed).ToList();
            const int perPage = 6;
            int pages = (visible.Count + perPage - 1) / perPage;
            treePage = Math.Min(treePage, pages - 1);
            Text(new Rect(349, 172, 252, 31), "INGREDIENT TREE", 15, Color.white, bold: true);
            if (root.Stations.Count > 0 && Button(new Rect(581, 173, 185, 29), "Final stations  >"))
            {
                detail = null;
                stationPage = 0;
                showStations = true;
            }
            if (treePage > 0 && Button(new Rect(775, 173, 38, 29), "<")) treePage--;
            if (pages > 1) Text(new Rect(814, 173, 76, 29), $"{treePage + 1} / {pages}", 15, Secondary, TextAnchor.MiddleCenter);
            if (treePage + 1 < pages && Button(new Rect(891, 173, 38, 29), ">")) treePage++;
            for (int i = 0; i < perPage && treePage * perPage + i < visible.Count; i++)
            {
                int index = visible[treePage * perPage + i];
                var branch = root.Branches[index];
                int y = 205 + i * 60, x = 346 + Math.Min(5, branch.Depth) * 15;
                bool children = index + 1 < root.Branches.Count && root.Branches[index + 1].Depth > branch.Depth;
                bool queued = branch.Jobs.Count > 0;
                int done = branch.Jobs.Sum(j => j.Done), total = branch.Jobs.Sum(j => j.Total);
                var problem = branch.Jobs.SelectMany(j => j.Stations)
                    .FirstOrDefault(part => part.Done < part.Total && !part.Seconds.HasValue);
                bool failed = problem != null || (branch.Waiting && root.Stopped);
                Color color = failed ? Color.white : branch.Waiting ? new Color(.75f, .75f, .75f) :
                    done == total ? Complete : Secondary;
                string state = failed ? problem?.State ?? "Stopped" : branch.Waiting ? "Waiting" :
                    !queued ? "Supplied" : done == total ? "Complete" : $"{done:N0} / {total:N0} crafts";
                var rect = new Rect(339, y, 597, 58);
                Fill(rect, failed ? Blocked : queued && rect.Contains(Event.current.mousePosition) ? Selected : Ink);
                if (branch.Depth > 0)
                {
                    Fill(new Rect(x - 9, y, 2, 29), Secondary);
                    Fill(new Rect(x - 9, y + 28, 9, 2), Secondary);
                }
                if (children && Button(new Rect(x, y + 11, 30, 32), collapsed.Contains(index) ? "+" : "-"))
                {
                    if (!collapsed.Add(index)) collapsed.Remove(index);
                }
                Icon(new Rect(x + 33, y + 5, 46, 46), branch.Icon);
                Text(new Rect(x + 84, y, 580 - x, 52), branch.Name, 16, Color.white, bold: true);
                Text(new Rect(751, y, 154, 52), state, 15, color, TextAnchor.MiddleRight, true);
                Text(new Rect(664, y, 85, 52), $"x{branch.Need:N0}", 14, Secondary, TextAnchor.MiddleRight);
                if (!queued) continue;
                Meter(x + 84, y + 51, 839 - x, done, total);
                Text(new Rect(912, y, 22, 52), ">", 16, Secondary, TextAnchor.MiddleCenter);
                if (GUI.Button(new Rect(x + 32, y, 903 - x, 58), GUIContent.none, GUIStyle.none))
                {
                    detail = branch;
                    stationPage = 0;
                    showStations = true;
                }
            }
        }
    }
}
