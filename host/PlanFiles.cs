using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Workshop
{
    public static class PlanFiles
    {
        public static string Item(int id) => id <= 0 ? "" : ItemClass.GetForId(id).GetItemName();

        static string Key(Recipe r) => $"{Item(r.itemValueType)}|{r.count}|{r.craftingArea}|{Item(r.craftingToolType)}|{r.IsScrap}|{r.isQuest}|{r.isChallenge}|" +
            string.Join(",", r.ingredients.Select(i => $"{Item(i.itemValue.type)}={i.count}"));

        public static void WriteRecipe(BinaryWriter output, Recipe recipe) => output.Write(Key(recipe));

        public static Recipe ReadRecipe(BinaryReader input, IEnumerable<Recipe> recipes)
        {
            string key = input.ReadString();
            string product = key.Split('|')[0];
            return recipes.FirstOrDefault(r => r != null && r.ingredients != null &&
                ItemClass.GetForId(r.itemValueType)?.GetItemName() == product && Key(r) == key)
                ?? throw new InvalidDataException("Recipe unavailable for " + product);
        }

        public static void WriteSite(BinaryWriter output, WorkshopBase site)
        {
            output.Write(site?.Name ?? "");
            output.Write(site?.Coordinates ?? "");
        }

        public static WorkshopBase ReadSite(BinaryReader input)
        {
            string name = input.ReadString(), position = input.ReadString();
            if (name == "") return null;
            if (name == "Nearby") return Bases.Nearby;
            var matches = Bases.Locations.Where(b => b != Bases.Nearby && b.Coordinates == position);
            return matches.FirstOrDefault(b => b.Name == name) ?? matches.Single();
        }

        public static int Count(BinaryReader input)
        {
            int count = input.ReadInt32();
            if (count < 0 || count > 100000) throw new InvalidDataException("Invalid plan size");
            return count;
        }

        public static void Read(string path, Action<BinaryReader> load)
        {
            if (!File.Exists(path)) return;
            using var input = new BinaryReader(File.OpenRead(path));
            if (input.ReadInt32() != 1) throw new InvalidDataException("Unknown Workshop plan format");
            load(input);
            if (input.BaseStream.Position != input.BaseStream.Length) throw new InvalidDataException("Unexpected plan data");
        }

        public static void Write(string path, Action<BinaryWriter> save)
        {
            string temp = path + ".tmp";
            using (var output = new BinaryWriter(File.Create(temp)))
            {
                output.Write(1);
                save(output);
            }
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }

    public sealed partial class XUiC_WorkshopPlan
    {
        static string draft;
        public static string DraftWarning { get; private set; }

        public static void OpenDraft(string directory, IEnumerable<Recipe> recipes)
        {
            if (draft != null) return;
            string path = Path.Combine(directory, "WorkshopDraft.bin");
            try
            {
                var saved = new List<CraftProposal>();
                PlanFiles.Read(path, input => {
                    for (int n = PlanFiles.Count(input); n > 0; n--)
                        saved.Add(new CraftProposal { Recipe = PlanFiles.ReadRecipe(input, recipes),
                            Count = input.ReadInt32(), Tier = input.ReadInt32(), Location = PlanFiles.ReadSite(input) });
                });
                jobs.AddRange(saved);
                draft = path;
                DraftWarning = null;
            }
            catch (Exception error)
            {
                DraftWarning = "Cannot restore WorkshopDraft.bin. Draft changes are temporary.";
                Console.Error.WriteLine("[Workshop] " + DraftWarning + " " + error.Message);
            }
        }

        public static void SaveDraft()
        {
            removedJob = null;
            if (draft == null) return;
            try
            {
                PlanFiles.Write(draft, output => {
                    output.Write(jobs.Count);
                    foreach (var job in jobs)
                    {
                        PlanFiles.WriteRecipe(output, job.Recipe);
                        output.Write(job.Count);
                        output.Write(job.Tier);
                        PlanFiles.WriteSite(output, job.Location);
                    }
                });
                DraftWarning = null;
            }
            catch (Exception error)
            {
                DraftWarning = "Cannot save WorkshopDraft.bin. Check storage space.";
                Console.Error.WriteLine("[Workshop] " + DraftWarning + " " + error.Message);
            }
        }
    }
}
