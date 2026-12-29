using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics : IWorkshopView, IForgeAutomation, ICraftSubmission, IPlanEditor
    {
        List<CraftRow> jobs;
        ForgeBoard board;
        CraftHistory history;
        int plan;
        int skipped;
        List<string> results;
        XUi ui;
        public bool Changed { get; private set; }
        public bool InvalidQuantity { get; private set; }
        public int? RequestedTab { get; set; }
        public int PageStep { get; set; }
        public bool Typing { get; private set; }

        public int Scan(int reservePercent)
        {
            var world = GameManager.Instance.World;
            var player = world.GetPrimaryPlayer();
            ui = LocalPlayerUI.GetUIForPlayer(player).xui;
            (jobs, board, skipped) = Survey.Read(world, player, reservePercent);
            Changed = false;
            history = CraftHistory.For(world);
            plan = history.NextPlan;
            return 3;
        }

        public void ShowResults(List<string> results) => this.results = results;

        public string Submit(Recipe recipe, int count, int tier)
        {
            var world = GameManager.Instance.World;
            return Survey.Submit(world, world.GetPrimaryPlayer(), recipe, count, tier, plan);
        }

        public Func<string> CreatePass(int reservePercent)
        {
            var lit = new HashSet<TileEntityWorkstation>();
            var world = GameManager.Instance.World;
            return () => Survey.Replenish(world, world.GetPrimaryPlayer(), reservePercent, lit);
        }

        public int LineCount(int tab) => tab == 0 ? jobs.Count : tab == 1 ? board.Rows.Count : history.Jobs.Count;
    }
}
