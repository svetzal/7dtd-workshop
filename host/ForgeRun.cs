using System;

namespace Workshop
{
    // The host owns the cadence. A refreshed view can never start a second loop.
    public interface IForgeAutomation
    {
        Func<string> CreatePass(int reservePercent);
    }

    internal sealed class ForgeRun
    {
        readonly Action onStop;
        public ForgeRun(Action onStop = null) => this.onStop = onStop;
        Func<string> pass;
        object world;
        double due;
        public bool Active => pass != null;
        public string Status { get; private set; } = "Off";

        public static readonly int[] Reserves = { 0, 25, 50, 75, 100 };
        public int ReserveIndex { get; private set; } = 1;
        public int Reserve => Reserves[ReserveIndex];

        public void Select(int index)
        {
            if (index == ReserveIndex) return;
            Stop();
            ReserveIndex = index;
        }

        public string ButtonLabel => Active ? "Auto ON" : "Auto OFF";

        public void Toggle(object session, IForgeAutomation automation, bool stale)
        {
            if (Active) Stop();
            else if (!stale && automation != null) Start(session, automation.CreatePass(Reserve));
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
            onStop?.Invoke();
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
