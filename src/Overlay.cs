using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics : IWorkshopView, IForgeAutomation, ICraftSubmission, IPlanEditor, IWorkshopActivity
    {
        List<CraftRow> jobs;
        ForgeBoard board;
        CraftHistory history;
        int plan;
        readonly LiveRefresh live = new LiveRefresh();
        int scanSkipped, forgeSkipped, reserve;
        bool refreshFailed;
        float nextPickup;
        public int Radius => Settings.Radius;

        public bool HasWork => history.AwaitingPickup && Settings.Pickup != Delivery.Manual;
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
            Settings.Load();
            reserve = reservePercent;
            (jobs, board, scanSkipped) = Survey.Read(world, player, reserve, true);
            forgeSkipped = scanSkipped;
            refreshFailed = false;
            Changed = false;
            history = CraftHistory.For(world);
            plan = history.NextPlan;
            return 4;
        }

        public void Tick(World world, EntityPlayerLocal player, float now)
        {
            if (now < nextPickup || history != CraftHistory.For(world)) return;
            nextPickup = now + 1;
            var origin = WorkshopBase.Origin(world, player.position);
            if (!Settings.CanDeliver(player.position, origin) || !WorkshopBase.Ready(world) ||
                player.bag?.ItemGrid == null) return;
            history.Collect(Survey.AvailableStations(world, origin), player.bag.ItemGrid);
            history.FinishIngredients((recipe, count, tier, number, continuation) =>
                Survey.Submit(world, player, recipe, count, tier, number, continuation));
        }

        void RefreshPanel(int tab)
        {
            try
            {
                var world = GameManager.Instance.World;
                var player = world?.GetPrimaryPlayer();
                if (player == null || CraftHistory.For(world) != history) return;
                if (tab == 1)
                    (_, board, forgeSkipped) = Survey.Read(world, player, reserve, false);
                else if (history.Jobs.Count > 0)
                    history.Update(Survey.AvailableStations(world, WorkshopBase.Origin(world, player.position)));
                refreshFailed = false;
            }
            catch (Exception error)
            {
                if (!refreshFailed) Debug.LogException(error);
                refreshFailed = true;
            }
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

        public int LineCount(int tab) => tab == 0 ? jobs.Count : tab == 1 ? board.Rows.Count : tab == 2 ? history.Jobs.Count : 0;
    }
}
