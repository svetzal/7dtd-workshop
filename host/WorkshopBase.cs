using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    // A saved location owns its observer and Auto run independently of the UI selection.
    public sealed class WorkshopBase
    {
        readonly Vector3 center;
        ChunkManager manager;
        ChunkManager.ChunkObserver observer;
        readonly HashSet<TileEntityWorkstation> fires = new HashSet<TileEntityWorkstation>();
        internal readonly ForgeRun Run = new ForgeRun();
        public string Name { get; internal set; }
        public int Radius { get; internal set; }
        public int Reserve => Run.Reserve;
        public bool Automatic => Run.Active;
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
            fires.Clear();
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

        public void TrackFire(TileEntityWorkstation station)
        {
            if (Active) fires.Add(station);
        }

        public bool FinishedFire(TileEntityWorkstation station, bool busy)
        {
            if (!fires.Contains(station)) return false;
            if (!station.IsBurning) fires.Remove(station);
            return !busy && fires.Remove(station);
        }
    }
}
