using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Workshop
{
    internal sealed partial class StationProgress
    {
        Vector3i? position;
        int block, owner;
        bool reconnect;
        public bool CheckTray { get; private set; }

        internal void Write(BinaryWriter output)
        {
            if (!position.HasValue)
            {
                if (!station.TryGetTarget(out var tile)) throw new InvalidOperationException("Station unloaded");
                position = tile.ToWorldPos();
                block = tile.blockValue.type;
            }
            output.Write(position.Value.x);
            output.Write(position.Value.y);
            output.Write(position.Value.z);
            output.Write(block);
            output.Write(owner);
            output.Write(Name);
            output.Write(recipe.count);
            output.Write(recipe.craftingTier);
            output.Write(Total);
            output.Write(Done);
            output.Write(remaining);
            output.Write(expectedOutput ?? -1);
            output.Write(Delivered);
            output.Write(State);
            output.Write(CheckTray);
            output.Write(protectedCounts.Length);
            foreach (int count in protectedCounts) output.Write(count);
        }

        internal StationProgress(BinaryReader input, int product)
        {
            position = new Vector3i(input.ReadInt32(), input.ReadInt32(), input.ReadInt32());
            block = input.ReadInt32();
            owner = input.ReadInt32();
            Name = input.ReadString();
            recipe = new Recipe { itemValueType = product, count = input.ReadInt32(), craftingTier = input.ReadInt32() };
            Total = input.ReadInt32();
            Done = input.ReadInt32();
            remaining = input.ReadInt32();
            expectedOutput = input.ReadInt64();
            if (expectedOutput < 0) expectedOutput = null;
            Delivered = input.ReadBoolean();
            State = input.ReadString();
            CheckTray = input.ReadBoolean();
            protectedCounts = new int[PlanFiles.Count(input)];
            for (int i = 0; i < protectedCounts.Length; i++) protectedCounts[i] = input.ReadInt32();
            station = new WeakReference<TileEntityWorkstation>(null);
            reconnect = remaining > 0 && expectedOutput.HasValue;
            if (CheckTray) State = CheckWarning;
            else if (reconnect) State = "Waiting for station";
            else if (State == "Tray changed") State = "Output changed";
        }

        const string CheckWarning = "Check queue and Output";

        public void Retry() => CheckTray = false;

        bool Reconnect(HashSet<TileEntityWorkstation> nearby)
        {
            if (CheckTray) return false;
            var tile = nearby.FirstOrDefault(t => t.ToWorldPos() == position.Value);
            if (tile == null || tile.Queue == null || tile.Output == null || tile.IsUserAccessing())
            {
                State = "Waiting for station";
                return false;
            }
            if (tile.blockValue.type == block && tile.Output.Length == protectedCounts.Length)
            {
                // The original recipe object is gone. Locate this claim by its place in
                // the queue, including output that was already in the tray at dispatch.
                long through = Output(tile);
                if (through == expectedOutput)
                {
                    station.SetTarget(tile);
                    reconnect = false;
                    Done = Total;
                    State = "Complete";
                    return true;
                }
                for (int i = tile.Queue.Length - 1; i >= 0; i--)
                {
                    var entry = tile.Queue[i];
                    long count = Pending(entry);
                    through += count;
                    if (count == 0 || through != expectedOutput || entry.StartingEntityId != owner ||
                        entry.Quality != recipe.craftingTier || entry.Recipe.count != recipe.count ||
                        entry.Multiplier > Total - Done) continue;
                    station.SetTarget(tile);
                    queuedRecipe = entry.Recipe;
                    reconnect = false;
                    return true;
                }
            }
            CheckTray = true;
            State = CheckWarning;
            return false;
        }
    }
}
