using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics : IWorkshopView, IForgeAutomation, ICraftSubmission, IPlanEditor, IWorkshopActivity, IInventoryView
    {
        List<CraftRow> jobs;
        ForgeBoard board;
        CraftHistory history;
        int plan;
        readonly LiveRefresh live = new LiveRefresh();
        int scanSkipped, forgeSkipped;
        float nextPreview;
        bool refreshFailed;
        float nextPickup;
        public int Radius => Settings.Radius;

        public bool HasWork => Bases.Locations.Any(site => site.CollectingWater) || history.Expedition != null || history.Jobs.Any(e => e.BeltOrder != null && e.Stations.Count > 0 && e.Stations.All(p => p.PickupFinished)) ||
            Bases.Locations.Any(site => site != Bases.Nearby && site.ShutDownIdle) ||
            (history.AwaitingPickup && Bases.Locations.Any(NeedsBase));
        public bool NeedsBase(WorkshopBase site) => history.NeedsBase(site) ||
            (stockFrame >= 0 && Time.frameCount - stockFrame <= 1 && stockSites.Contains(site)) ||
            (site == Bases.Selected && stationFrame >= 0 && Time.frameCount - stationFrame <= 1);
        List<string> results;
        XUi ui;
        public bool Changed { get; private set; }
        public bool InvalidQuantity { get; private set; }
        public int PageStep { get; set; }
        public bool Typing { get; private set; }

        public int Scan(int reservePercent)
        {
            var world = GameManager.Instance.World;
            var player = world.GetPrimaryPlayer();
            ui = LocalPlayerUI.GetUIForPlayer(player).xui;
            navigation = SelectionFor(world);
            Settings.Load();
            Bases.Open(GameIO.GetSaveGameDir(), world, Radius);
            XUiC_WorkshopPlan.OpenDraft(GameIO.GetSaveGameDir(), CraftingManager.GetAllRecipes());
            history = CraftHistory.For(world);
            history.Open(GameIO.GetSaveGameDir(), CraftingManager.GetAllRecipes());
            (jobs, board, scanSkipped) = Survey.Read(world, player, true);
            forgeSkipped = scanSkipped;
            refreshFailed = false;
            Changed = false;
            plan = history.NextPlan;
            inventoryOptions ??= new InventoryOptions();
            if (picker != null) RefreshInventory();
            return WorkshopTabs.Count;
        }

        public void Tick(World world, EntityPlayerLocal player, float now)
        {
            if (now < nextPickup || history != CraftHistory.For(world)) return;
            nextPickup = now + 1;
            ServiceDew(world, player, now);
            foreach (var site in Bases.Locations)
            {
                bool crafting = history.NeedsBase(site) && site.Ready(world);
                bool watching = site != Bases.Nearby && site.ShutDownIdle;
                if (!crafting && !watching) continue;
                var origin = site.Origin(player.position);
                var stations = Survey.AvailableStations(world, origin, site.Radius);
                if (watching)
                    site.CheckIdle(now, stations, station =>
                    {
                        station.IsBurning = false;
                        station.UpdateLightState(world, station.blockValue);
                        station.UpdateVisible();
                    });
                if (!crafting) continue;
                if (!Settings.CanDeliver(player.position, origin, site) || player.bag?.ItemGrid == null)
                {
                    history.Update(stations, site);
                    continue;
                }
                history.Collect(stations, player.bag.ItemGrid, site);
                history.FinishIngredients((recipe, count, tier, number, continuation) =>
                    Survey.Submit(world, player, recipe, count, tier, number, continuation.Root.Site, continuation), site);
            }
            if (history.Jobs.Any(j => j.BeltOrder != null)) FinishBeltDeliveries(player);
            if (history.Expedition != null && player.bag?.ItemGrid != null && player.inventory?.ItemGrid != null)
                CheckExpedition(player, now);
        }

        void RefreshPanel(int tab)
        {
            try
            {
                var world = GameManager.Instance.World;
                var player = world?.GetPrimaryPlayer();
                if (player == null || CraftHistory.For(world) != history) return;
                personal.Read(PlayerQueue);
                if (tab == WorkshopTabs.Craft)
                {
                    if (jobs.Count > 0) (jobs, board, scanSkipped) = Survey.Read(world, player, true);
                }
                else if (tab == WorkshopTabs.Dew) ReadDew(world, player);
                else if (tab == WorkshopTabs.Forges)
                    (_, board, forgeSkipped) = Survey.Read(world, player, false);
                else if (tab == WorkshopTabs.Bases || tab == WorkshopTabs.Home)
                {
                    if (tab == WorkshopTabs.Home)
                    {
                        EnsureLoadouts();
                        readiness = loadouts.Active == null ? null : Readiness(player, loadouts.Active);
                    }
                    loadingStations = !Bases.Selected.Ready(world);
                    stationRows.Clear();
                    if (!loadingStations) stationRows = Survey.Stations(world, player, Bases.Selected);
                    stationRows.Insert(0, personal.Station);
                }
                else
                    foreach (var site in history.Jobs.Select(j => j.Site).Distinct())
                        if (site.Ready(world))
                            history.Update(Survey.AvailableStations(world, site.Origin(player.position), site.Radius), site);
                refreshFailed = false;
            }
            catch (Exception error)
            {
                if (!refreshFailed) Debug.LogException(error);
                refreshFailed = true;
            }
        }

        public void ShowResults(List<string> results)
        {
            this.results = results;
            RequestedTab = Navigation.AfterSubmission(results.Count, jobs.Count);
        }

        (string Before, string After)? craftChange;
        public bool ChoosingLocation => picker != null && navigation.Current == WorkshopTabs.Craft;

        public bool ReviewSubmission(int reserve)
        {
            var shown = jobs;
            Scan(reserve);
            craftChange = CraftPlan.Change(shown, jobs);
            if (craftChange.HasValue) results = null;
            return !craftChange.HasValue;
        }

        public string Submit(CraftProposal proposal)
        {
            var world = GameManager.Instance.World;
            var row = jobs.Single(r => r.Proposal == proposal);
            if (row.Warning != null) return row.Site.Name + "   /   " + row.Warning;
            var error = Survey.Submit(world, world.GetPrimaryPlayer(), proposal.Recipe, proposal.Count,
                proposal.Tier, plan, row.Site, byHand: row.ByHand);
            return error == null ? null : row.Site.Name + "   /   " + error;
        }

        public string Replenish(WorkshopBase site, int reserve, HashSet<TileEntityWorkstation> lit)
        {
            var world = GameManager.Instance.World;
            return Survey.Replenish(world, world.GetPrimaryPlayer(), reserve, lit, site);
        }

        public int LineCount(int tab) => tab switch
        {
            WorkshopTabs.Craft => jobs.Count,
            WorkshopTabs.Forges => board.Rows.Count,
            WorkshopTabs.Dew => dewRows.Count,
            WorkshopTabs.Progress => history.Jobs.Count + PlayerRows,
            WorkshopTabs.Bases => navigation.Stations ? stationRows.Count : Bases.Locations.Count,
            WorkshopTabs.Inventory => InventoryCount,
            _ => 0
        };
    }
}
