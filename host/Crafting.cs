using System.Collections.Generic;

namespace Workshop
{
    public interface ICraftSubmission
    {
        void ShowResults(List<string> results);
        string Submit(Recipe recipe, int count, int tier, int reservePercent);
    }

    public sealed class XUiC_WorkshopPlan : XUiController
    {
        static readonly List<(Recipe Recipe, int Count, int Tier)> jobs = new List<(Recipe, int, int)>();
        public static IReadOnlyList<(Recipe Recipe, int Count, int Tier)> Jobs => jobs;
        internal static void ResetPlan(ref ModEvents.SWorldShuttingDownData data) => jobs.Clear();

        internal static List<string> SubmitPlan(ICraftSubmission target, int reservePercent)
        {
            var results = new List<string>();
            for (int i = 0; i < jobs.Count;)
            {
                var job = jobs[i];
                var name = job.Recipe.GetOutputItemClass().GetLocalizedItemName();
                var error = target.Submit(job.Recipe, job.Count, job.Tier, reservePercent);
                if (error == null) jobs.RemoveAt(i);
                else i++;
                results.Add($"{name} x{job.Count}    " + (error ?? "Queued"));
            }
            return results;
        }

        public override void Init()
        {
            base.Init();
            OnPress += (sender, button) => ChangePlan(false);
            OnRightPress += (sender, button) => ChangePlan(true);
        }

        void ChangePlan(bool undo)
        {
            var player = GameManager.Instance.World?.GetPrimaryPlayer();
            if (player == null) return;
            var panel = GetParentByType<XUiC_CraftingInfoWindow>();
            string message = Edit(ConnectionManager.Instance.IsSinglePlayer, undo, panel?.recipe,
                panel?.recipeCraftCount?.Count ?? 0, panel?.SelectedCraftingTier ?? 0);
            GameManager.ShowTooltip(player, message, false, false, 3f);
        }

        internal static string Edit(bool solo, bool undo, Recipe recipe, int count, int tier)
        {
            if (!solo) return "Workshop plans are solo only";
            if (undo)
            {
                if (jobs.Count == 0) return "Workshop plan is empty";
                jobs.RemoveAt(jobs.Count - 1);
                return $"Removed last job. Workshop has {jobs.Count} left";
            }
            if (recipe == null || count <= 0) return "Choose a recipe and quantity";
            jobs.Add((recipe, count, tier));
            return $"Workshop plan +{count}   /   {jobs.Count} jobs   /   Option+J then Left to preview";
        }
    }
}
