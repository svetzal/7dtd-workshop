using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Workshop
{
    public static class Bases
    {
        static World session;
        static string path;
        static StorageMemory storage;
        public static StorageMemory Storage => storage ??= new StorageMemory(Path.GetDirectoryName(path));
        public static bool IsCurrent(StorageMemory memory) => storage == memory;
        static readonly List<WorkshopBase> locations = new List<WorkshopBase>();
        public static IReadOnlyList<WorkshopBase> Locations => locations;
        public static WorkshopBase Nearby { get; private set; }
        public static WorkshopBase Selected { get; private set; }

        static void Validate(string name, int radius, WorkshopBase current)
        {
            if (name.Length < 1 || name.Length > 20 || name.Any(char.IsControl))
                throw new ArgumentException("Enter a name of 1 to 20 characters.");
            if (locations.Any(b => b != current && string.Equals(name, b.Name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Choose a different name. This one is already in use.");
            if (radius < 5 || radius > 30 || radius % 5 != 0) throw new ArgumentException("Invalid base radius.");
        }

        static Vector3 Position(string text)
        {
            var fields = text.Split(' ');
            var position = new Vector3();
            if (fields.Length != 3) throw new InvalidDataException("Invalid base coordinates");
            for (int i = 0; i < 3; i++)
            {
                if (!float.TryParse(fields[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                    || float.IsNaN(value) || Math.Abs(value) >= int.MaxValue)
                    throw new InvalidDataException("Invalid base coordinates");
                position[i] = value;
            }
            return position;
        }

        public static void Open(string save, World world, int radius)
        {
            if (ReferenceEquals(session, world)) { Nearby.Radius = radius; return; }
            Close();
            session = world;
            path = Path.Combine(save, "WorkshopBases.txt");
            Selected = Nearby = new WorkshopBase("Nearby", default, radius);
            locations.Add(Nearby);
            try
            {
                if (File.Exists(path))
                {
                    foreach (string line in File.ReadAllLines(path))
                    {
                        var fields = line.Split('\t');
                        if (fields.Length < 4 || fields.Length > 7) throw new InvalidDataException("Invalid Workshop base");
                        var site = new WorkshopBase(fields[0], Position(fields[1]), int.Parse(fields[2]));
                        Validate(site.Name, site.Radius, null);
                        int index = Array.IndexOf(ForgeRun.Reserves, int.Parse(fields[3]));
                        if (index < 0) throw new InvalidDataException("Invalid reserve");
                        site.Run.Select(index);
                        if (fields.Length >= 5) site.ShutDownIdle = bool.Parse(fields[4]);
                        if (fields.Length >= 6) site.AutoLoad = bool.Parse(fields[5]);
                        if (fields.Length == 7) site.AutoWater = bool.Parse(fields[6]);
                        locations.Add(site);
                    }
                    if (locations.Count > 1) Selected = locations[1];
                }
                else
                {
                    var legacy = Path.Combine(save, "WorkshopBase.txt");
                    if (File.Exists(legacy))
                    {
                        Vector3 position;
                        try { position = Position(File.ReadAllText(legacy)); }
                        catch (InvalidDataException) { Console.WriteLine("[Workshop] Invalid legacy pin"); return; }
                        Add("Home Base", position, radius);
                    }
                }
            }
            catch { Close(); throw; }
        }

        static void Save(int? selectedReserve = null)
        {
            var temp = path + ".tmp";
            File.WriteAllLines(temp, locations.Skip(1).Select(b =>
            {
                var p = b.Origin(default);
                int reserve = b == Selected ? selectedReserve ?? b.Reserve : b.Reserve;
                return FormattableString.Invariant($"{b.Name}\t{p.x:R} {p.y:R} {p.z:R}\t{b.Radius}\t{reserve}\t{b.ShutDownIdle}\t{b.AutoLoad}\t{b.AutoWater}");
            }));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public static void Add(string name, Vector3 center, int radius, bool shutDownIdle = true)
        {
            name = name.Trim();
            Validate(name, radius, null);
            var site = new WorkshopBase(name, center, radius) { ShutDownIdle = shutDownIdle };
            locations.Add(site);
            try { Save(); }
            catch { locations.Remove(site); throw; }
            Selected = site;
        }

        public static void Select(WorkshopBase site)
        {
            if (!locations.Contains(site)) throw new ArgumentException("Select a saved base.");
            Selected = site;
        }

        // Nearby Auto owns only fires outside saved bases. In an overlap, OFF wins.
        public static bool? IdleShutdownAt(TileEntityWorkstation station)
        {
            var p = station.ToWorldPos();
            var center = new Vector3(p.x + .5f, p.y + .5f, p.z + .5f);
            bool? setting = null;
            foreach (var site in locations)
            {
                if (site == Nearby || (center - site.Origin(default)).sqrMagnitude > site.Radius * site.Radius) continue;
                if (!site.ShutDownIdle) return false;
                setting = true;
            }
            return setting;
        }

        static void Start(WorkshopBase site, IForgeAutomation planner, string reason)
        {
            site.Run.Start(session, reserve => planner.Replenish(site, reserve, site.Lit), reason);
        }

        internal static void Restore(IForgeAutomation planner, bool reloaded = false)
        {
            foreach (var site in locations)
                if (site.AutoLoad && site.AutoPause == null && (reloaded || !site.Automatic))
                    Start(site, planner, site.Automatic ? "Planner reloaded" : "Saved preference");
        }

        internal static void Toggle(IForgeAutomation planner)
        {
            var site = Selected;
            site.AutoLoad = !site.AutoLoad;
            try { if (site != Nearby) Save(); }
            catch { site.AutoLoad = !site.AutoLoad; throw; }
            if (site.AutoLoad) Start(site, planner, "Switched on");
            else
            {
                site.Run.Stop();
                site.Lit.Clear();
            }
        }

        public static void ToggleWater()
        {
            var site = Selected;
            site.AutoWater = !site.AutoWater;
            try { if (site != Nearby) Save(); }
            catch { site.AutoWater = !site.AutoWater; throw; }
            site.PauseWater(null);
        }

        internal static void SetReserve(int index)
        {
            if (Selected != Nearby) Save(ForgeRun.Reserves[index]);
            Selected.Run.Select(index);
        }

        public static void Edit(string name, int radius, bool busy, bool shutDownIdle)
        {
            var site = Selected;
            if (site == Nearby) throw new ArgumentException("Select a saved base.");
            name = name.Trim();
            Validate(name, radius, site);
            var old = (site.Name, site.Radius, site.ShutDownIdle);
            if (site.Radius != radius && (busy || site.AutoLoad || site.AutoWater))
                throw new ArgumentException("Finish orders and turn off forge and dew automation before changing radius.");
            site.Name = name;
            site.Radius = radius;
            site.ShutDownIdle = shutDownIdle;
            try { Save(); }
            catch { (site.Name, site.Radius, site.ShutDownIdle) = old; throw; }
            if (radius != old.Radius || !shutDownIdle) site.ResetIdle();
            if (radius != old.Radius) site.Release();
        }

        public static void Remove(bool busy)
        {
            var site = Selected;
            if (site == Nearby || site.AutoLoad || site.AutoWater || busy || XUiC_WorkshopPlan.Jobs.Any(j => j.Location == site))
                throw new ArgumentException("Turn off forge and dew automation, finish orders and reassign proposals first.");
            int index = locations.IndexOf(site);
            locations.RemoveAt(index);
            try { Save(); }
            catch { locations.Insert(index, site); throw; }
            site.Release();
            Selected = Nearby;
            Storage.RemoveBase(site);
        }

        internal static void Manage(World world, bool solo, bool planning, bool forges, Func<WorkshopBase, bool> busy)
        {
            if (!ReferenceEquals(session, world)) { Close(); return; }
            foreach (var site in locations)
            {
                if (!solo)
                {
                    if (site.Automatic) site.Run.Stop("Solo play required", true);
                    if (site.CollectingWater) site.PauseWater("Solo play required");
                    site.ResetIdle();
                }
                site.Observe(world, solo && (site.Automatic || site.CollectingWater || planning || (forges && site == Selected) || busy(site)));
            }
        }

        internal static void PauseAll(string reason)
        {
            foreach (var site in locations)
            {
                if (site.Automatic) site.Run.Stop(reason, true);
                if (site.CollectingWater) site.PauseWater(reason);
            }
        }

        internal static void Suspend()
        {
            foreach (var site in locations)
            {
                site.Run.Stop("Session ended");
                site.Lit.Clear();
                if (site == Nearby) site.AutoLoad = site.AutoWater = false;
                site.Release();
            }
        }

        internal static void Close()
        {
            Suspend();
            locations.Clear();
            storage = null;
            session = null;
            Selected = Nearby = null;
        }
    }
}
