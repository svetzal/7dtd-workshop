using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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

        static int reach;
        internal static int RequiredChunks => (2 * reach + 1) * (2 * reach + 1);
        internal static int ActiveChunks { get; private set; }
        public static bool Pinned => observer != null;
        internal static string Coordinates => $"{Math.Floor(center.x)}, {Math.Floor(center.y)}, {Math.Floor(center.z)}";

        static string PinPath(string save) => Path.Combine(save, "WorkshopBase.txt");

        internal static void Remember(string save, World world, Vector3 position, int radius)
        {
            Pin(world, position, radius);
            try
            {
                File.WriteAllText(PinPath(save), FormattableString.Invariant($"{center.x:R} {center.y:R} {center.z:R}"));
            }
            catch
            {
                Release();
                throw;
            }
        }

        internal static void Forget(string save)
        {
            File.Delete(PinPath(save));
            Release();
        }

        internal static bool Restore(string save, World world, int radius)
        {
            string path = PinPath(save);
            if (Pinned || !File.Exists(path)) return false;
            string[] fields = File.ReadAllText(path).Split(' ');
            var position = new Vector3();
            bool valid = fields.Length == 3;
            for (int i = 0; valid && i < 3; i++)
            {
                valid = float.TryParse(fields[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                    && !float.IsNaN(value) && Math.Abs(value) < int.MaxValue;
                position[i] = value;
            }
            if (!valid)
            {
                Console.WriteLine("[Workshop] Ignoring invalid base coordinates in " + path);
                return false;
            }
            Pin(world, position, radius);
            return true;
        }

        internal static void CheckSession(World world, bool solo)
        {
            if (Pinned && (!solo || !ReferenceEquals(session, world) || !ReferenceEquals(manager, world.m_ChunkManager)))
                Release();
        }

        internal static void Pin(World world, Vector3 position, int radius)
        {
            if (Pinned) return;
            var chunks = world.m_ChunkManager;
            reach = (radius + 15) / 16;
            observer = chunks.AddChunkObserver(position, false, reach + 1, -1);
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
            return ActiveChunks == RequiredChunks;
        }

        internal static int CountReady(ArraySegment<long> active, Func<int, int, bool> loaded)
        {
            int x = (int)Math.Floor(center.x) >> 4;
            int z = (int)Math.Floor(center.z) >> 4;
            int count = 0;
            for (int i = x - reach; i <= x + reach; i++)
            for (int j = z - reach; j <= z + reach; j++)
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
