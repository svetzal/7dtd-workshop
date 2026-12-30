using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Workshop
{
    // Only this contract crosses the assembly boundary. The host owns all game callbacks.
    public interface IWorkshopView
    {
        int Scan(int reservePercent);
        int LineCount(int tab);
        void Draw(int tab, int offset, int rows, string status);
    }

    public interface IWorkshopActivity
    {
        bool HasWork { get; }
        bool NeedsBase(WorkshopBase site);
        void Tick(World world, EntityPlayerLocal player, float now);
    }

    public sealed class ReloadableView
    {
        byte[] loaded;
        public IWorkshopView Current { get; private set; }
        public int Count { get; private set; }
        public int Revision { get; private set; }

        public bool Refresh(string path, int reservePercent)
        {
            byte[] bytes = File.ReadAllBytes(path);
            bool changed = loaded == null || !loaded.SequenceEqual(bytes);
            Type type = changed
                ? Assembly.Load(bytes).GetType("Workshop.Diagnostics", true)
                : Current.GetType();
            var candidate = (IWorkshopView)Activator.CreateInstance(type);
            int count = candidate.Scan(reservePercent);
            if (count < 1) throw new InvalidDataException("Workshop returned no views.");

            // Keep the previous snapshot intact until the replacement scan succeeds.
            Current = candidate;
            Count = count;
            loaded = bytes;
            if (changed) Revision++;
            return changed;
        }
    }
}
