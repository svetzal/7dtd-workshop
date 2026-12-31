using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Workshop
{
    internal sealed partial class CraftHistory
    {
        string path;
        public Expedition Expedition;
        public string Warning { get; private set; }
        public bool Unreadable { get; private set; }

        public void Open(string directory, IEnumerable<Recipe> recipes)
        {
            if (path != null || Unreadable) return;
            string file = Path.Combine(directory, "WorkshopOrders.bin");
            try
            {
                PlanFiles.Read(file, input => {
                    var ids = new Dictionary<string, int> { [""] = 0 };
                    for (int i = 1; i < ItemClass.list.Length; i++)
                        if (ItemClass.list[i]?.GetItemName() is string name && name.Length > 0) ids[name] = i;
                    var parts = new List<StationProgress>();
                    for (int n = PlanFiles.Count(input); n > 0; n--)
                    {
                        var root = new SubmittedJob(input, ids, parts);
                        // Older saves store the full warning as displayed to the player.
                        if (root.Status == "Ingredient pickup unconfirmed. Check trays before resuming.")
                            root.Status = PickupWarning;
                        foreach (var part in Claims(root))
                            if (root.Status == $"Check {part.Name} queue and tray. Resume checks again without reordering.")
                                root.Status = CheckStation(part.Name);
                        if (root.Stopped && root.Status != null &&
                            (root.Status.StartsWith("Restore ") || root.Status == CraftHistory.ReplacementPrompt))
                            root.Status = "Select Resume to check stock and review extra crafting costs.";
                        Jobs.Add(root);
                        if (!input.ReadBoolean()) continue;
                        var recipe = PlanFiles.ReadRecipe(input, recipes);
                        int tier = input.ReadInt32();
                        var stage = new List<StationProgress>();
                        for (int i = PlanFiles.Count(input); i > 0; i--) stage.Add(parts[input.ReadInt32()]);
                        var remaining = new Dictionary<int, long>();
                        for (int i = PlanFiles.Count(input); i > 0; i--) remaining.Add(ids[input.ReadString()], input.ReadInt64());
                        waiting.Add((root, recipe, tier, stage, remaining));
                    }
                    for (int n = PlanFiles.Count(input); n > 0; n--)
                        deliveries.Add((Jobs[input.ReadInt32()].Site, parts[input.ReadInt32()]));
                    // Earlier order files end after the tray claims.
                    if (input.BaseStream.Position < input.BaseStream.Length)
                    {
                        if (input.ReadString() != "Expedition") throw new InvalidDataException("Unknown order data");
                        Expedition = new Expedition(input.ReadString(), input.ReadInt32());
                    }
                });
                path = file;
            }
            catch (Exception error)
            {
                Expedition = null;
                Jobs.Clear();
                waiting.Clear();
                deliveries.Clear();
                Unreadable = true;
                Warning = "Cannot restore WorkshopOrders.bin. Check recipes and bases. Saved orders left untouched.";
                Console.Error.WriteLine("[Workshop] " + Warning + " " + error.Message);
            }
        }

        static bool KeepOrder(SubmittedJob job) => job.Stopped || job.BeltOrder != null ||
            (job.Stations.Count == 0 && job.Done < job.Total) ||
            job.Stations.Any(p => !p.PickupFinished && (Settings.Pickup != Delivery.Manual || p.Done < p.Total));

        public bool Save()
        {
            if (path == null) return !Unreadable;
            try
            {
                PlanFiles.Write(path, output => {
                    var owners = new Dictionary<StationProgress, int>();
                    var parts = new Dictionary<StationProgress, int>();
                    var roots = Jobs.Where(KeepOrder).ToList();
                    output.Write(roots.Count);
                    for (int i = 0; i < roots.Count; i++)
                    {
                        var root = roots[i];
                        root.Write(output, part => { owners.Add(part, i); parts.Add(part, parts.Count); });
                        var stage = waiting.SingleOrDefault(w => w.Final == root);
                        output.Write(stage.Final != null);
                        if (stage.Final == null) continue;
                        PlanFiles.WriteRecipe(output, stage.Recipe);
                        output.Write(stage.Tier);
                        output.Write(stage.Parts.Count);
                        foreach (var part in stage.Parts) output.Write(parts[part]);
                        output.Write(stage.Remaining.Count);
                        foreach (var pair in stage.Remaining)
                        {
                            output.Write(PlanFiles.Item(pair.Key));
                            output.Write(pair.Value);
                        }
                    }
                    // Tray claims must keep dispatch order, independent of the UI's newest-first order.
                    var claims = deliveries.Where(d => parts.ContainsKey(d.Part) && !d.Part.PickupFinished).ToList();
                    output.Write(claims.Count);
                    foreach (var claim in claims)
                    {
                        output.Write(owners[claim.Part]);
                        output.Write(parts[claim.Part]);
                    }
                    if (Expedition != null && roots.Any(job => job.Plan == Expedition.Plan))
                    {
                        output.Write("Expedition");
                        output.Write(Expedition.Loadout);
                        output.Write(Expedition.Plan);
                    }
                });
                Warning = null;
                return true;
            }
            catch (Exception error)
            {
                Warning = "Cannot save Workshop orders. Check disk space before leaving.";
                Console.Error.WriteLine("[Workshop] " + Warning + " " + error.Message);
                return false;
            }
        }
    }

    internal sealed partial class SubmittedJob
    {
        public string LoadoutName;
        public SupplyCraft BeltOrder;

        internal void Write(BinaryWriter output, Action<StationProgress> register)
        {
            PlanFiles.WriteSite(output, Site);
            output.Write(Plan);
            output.Write(PlanFiles.Item(Product));
            output.Write(Name);
            output.Write(Icon ?? "");
            output.Write(Total);
            output.Write(secondsPerCraft);
            output.Write(Stopped);
            output.Write(Status ?? "");
            output.Write(Stations.Count);
            foreach (var station in Stations)
            {
                register(station);
                station.Write(output);
            }
            output.Write(Components.Count);
            foreach (var component in Components) component.Write(output, register);
            output.Write(Branches.Count);
            foreach (var branch in Branches) branch.Write(output, Components);
            output.Write(BeltOrder != null);
            if (BeltOrder == null) return;
            output.Write(LoadoutName);
            output.Write(BeltOrder.Name);
            output.Write(BeltOrder.Slots.Count);
            foreach (var slot in BeltOrder.Slots) { output.Write(slot.Key); output.Write(slot.Value); }
        }

        internal SubmittedJob(BinaryReader input, Dictionary<string, int> ids, List<StationProgress> parts, bool component = false)
        {
            Site = PlanFiles.ReadSite(input);
            Plan = input.ReadInt32();
            Product = ids[input.ReadString()];
            Name = input.ReadString();
            Icon = input.ReadString();
            Total = input.ReadInt32();
            secondsPerCraft = input.ReadDouble();
            Stopped = input.ReadBoolean();
            Status = input.ReadString();
            if (Status == "") Status = null;
            Stations = new List<StationProgress>();
            for (int n = PlanFiles.Count(input); n > 0; n--) Stations.Add(new StationProgress(input, Product));
            parts.AddRange(Stations);
            int count = PlanFiles.Count(input);
            if (component && count != 0) throw new InvalidDataException("Nested component list");
            for (int n = count; n > 0; n--) Components.Add(new SubmittedJob(input, ids, parts, true));
            for (int n = PlanFiles.Count(input); n > 0; n--) Branches.Add(new ProgressBranch(input, ids, Components));
            if (!input.ReadBoolean()) return;
            LoadoutName = input.ReadString();
            BeltOrder = new SupplyCraft { Name = input.ReadString() };
            for (int n = PlanFiles.Count(input); n > 0; n--) BeltOrder.Slots.Add(input.ReadInt32(), input.ReadInt32());
        }
    }

    internal sealed partial class ProgressBranch
    {
        internal void Write(BinaryWriter output, List<SubmittedJob> components)
        {
            output.Write(Name);
            output.Write(Icon ?? "");
            output.Write(Need);
            output.Write(Depth);
            output.Write(PlanFiles.Item(Product));
            output.Write(Waiting);
            output.Write(planned);
            output.Write(Jobs.Count);
            foreach (var job in Jobs) output.Write(components.IndexOf(job));
        }

        internal ProgressBranch(BinaryReader input, Dictionary<string, int> ids, List<SubmittedJob> components)
        {
            Name = input.ReadString();
            Icon = input.ReadString();
            Need = input.ReadInt64();
            Depth = input.ReadInt32();
            Product = ids[input.ReadString()];
            Waiting = input.ReadBoolean();
            planned = input.ReadDouble();
            for (int n = PlanFiles.Count(input); n > 0; n--) Jobs.Add(components[input.ReadInt32()]);
        }
    }
}
