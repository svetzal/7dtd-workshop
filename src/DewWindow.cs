using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public sealed partial class Diagnostics
    {
        List<DewCollector> dewRows = new List<DewCollector>();
        float nextWater;
        string waterMessage, waterError;
        WorkshopBase waterSite;

        List<DewCollector> DewPlan(World world, EntityPlayerLocal player, WorkshopBase site, bool apply)
        {
            var rows = new List<DewCollector>();
            foreach (var tile in Survey.InOrder(world, player, site).OfType<TileEntityCollector>())
            {
                if (tile.IsRemoving || tile.blockValue.Block.GetBlockName() != "cntDewCollector") continue;
                var pos = tile.ToWorldPos();
                rows.Add(new DewCollector($"Collector ({pos.x}, {pos.y}, {pos.z})", tile, tile.IsUserAccessing()));
            }
            if (!rows.Any(row => !row.Busy)) return rows;
            categories ??= new ItemCategories(GameIO.GetSaveGameDir());
            var boxes = new List<StorageGrid>();
            InventorySurvey.ReadBoxes(world, player, site, inventoryOptions, categories, boxes);
            DewCollector.Transfer(rows, boxes, inventoryOptions.Mode, apply);
            return rows;
        }

        void ServiceDew(World world, EntityPlayerLocal player, float now)
        {
            if (now < nextWater) return;
            nextWater = now + 5;
            foreach (var site in Bases.Locations)
            {
                if (!site.CollectingWater) continue;
                try
                {
                    if (!site.Ready(world)) continue;
                    var rows = DewPlan(world, player, site, true);
                    int jars = rows.Sum(r => r.Loaded), water = rows.Sum(r => r.Stored);
                    if (jars + water > 0) site.WaterResult = $"Last transfer    /    Jars loaded {jars}    /    Water stored {water}";
                }
                catch (Exception error)
                {
                    site.PauseWater("Transfer failed. Check the game log, then turn Auto off and on.");
                    Debug.LogException(error);
                }
            }
        }

        void ReadDew(World world, EntityPlayerLocal player)
        {
            if (waterSite != Bases.Selected) waterError = null;
            waterSite = Bases.Selected;
            dewRows.Clear();
            waterMessage = "Loading base storage...";
            if (!waterSite.Ready(world)) return;
            dewRows = DewPlan(world, player, waterSite, false);
            waterMessage = dewRows.Count == 0 ? "No dew collectors in range. Check the base and its radius." : null;
        }

        void DrawDew(int offset, int rows)
        {
            var site = Bases.Selected;
            if (Selector(new Rect(265, 49, 425, 38), site.Name, () =>
            {
                var sites = Bases.Locations;
                return new InventoryPicker("Select base", sites.Select(s => s.Name), sites.ToList().IndexOf(site), i =>
                {
                    Bases.Select(sites[i]);
                    Changed = true;
                    RequestedTab = WorkshopTabs.Dew;
                });
            })) return;
            if (site != waterSite) return;
            if (Button(new Rect(700, 49, 230, 38), site.AutoWater ? site.CollectingWater ? "Auto ON" : "Turn off" : "Auto OFF", site.CollectingWater))
            {
                try { Bases.ToggleWater(); waterError = null; }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    waterError = "Could not save Auto. Previous setting kept.";
                }
            }
            Fill(new Rect(5, 98, 929, 48), Slate);
            Text(new Rect(15, 98, 910, 48), waterError ?? site.WaterPause ?? waterMessage ?? site.WaterResult ??
                (site == Bases.Nearby ? "Nearby follows you. Auto resets when you quit." : "Auto saves for this base and resumes in solo play."),
                16, waterError != null || site.WaterPause != null ? Warn : Color.white);
            Text(new Rect(15, 147, 270, 35), "DEW COLLECTOR", 15, bold: true);
            Text(new Rect(290, 147, 200, 35), "JARS     WATER", 15, bold: true);
            Text(new Rect(490, 147, 432, 35), "NEXT TRANSFER", 15, bold: true);
            for (int i = offset; i < Math.Min(offset + rows, dewRows.Count); i++)
            {
                int y = 183 + (i - offset) * 54;
                var row = dewRows[i];
                Fill(new Rect(5, y, 929, 51), i % 2 == 0 ? Slate : Ink);
                Text(new Rect(15, y, 270, 51), row.Name, 16);
                if (!row.Busy)
                {
                    Text(new Rect(298, y, 65, 51), row.Jars.ToString());
                    Text(new Rect(371, y, 90, 51), row.Water.ToString());
                }
                var steps = new List<string>();
                if (row.Busy) steps.Add("In use");
                else
                {
                    if (row.Loaded > 0) steps.Add(row.Loaded == 1 ? "Load 1 jar" : $"Load {row.Loaded} jars");
                    if (row.Stored > 0) steps.Add($"Store {row.Stored} water");
                    if (row.Jars + row.Loaded == 0) steps.Add("Need empty jars in storage");
                    if (row.Water > row.Stored) steps.Add("Check water destination or free space");
                }
                Text(new Rect(490, y, 433, 51), steps.Count > 0 ? string.Join("   /   ", steps) : "Waiting for water", 15,
                    row.Busy || row.Water > row.Stored || row.Jars + row.Loaded == 0 ? Warn : Secondary, wrap: true);
            }
            Text(new Rect(15, 512, 910, 52), "Auto takes up to two empty jars per collector from storage. Finished water follows Stash rules. Pin a box for each water type in Storage.", 16, wrap: true);
        }
    }
}
