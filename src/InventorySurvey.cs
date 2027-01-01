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

    internal enum StorageView { Contents, Backpack, Pinned, Remembered, Rules }

    internal sealed class StorageRow
    {
        public string Name;
        public Home Local;
        public string[] Pins;
        public int Index;
        public string Status => Pins.Length > 0 ? "Pinned to " + Pins[Index] :
            Local == null ? "Backpack" : Local.EmptySince.HasValue ? "Remembered" : "In storage";

        public static IEnumerable<string> StoredNames(ItemStackGrid grid) =>
            Enumerable.Range(0, grid.Length).Select(i => grid[i]).Where(StorageGrid.Pinnable)
                .Select(s => s.itemValue.ItemClass.GetItemName());

        public static int PinContents(StorageMemory memory, string key, StorageGrid box, IEnumerable<StorageRow> rows)
        {
            if (box.Overflow) throw new InvalidOperationException("Overflow storage cannot accept pins.");
            var contents = new HashSet<string>(StoredNames(box.Grid));
            var names = rows.Select(r => r.Name).Distinct().ToList();
            if (!contents.IsSupersetOf(names)) throw new InvalidOperationException("Box contents changed. Refresh to review.");
            int added = 0;
            foreach (var name in names)
            {
                if (box.Homes.TryGetValue(name, out var home) && home.Pinned) continue;
                memory.Pin(key, name);
                added++;
            }
            memory.Save();
            return added;
        }

        public static IEnumerable<StorageRow> For(StorageGrid selected, IEnumerable<StorageGrid> boxes, StorageGrid bag, StorageView view)
        {
            var pins = boxes.OrderByDescending(box => box == selected)
                .SelectMany(box => box.Homes.Where(pair => pair.Value.Pinned)
                    .Select(pair => (Name: pair.Key, box.Label)))
                .ToLookup(pin => pin.Name, pin => pin.Label);
            var names = view switch
            {
                StorageView.Contents => StoredNames(selected.Grid),
                StorageView.Backpack => StoredNames(bag.Grid),
                StorageView.Pinned => selected.Homes.Where(p => p.Value.Pinned).Select(p => p.Key),
                StorageView.Remembered => selected.Homes.Where(p => !p.Value.Pinned && p.Value.EmptySince.HasValue).Select(p => p.Key),
                _ => Array.Empty<string>()
            };
            foreach (string name in names.Distinct())
            {
                selected.Homes.TryGetValue(name, out var local);
                yield return new StorageRow { Name = name, Local = local, Pins = pins[name].ToArray() };
            }
        }
    }

    internal sealed partial class InventorySurvey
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

        public static IEnumerable<(TileEntityComposite Box, ItemStackGrid Grid, string Key, string Sign, string Coordinates)>
            AccessibleBoxes(World world, EntityPlayerLocal player, WorkshopBase site)
        {
            var seen = new HashSet<ItemStackGrid>();
            foreach (var box in Survey.InOrder(world, player, site).OfType<TileEntityComposite>())
            {
                if (!Report.CanInspect(box.PlayerPlaced, box.LocalPlayerIsOwner, box.IsUserAccessing())) continue;
                var grid = box.GetFeature<TEFeatureStorage>()?.ItemGrid;
                if (grid == null || grid == player.bag.ItemGrid || !seen.Add(grid)) continue;
                var p = box.ToWorldPos();
                string key = $"{p.x},{p.y},{p.z}/{box.blockValue.Block.GetBlockName()}";
                var sign = box.GetFeature<TEFeatureSignable>()?.GetAuthoredText()?.Text?.Trim();
                yield return (box, grid, key, sign, $"{p.x}, {p.y}, {p.z}");
            }
        }

        public InventorySurvey(World world, EntityPlayerLocal player, WorkshopBase site, InventoryOptions options, ItemCategories categories)
        {
            if (!InReach(player.position, site, options.Remote))
                throw new InvalidOperationException("Outside this base. Select Nearby or enable remote transfers.");
            if (!site.Ready(world)) throw new InvalidOperationException("Base chunks loading. Refresh to try again.");
            Bag = new StorageGrid(player.bag.ItemGrid, "Backpack");
            Memory = Bases.Storage;
            ReadBoxes(world, player, site, options, categories, Boxes, Containers);
        }

        internal static void ReadBoxes(World world, EntityPlayerLocal player, WorkshopBase site,
            InventoryOptions options, ItemCategories categories, List<StorageGrid> boxes, List<BoxChoice> containers = null)
        {
            var memory = Bases.Storage;
            foreach (var (box, grid, key, sign, coordinates) in AccessibleBoxes(world, player, site))
            {
                bool overflow = !string.IsNullOrWhiteSpace(options.Overflow) &&
                    string.Equals(sign, options.Overflow.Trim(), StringComparison.OrdinalIgnoreCase);
                string label = (string.IsNullOrWhiteSpace(sign) ? "Box" : sign) + $" ({coordinates})";
                Dictionary<string, Home> Observe() => memory.Observe(key,
                    StorageRow.StoredNames(grid),
                    GameUtils.WorldTimeToTotalMinutes(world.GetWorldTime()), (ulong)options.Days * 1440);
                if (overflow) memory.ForgetLearned(key);
                containers?.Add(new BoxChoice(boxes.Count, key, sign, coordinates));
                boxes.Add(new StorageGrid(grid, label, box.SetModified, overflow ? null : Observe(), overflow,
                    name => categories.RouteFor(key, name), categories.IsGeneral(key)));
                memory.Track(box, grid, key, overflow ? null : (Action)(() =>
                {
                    if (!box.LocalPlayerIsOwner || box.IsRemoving || !Bases.IsCurrent(memory)) return;
                    Observe();
                    memory.Save();
                }));
            }
            memory.Save();
        }

        public InventoryPlan Plan(EntityVehicle vehicle, bool restock, StashMode mode, Loadout loadout, CategoryFilter filter, bool withBackpack = false)
        {
            var cargo = ReferenceEquals(vehicle, null) ? Bag : new StorageGrid(vehicle.bag.ItemGrid, Diagnostics.VehicleLabel(vehicle), vehicle.SetBagModified);
            if (withBackpack && !restock) return new InventoryPlan(Bag, cargo, Boxes, mode, loadout, filter);
            return new InventoryPlan(cargo, Boxes, restock, mode, ReferenceEquals(vehicle, null), loadout, filter);
        }
    }
}
