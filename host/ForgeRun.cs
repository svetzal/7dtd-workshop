using System;

namespace Workshop
{
    // The host owns the cadence. A refreshed view can never start a second loop.
    public interface IForgeAutomation
    {
        Func<string> CreatePass(int? stockpilePercent);
    }

    internal sealed class ForgeRun
    {
        Func<string> pass;
        object world;
        double due;
        public bool Active => pass != null;
        public string Status { get; private set; } = "Off";

        public string ButtonLabel => Active ? "Auto ON" : "Auto OFF";

        public void Toggle(object session, IForgeAutomation automation, int? target, bool stale)
        {
            if (Active) Stop();
            else if (!stale && automation != null) Start(session, automation.CreatePass(target));
        }

        public void Start(object session, Func<string> replenish)
        {
            world = session;
            pass = replenish;
            due = 0;
            Status = "Starting";
        }

        public void Stop(string status = "Off")
        {
            pass = null;
            world = null;
            Status = status;
        }

        public void Tick(object session, bool solo, bool paused, double now)
        {
            if (!Active) return;
            if (!solo || !ReferenceEquals(world, session))
            {
                Stop();
                return;
            }
            if (paused || now < due) return;
            due = now + 2;
            try { Status = "On   " + pass(); }
            catch
            {
                Stop("Stopped - check game log");
                throw;
            }
        }
    }
}
