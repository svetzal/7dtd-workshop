using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    internal sealed class InventoryOptions
    {
        public string Overflow = PlayerPrefs.GetString("Workshop.Overflow", "[Overflow]");
        public bool Remote = PlayerPrefs.GetInt("Workshop.RemoteStorage", 0) == 1;
        public int Days = Mathf.Clamp(PlayerPrefs.GetInt("Workshop.MemoryDays", 7), 1, 99);
        public StashMode Mode = (StashMode)Mathf.Clamp(PlayerPrefs.GetInt("Workshop.StashMode", 1), 0, 2);
        public void Save()
        {
            PlayerPrefs.SetString("Workshop.Overflow", Overflow.Trim());
            PlayerPrefs.SetInt("Workshop.RemoteStorage", Remote ? 1 : 0);
            PlayerPrefs.SetInt("Workshop.MemoryDays", Days);
            PlayerPrefs.SetInt("Workshop.StashMode", (int)Mode);
            PlayerPrefs.Save();
        }
    }

    internal sealed class StorageRow
    {
        public string Name;
        public Home Local;
        public string[] Pins;
        public int Index;
        public string Status => Pins.Length > 0 ? "Pinned to " + Pins[Index] :
            Local == null ? "Backpack" : Local.EmptySince.HasValue ? "Remembered" : "In storage";

        public static IEnumerable<string> StoredNames(ItemStackGrid grid) =>
            Enumerable.Range(0, grid.Length).Select(i => grid[i]).Where(StorageGrid.Storable)
                .Select(s => s.itemValue.ItemClass.GetItemName());

        public static IEnumerable<StorageRow> For(StorageGrid selected, IEnumerable<StorageGrid> boxes, StorageGrid bag)
        {
            var pins = boxes.OrderByDescending(box => box == selected)
                .SelectMany(box => box.Homes.Where(pair => pair.Value.Pinned)
                    .Select(pair => (Name: pair.Key, box.Label)))
                .ToLookup(pin => pin.Name, pin => pin.Label);
            var carried = bag.Before.Where(StorageGrid.Storable).Select(stack => stack.itemValue.ItemClass.GetItemName());
            foreach (string name in selected.Homes.Keys.Concat(carried).Concat(pins.Select(group => group.Key)).Distinct())
            {
                selected.Homes.TryGetValue(name, out var local);
                yield return new StorageRow { Name = name, Local = local, Pins = pins[name].ToArray() };
            }
        }
    }

    internal sealed class InventorySurvey
    {
        public readonly List<StorageGrid> Boxes = new List<StorageGrid>();
        public readonly List<BoxChoice> Containers = new List<BoxChoice>();
        public readonly StorageGrid Bag;
        public readonly StorageMemory Memory;
        public static IEnumerable<EntityVehicle> Vehicles(World world, EntityPlayerLocal player, int radius) =>
            world.Entities.list.OfType<EntityVehicle>().Where(v => !v.IsDead() && !v.IsMarkedForUnload() &&
                (v.position - player.position).sqrMagnitude <= radius * radius &&
                v.hasStorage() && v.LocalPlayerIsOwner() && !v.IsLockedForLocalPlayer(player) &&
                !v.isInteractionLocked && !v.HasDriver && v.GetFirstAttached() == null && v.bag?.ItemGrid != null)
                .OrderBy(v => v.entityId);

        public static bool InReach(Vector3 player, WorkshopBase site, bool remote) =>
            remote || (player - site.Origin(player)).sqrMagnitude <= site.Radius * site.Radius;

        public InventorySurvey(World world, EntityPlayerLocal player, WorkshopBase site, InventoryOptions options)
        {
            if (!InReach(player.position, site, options.Remote))
                throw new InvalidOperationException("Outside this base. Select Nearby or enable remote transfers.");
            if (!site.Ready(world)) throw new InvalidOperationException("Base chunks loading. Refresh to try again.");
            Bag = new StorageGrid(player.bag.ItemGrid, "Backpack");
            Memory = Bases.Storage;
            foreach (var box in Survey.InOrder(world, player, site).OfType<TileEntityComposite>())
            {
                if (!Report.CanInspect(box.PlayerPlaced, box.LocalPlayerIsOwner, box.IsUserAccessing())) continue;
                var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                if (grid == null || grid == Bag.Grid || Boxes.Any(b => b.Grid == grid)) continue;
                var p = box.ToWorldPos();
                string key = $"{p.x},{p.y},{p.z}/{box.blockValue.Block.GetBlockName()}";
                var sign = box.GetFeature<TEFeatureSignable>()?.GetAuthoredText()?.Text?.Trim();
                bool overflow = !string.IsNullOrWhiteSpace(options.Overflow) &&
                    string.Equals(sign, options.Overflow.Trim(), StringComparison.OrdinalIgnoreCase);
                string label = (string.IsNullOrWhiteSpace(sign) ? "Box" : sign) + $" ({p.x}, {p.y}, {p.z})";
                var memory = Memory;
                Dictionary<string, Home> Observe() => memory.Observe(key,
                    StorageRow.StoredNames(grid),
                    GameUtils.WorldTimeToTotalMinutes(world.GetWorldTime()), (ulong)options.Days * 1440);
                if (overflow) memory.ForgetLearned(key);
                Containers.Add(new BoxChoice(Boxes.Count, key, sign, $"{p.x}, {p.y}, {p.z}"));
                Boxes.Add(new StorageGrid(grid, label, box.SetModified, overflow ? null : Observe(), overflow));
                memory.Track(box, grid, key, overflow ? null : (Action)(() =>
                {
                    if (!box.LocalPlayerIsOwner || box.IsRemoving || !Bases.IsCurrent(memory)) return;
                    Observe();
                    memory.Save();
                }));
            }
            Memory.Save();
        }

        public InventoryPlan Plan(EntityVehicle vehicle, bool restock, StashMode mode, Loadout loadout)
        {
            var cargo = ReferenceEquals(vehicle, null) ? Bag : new StorageGrid(vehicle.bag.ItemGrid, vehicle.LocalizedEntityName, vehicle.SetBagModified);
            return new InventoryPlan(cargo, Boxes, restock, mode, ReferenceEquals(vehicle, null), loadout);
        }
    }
}
