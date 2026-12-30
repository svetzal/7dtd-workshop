using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Workshop
{
    public sealed class Home
    {
        public bool Pinned;
        public ulong? EmptySince;
    }

    public sealed class StorageMemory
    {
        readonly Dictionary<string, Dictionary<string, Home>> boxes = new Dictionary<string, Dictionary<string, Home>>();
        readonly string path;
        bool dirty;

        public StorageMemory(string directory)
        {
            path = Path.Combine(directory, "WorkshopStorage.txt");
            if (!File.Exists(path)) return;
            foreach (var line in File.ReadLines(path))
            {
                var fields = line.Split('\t');
                if (fields.Length != 4) throw new InvalidDataException("Invalid Workshop storage record");
                Get(fields[0]).Add(fields[1], new Home {
                    Pinned = bool.Parse(fields[2]), EmptySince = fields[3] == "" ? (ulong?)null : ulong.Parse(fields[3])
                });
            }
        }

        Dictionary<string, Home> Get(string key)
        {
            if (!boxes.TryGetValue(key, out var homes)) boxes.Add(key, homes = new Dictionary<string, Home>());
            return homes;
        }

        public Dictionary<string, Home> Observe(string key, IEnumerable<string> items, ulong now, ulong lifetime)
        {
            var homes = Get(key);
            var present = new HashSet<string>(items);
            foreach (string name in present)
            {
                if (!homes.TryGetValue(name, out var home))
                {
                    homes.Add(name, new Home());
                    dirty = true;
                }
                else if (home.EmptySince.HasValue) { home.EmptySince = null; dirty = true; }
            }
            foreach (var pair in homes.ToArray())
            {
                if (present.Contains(pair.Key) || pair.Value.Pinned) continue;
                var since = pair.Value.EmptySince;
                if (!since.HasValue || since > now) { pair.Value.EmptySince = now; dirty = true; }
                else if (now - since.Value >= lifetime) { homes.Remove(pair.Key); dirty = true; }
            }
            return homes;
        }

        // A tile can outlive a hot reload. Keep one subscription on the loader side.
        sealed class Watch
        {
            public Action Changed;
        }
        readonly ConditionalWeakTable<TileEntityComposite, Watch> watches = new ConditionalWeakTable<TileEntityComposite, Watch>();

        public void Track(TileEntityComposite box, ItemStackGrid grid, string key, Action changed)
        {
            var watch = watches.GetValue(box, tile =>
            {
                var listener = new Watch();
                grid.SlotChanged += _ =>
                {
                    try { listener.Changed?.Invoke(); }
                    catch (Exception error) { Debug.LogException(error); }
                };
                tile.Destroyed += _ =>
                {
                    listener.Changed = null;
                    Forget(key);
                    try { Save(); }
                    catch (Exception error) { Debug.LogException(error); }
                };
                return listener;
            });
            watch.Changed = changed;
        }

        internal void RemoveBase(WorkshopBase removed)
        {
            foreach (var key in boxes.Keys.ToArray())
            {
                var coord = key.Split('/')[0].Split(',');
                if (coord.Length != 3) continue;
                var center = new Vector3(int.Parse(coord[0]) + .5f, int.Parse(coord[1]) + .5f, int.Parse(coord[2]) + .5f);
                bool Contains(WorkshopBase site) => (site.Origin(default) - center).sqrMagnitude <= site.Radius * site.Radius;
                if (Contains(removed) && !Bases.Locations.Skip(1).Any(Contains)) Forget(key);
            }
            Save();
        }

        public void Pin(string key, string name)
        {
            Get(key)[name] = new Home { Pinned = true };
            dirty = true;
        }

        public void ForgetLearned(string key)
        {
            if (!boxes.TryGetValue(key, out var homes)) return;
            foreach (var pair in homes.ToArray())
                if (!pair.Value.Pinned) Forget(key, pair.Key);
        }

        public void Forget(string key, string name = null)
        {
            if (name == null) dirty |= boxes.Remove(key);
            else if (boxes.TryGetValue(key, out var homes)) dirty |= homes.Remove(name);
        }

        public void Save()
        {
            if (!dirty) return;
            string temp = path + ".tmp";
            File.WriteAllLines(temp, boxes.SelectMany(b => b.Value.Select(h =>
                $"{b.Key}\t{h.Key}\t{h.Value.Pinned}\t{h.Value.EmptySince}")));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
            dirty = false;
        }
    }
}
