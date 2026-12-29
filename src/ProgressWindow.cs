using System;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        int watched, stationPage;
        float nextProgress;

        static void Meter(int x, int y, int width, long done, long total)
        {
            Fill(new Rect(x, y, width, 5), Ink);
            if (done > 0) Fill(new Rect(x, y, width * ((float)done / total), 5), Gold);
        }

        void DrawProgress(int offset, int rows)
        {
            var submitted = history.Jobs;
            if (submitted.Count == 0)
            {
                Fill(new Rect(2, 96, 936, 470), Slate);
                Text(new Rect(10, 250, 920, 50), "No jobs submitted yet", 24, Gold, TextAnchor.MiddleCenter, true);
                Text(new Rect(10, 304, 920, 36), "Submit a plan in Craft to watch each station here.", 18, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            if (GUI.enabled && Time.unscaledTime >= nextProgress)
            {
                nextProgress = Time.unscaledTime + 1;
                var world = GameManager.Instance.World;
                if (world != null && world.GetPrimaryPlayer() != null && CraftHistory.For(world) == history)
                    Survey.UpdateProgress(world, history);
            }
            Fill(new Rect(2, 96, 330, 470), Slate);
            Fill(new Rect(337, 96, 601, 470), Slate);
            Text(new Rect(16, 98, 300, 36), "SUBMITTED JOBS", 16, Gold, TextAnchor.MiddleLeft, true);
            if (watched < offset || watched >= offset + rows) { watched = offset; stationPage = 0; }
            for (int i = offset; i < Math.Min(offset + rows, submitted.Count); i++)
            {
                var job = submitted[i];
                int y = 138 + (i - offset) * 70;
                var rect = new Rect(3, y, 328, 68);
                Fill(rect, watched == i ? Selected : rect.Contains(Event.current.mousePosition) ? Cell : Ink);
                Icon(new Rect(10, y + 6, 50, 50), job.Icon);
                Text(new Rect(66, y, 260, 30), job.Name, 18, Color.white, TextAnchor.MiddleLeft, true);
                Text(new Rect(66, y + 30, 260, 25), $"Plan {job.Plan}    /    {job.Done:N0} of {job.Total:N0}", 15, Gold);
                Meter(66, y + 58, 253, job.Done, job.Total);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) { watched = i; stationPage = 0; }
            }
            var selectedJob = submitted[watched];
            var group = submitted.Where(j => j.Plan == selectedJob.Plan).ToList();
            long done = group.Sum(j => (long)j.Done), total = group.Sum(j => (long)j.Total);
            Text(new Rect(330, 44, 590, 38), $"Plan {selectedJob.Plan}     {done:N0} / {total:N0} crafts     {100 * done / total}%",
                19, Gold, TextAnchor.MiddleRight, true);
            Meter(334, 82, 584, done, total);
            var stations = selectedJob.Stations;
            Icon(new Rect(348, 101, 60, 60), selectedJob.Icon);
            Text(new Rect(420, 97, 503, 34), selectedJob.Name, 21, Color.white, TextAnchor.MiddleLeft, true);
            var active = stations.Where(s => s.Done != s.Total).ToList();
            string finish = active.Count == 0 ? "Complete" : active.Any(s => !s.Seconds.HasValue)
                ? "Check stations" : $"~{Report.Duration(active.Max(s => s.Seconds.Value))} left";
            Text(new Rect(420, 131, 503, 30), $"{selectedJob.Done:N0} / {selectedJob.Total:N0} crafts     {finish}", 17, Gold);
            int pages = (stations.Count + rows - 1) / rows;
            Text(new Rect(348, 164, 350, 35), $"STATIONS   /   {stations.Count}", 15, Gold, TextAnchor.MiddleLeft, true);
            if (stationPage > 0 && Button(new Rect(775, 164, 38, 30), "<")) stationPage--;
            if (pages > 1) Text(new Rect(814, 164, 76, 30), $"{stationPage + 1} / {pages}", 15, Gold, TextAnchor.MiddleCenter);
            if (stationPage + 1 < pages && Button(new Rect(891, 164, 38, 30), ">")) stationPage++;
            for (int i = 0; i < rows && stationPage * rows + i < stations.Count; i++)
            {
                var s = stations[stationPage * rows + i];
                int y = 201 + i * 60;
                Fill(new Rect(339, y, 597, 58), Cell);
                Text(new Rect(348, y, 395, 29), s.Name, 16, Color.white, TextAnchor.MiddleLeft, true);
                Text(new Rect(746, y, 180, 29), $"{s.Done:N0} / {s.Total:N0}", 16, Gold, TextAnchor.MiddleRight, true);
                Text(new Rect(348, y + 27, 340, 25), s.State, 15, s.Seconds.HasValue || s.Done == s.Total ? Gold : Warn);
                if (s.Seconds.HasValue) Text(new Rect(718, y + 27, 208, 25), $"~{Report.Duration(s.Seconds.Value)} left", 15, Color.white, TextAnchor.MiddleRight);
                Meter(349, y + 52, 576, s.Done, s.Total);
            }
        }
    }
}
