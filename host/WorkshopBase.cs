using System;
using System.Collections.Generic;
using UnityEngine;

namespace Workshop
{
    // The host owns the observer so a diagnostics reload cannot orphan it.
    public static class WorkshopBase
    {
        static World session;
        static ChunkManager manager;
        static ChunkManager.ChunkObserver observer;
        static Vector3 center;
        static readonly HashSet<TileEntityWorkstation> fires = new HashSet<TileEntityWorkstation>();

        internal static int ActiveChunks { get; private set; }
        internal static bool Pinned => observer != null;
        internal static string Coordinates => $"{Math.Floor(center.x)}, {Math.Floor(center.y)}, {Math.Floor(center.z)}";

        internal static void Pin(World world, Vector3 position)
        {
            if (Pinned) return;
            var chunks = world.m_ChunkManager;
            // A 15 m sphere crosses at most one 16-block boundary in each direction.
            observer = chunks.AddChunkObserver(position, false, 2, -1);
            manager = chunks;
            session = world;
            center = position;
        }

        internal static void Release()
        {
            if (!Pinned) return;
            var handle = observer;
            var chunks = manager;
            observer = null;
            manager = null;
            session = null;
            ActiveChunks = 0;
            fires.Clear();
            chunks.RemoveChunkObserver(handle);
        }

        public static Vector3 Origin(World world, Vector3 player)
        {
            if (!Pinned) return player;
            if (!ReferenceEquals(session, world)) throw new InvalidOperationException("Workshop world changed");
            return center;
        }

        public static bool Ready(World world)
        {
            if (!Pinned) return true;
            ActiveChunks = 0;
            if (!ReferenceEquals(session, world) || !ReferenceEquals(manager, world.m_ChunkManager)) return false;
            ActiveChunks = CountReady(manager.GetActiveChunkSet(), (i, j) =>
                world.GetChunkSync(i, j) is Chunk chunk && !chunk.InProgressUnloading && !chunk.InProgressRegeneration);
            return ActiveChunks == 9;
        }

        internal static int CountReady(ArraySegment<long> active, Func<int, int, bool> loaded)
        {
            int x = (int)Math.Floor(center.x) >> 4;
            int z = (int)Math.Floor(center.z) >> 4;
            int count = 0;
            for (int i = x - 1; i <= x + 1; i++)
            for (int j = z - 1; j <= z + 1; j++)
            {
                var key = WorldChunkCache.MakeChunkKey(i, j);
                if (Array.IndexOf(active.Array, key, active.Offset, active.Count) >= 0 && loaded(i, j)) count++;
            }
            return count;
        }

        public static void TrackFire(TileEntityWorkstation station)
        {
            if (Pinned) fires.Add(station);
        }

        public static bool FinishedFire(TileEntityWorkstation station, bool busy)
        {
            if (!fires.Contains(station)) return false;
            if (!station.IsBurning) fires.Remove(station);
            return !busy && fires.Remove(station);
        }
    }
}
