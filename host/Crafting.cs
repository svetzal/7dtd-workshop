using System.Collections.Generic;

namespace Workshop
{
    public interface IPlanEditor
    {
        bool InvalidQuantity { get; }
        bool ChoosingLocation { get; }
        bool ReviewSubmission(int reserve);
        bool Changed { get; }
        int? RequestedTab { get; set; }
        int PageStep { get; set; }
        bool Typing { get; }
    }

    public interface ICraftSubmission
    {
        void ShowResults(List<string> results);
        string Submit(CraftProposal proposal);
    }

    public sealed class CraftProposal
    {
        public Recipe Recipe { get; internal set; }
        public int Count { get; internal set; }
        public int Tier { get; internal set; }
        public WorkshopBase Location { get; set; }
    }

    public sealed partial class XUiC_WorkshopPlan : XUiController
    {
        static readonly List<CraftProposal> jobs = new List<CraftProposal>();
        public static IReadOnlyList<CraftProposal> Jobs => jobs;
        static CraftProposal removedJob;
        static int removedIndex;
        public static bool CanUndoRemoval => removedJob != null;
        public static bool UndoRemoval()
        {
            if (removedJob == null) return false;
            jobs.Insert(removedIndex, removedJob);
            SaveDraft();
            return true;
        }

        public static bool Remove(int index, int displayedCount)
        {
            if (jobs.Count != displayedCount || index < 0 || index >= jobs.Count) return false;
            var removed = jobs[index];
            jobs.RemoveAt(index);
            SaveDraft();
            removedJob = removed;
            removedIndex = index;
            return true;
        }
        public static bool SetQuantity(int index, string text)
        {
            if (index < 0 || index >= jobs.Count || !int.TryParse(text, out int count) ||
                count < 1 || count > short.MaxValue) return false;
            if (jobs[index].Count == count) return true;
            jobs[index].Count = count;
            SaveDraft();
            return true;
        }

        internal static void ResetPlan(ref ModEvents.SWorldShuttingDownData data) { removedJob = null; jobs.Clear(); draft = null; DraftWarning = null; }

        internal static List<string> SubmitPlan(ICraftSubmission target)
        {
            removedJob = null;
            var results = new List<string>();
            for (int i = 0; i < jobs.Count;)
            {
                var job = jobs[i];
                var name = job.Recipe.GetOutputItemClass().GetLocalizedItemName();
                var error = target.Submit(job);
                if (error == null) { jobs.RemoveAt(i); SaveDraft(); }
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
            if (ConnectionManager.Instance.IsSinglePlayer && draft == null && Bases.Nearby == null)
                OpenDraft(GameIO.GetSaveGameDir(), CraftingManager.GetAllRecipes());
            var panel = GetParentByType<XUiC_CraftingInfoWindow>();
            string message = Edit(ConnectionManager.Instance.IsSinglePlayer, undo, panel?.recipe,
                System.Math.Max(1, panel?.recipeCraftCount?.Count ?? 1), panel?.SelectedCraftingTier ?? 0);
            GameManager.ShowTooltip(player, message, false, false, 3f);
        }

        internal static string Edit(bool solo, bool undo, Recipe recipe, int count, int tier)
        {
            if (!solo) return "Workshop plans are solo only";
            if (undo)
            {
                if (jobs.Count == 0) return "Workshop plan is empty";
                jobs.RemoveAt(jobs.Count - 1);
                SaveDraft();
                return $"Removed last job. Workshop has {jobs.Count} left";
            }
            if (recipe == null || count <= 0) return "Choose a recipe and quantity";
            jobs.Add(new CraftProposal { Recipe = recipe, Count = count, Tier = tier });
            SaveDraft();
            return $"Workshop plan +{count}   /   {jobs.Count} jobs   /   Option+J to preview";
        }
    }
}
