using System;

namespace Workshop
{
    // The host owns the cadence. A refreshed view can never start a second loop.
    internal sealed class ForgeRun
    {
        Func<int, string> pass;
        object world;
        double due;
        public bool Active => pass != null;
        public string Status { get; private set; } = "Off";
        public string PauseReason { get; private set; }
        public string Reason { get; private set; }
        public static readonly int[] Reserves = { 0, 25, 50, 75, 100 };
        public int ReserveIndex { get; private set; } = 1;
        public int Reserve => Reserves[ReserveIndex];
        public string ButtonLabel => Active ? "Auto-load ON" : PauseReason != null ? "Turn off" : "Auto-load OFF";

        public void Select(int index)
        {
            if (index == ReserveIndex) return;
            ReserveIndex = index;
            if (Active) Transition("Reserve changed");
        }

        public void Start(object session, Func<int, string> replenish, string reason)
        {
            world = session;
            pass = replenish;
            due = 0;
            PauseReason = null;
            Transition(reason);
        }

        public void Stop(string reason = "Switched off", bool pause = false)
        {
            if (!Active && PauseReason == null) return;
            pass = null;
            world = null;
            PauseReason = pause ? reason : null;
            Transition(reason);
        }

        void Transition(string reason)
        {
            Reason = reason;
            Status = Active ? "Starting" : PauseReason != null ? "Paused" : "Off";
        }

        public void Tick(object session, bool solo, bool paused, double now)
        {
            if (!Active) return;
            if (!solo || !ReferenceEquals(world, session))
            {
                Stop(solo ? "World changed" : "Solo play required", true);
                return;
            }
            if (paused || now < due) return;
            due = now + 2;
            try { Status = "On   " + pass(Reserve); }
            catch (Exception error)
            {
                Stop("Transfer failed (" + error.GetType().Name + ")", true);
                throw;
            }
        }
    }
}
