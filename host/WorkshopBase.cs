using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    public interface IForgeAutomation
    {
        string Replenish(WorkshopBase site, int reserve, HashSet<TileEntityWorkstation> lit);
    }

    // A saved location owns its observer and Auto run independently of the UI selection.
    public sealed class WorkshopBase
    {
        readonly Vector3 center;
        ChunkManager manager;
        ChunkManager.ChunkObserver observer;
        readonly Dictionary<TileEntityWorkstation, float> idleSince = new Dictionary<TileEntityWorkstation, float>();
        float lastCheck;
        public bool ShutDownIdle { get; internal set; } = true;
        internal readonly ForgeRun Run = new ForgeRun();
        public string Name { get; internal set; }
        public int Radius { get; internal set; }
        public int Reserve => Run.Reserve;
        public bool Automatic => Run.Active;
        public string AutoPause => Run.PauseReason;
        internal bool AutoLoad;
        internal readonly HashSet<TileEntityWorkstation> Lit = new HashSet<TileEntityWorkstation>();
        public string WaterResult { get; set; }
        public bool AutoWater { get; internal set; }
        public string WaterPause { get; private set; }
        public bool CollectingWater => AutoWater && WaterPause == null;
        public void PauseWater(string reason)
        {
            WaterPause = reason;
        }

        public bool Active => observer != null;
        public string Coordinates => $"{Math.Floor(center.x)}, {Math.Floor(center.y)}, {Math.Floor(center.z)}";
        int Reach => (Radius + 15) / 16;
        public int RequiredChunks => (2 * Reach + 1) * (2 * Reach + 1);
        public int ActiveChunks { get; private set; }

        internal WorkshopBase(string name, Vector3 position, int radius)
        {
            Name = name;
            center = position;
            Radius = radius;
        }

        public Vector3 Origin(Vector3 player) => this == Bases.Nearby ? player : center;

        internal void Observe(World world, bool needed)
        {
            var chunks = world.m_ChunkManager;
            if (Active && (!needed || manager != chunks)) Release();
            if (!needed || Active || this == Bases.Nearby) return;
            observer = chunks.AddChunkObserver(center, false, Reach + 1, -1);
            manager = chunks;
        }

        internal void Release()
        {
            if (!Active) return;
            manager.RemoveChunkObserver(observer);
            observer = null;
            manager = null;
            ActiveChunks = 0;
        }

        public bool Ready(World world)
        {
            if (this == Bases.Nearby) return true;
            if (!Active || manager != world.m_ChunkManager) return false;
            ActiveChunks = CountReady(manager.GetActiveChunkSet(), (i, j) =>
                world.GetChunkSync(i, j) is Chunk chunk && !chunk.InProgressUnloading && !chunk.InProgressRegeneration);
            return ActiveChunks == RequiredChunks;
        }

        internal int CountReady(ArraySegment<long> active, Func<int, int, bool> loaded)
        {
            int x = (int)Math.Floor(center.x) >> 4;
            int z = (int)Math.Floor(center.z) >> 4;
            int count = 0;
            for (int i = x - Reach; i <= x + Reach; i++)
            for (int j = z - Reach; j <= z + Reach; j++)
            {
                var key = WorldChunkCache.MakeChunkKey(i, j);
                if (Array.IndexOf(active.Array, key, active.Offset, active.Count) >= 0 && loaded(i, j)) count++;
            }
            return count;
        }

        internal void ResetIdle() => idleSince.Clear();

        // Only consecutive observations count. An open window, pause or unloaded chunk
        // must not let a newly lit fire inherit an earlier idle interval.
        public void CheckIdle(float now, HashSet<TileEntityWorkstation> stations, Action<TileEntityWorkstation> extinguish)
        {
            if (now - lastCheck > 2 || now < lastCheck) ResetIdle();
            lastCheck = now;
            foreach (var station in new List<TileEntityWorkstation>(idleSince.Keys))
                if (!stations.Contains(station)) idleSince.Remove(station);
            foreach (var station in stations)
            {
                if (!Idle(station))
                {
                    idleSince.Remove(station);
                    continue;
                }
                if (!idleSince.TryGetValue(station, out float start)) idleSince.Add(station, now);
                else if (now - start >= 10)
                {
                    idleSince.Remove(station);
                    extinguish(station);
                }
            }
        }

        bool Idle(TileEntityWorkstation station)
        {
            if (!ShutDownIdle || this == Bases.Nearby || !station.IsPlayerPlaced || station.IsUserAccessing() ||
                !station.IsBurning || !station.isModuleUsed[(int)TileEntityWorkstation.Module.Fuel]) return false;
            foreach (var item in station.Queue ?? Array.Empty<RecipeQueueItem>())
                if (item?.Multiplier > 0) return false;
            if (station.isModuleUsed[(int)TileEntityWorkstation.Module.Material_Input])
            {
                var input = station.Input;
                if (input == null) return false;
                for (int i = 0; i < Math.Min(input.Length, station.InputSlotCount); i++)
                    if (input[i] != null && !input[i].IsEmpty()) return false;
            }
            return Bases.IdleShutdownAt(station) == true;
        }
    }
}
