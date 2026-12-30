using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    internal sealed class StationRow
    {
        public string Name, Activity, Queue, Fuel, Shutdown;
        public bool Working, Paused;
    }

    internal static partial class Survey
    {
        public static StationRow StationStatus(TileEntityWorkstation tile, string name, bool busy)
        {
            if (busy) return new StationRow { Name = name, Activity = "In use" };
            var queue = (tile.Queue ?? Array.Empty<RecipeQueueItem>())
                .Where(q => q?.Recipe != null && q.Multiplier > 0).ToArray();
            bool fuel = tile.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel];
            bool lit = fuel && tile.IsBurning;
            bool crafting = queue.Length > 0;
            bool melting = MeltSeconds(tile) > 0;
            bool paused = fuel && !lit && (crafting || melting);
            return new StationRow {
                Name = name,
                Working = !paused && (crafting || melting),
                Paused = paused,
                Activity = paused ? "Fire off" : crafting && melting ? "Craft + melt" :
                    crafting ? "Crafting" : melting ? "Smelting" : lit ? "Idle fire" : "Idle",
                Queue = crafting ? $"{queue.Length}   /   {Report.Duration(QueueSeconds(queue))}" : "Empty",
                Fuel = fuel ? Report.Duration(tile.BurnTotalTimeLeft) : "-",
                Shutdown = !fuel ? "-" : Bases.IdleShutdownAt(tile) == true ? "10 sec" : "Off"
            };
        }

        public static List<StationRow> Stations(World world, EntityPlayerLocal player, WorkshopBase site) =>
            InOrder(world, player, site).OfType<TileEntityWorkstation>().Where(t => t.IsPlayerPlaced)
                .Select(t => StationStatus(t, Label(t), t.IsUserAccessing())).ToList();
    }

    public sealed partial class Diagnostics
    {
        List<StationRow> stationRows = new List<StationRow>();
        int stationFrame = -1;
        bool loadingStations;

        void DrawWorkstations(int offset, int rows)
        {
            // The loader checks base demand before drawing. Stop requesting chunks when the panel closes.
            if (GUI.enabled) stationFrame = Time.frameCount;
            Text(new Rect(332, 49, 580, 38), $"{Bases.Selected.Name}    /    {Bases.Selected.Radius} m    /    {stationRows.Count} stations",
                17, Color.white, TextAnchor.MiddleRight);
            if (stationRows.Count == 0)
            {
                Text(new Rect(14, 231, 912, 65), loadingStations ? "Loading base storage and stations..." :
                    "No player-placed workstations in range.", 18, Secondary, TextAnchor.MiddleCenter);
                return;
            }
            Text(new Rect(16, 97, 350, 38), "STATION", 15, Color.white, bold: true);
            Text(new Rect(380, 97, 145, 38), "ACTIVITY", 15, Color.white, bold: true);
            Text(new Rect(532, 97, 157, 38), "JOBS / TIME", 15, Color.white, bold: true);
            Text(new Rect(694, 97, 100, 38), "FUEL", 15, Color.white, bold: true);
            Text(new Rect(800, 97, 130, 38), "IDLE SHUTOFF", 15, Color.white, bold: true);
            for (int i = offset; i < Math.Min(offset + rows, stationRows.Count); i++)
            {
                var row = stationRows[i];
                int y = 137 + (i - offset) * 71;
                Fill(new Rect(5, y, 930, 68), row.Paused ? Blocked : Slate);
                Text(new Rect(16, y, 351, 68), row.Name, 17, Color.white, wrap: true);
                Text(new Rect(380, y, 145, 68), row.Activity, 16, row.Working ? Complete : Color.white, bold: true);
                Text(new Rect(532, y, 157, 68), row.Queue ?? "-", 16);
                Text(new Rect(694, y, 100, 68), row.Fuel ?? "-", 16);
                Text(new Rect(800, y, 130, 68), row.Shutdown ?? "-", 16);
            }
        }
    }
}
