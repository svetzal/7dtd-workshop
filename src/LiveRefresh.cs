namespace Workshop
{
    // Unity can draw the same frame several times for input, layout and repaint.
    internal sealed class LiveRefresh
    {
        int visible;
        float next;

        public bool Due(int tab, bool enabled, float now, bool workstations = false)
        {
            if (!enabled || (tab != WorkshopTabs.Home && tab != WorkshopTabs.Forges && tab != WorkshopTabs.Dew && tab != WorkshopTabs.Progress && !(tab == WorkshopTabs.Bases && workstations)))
            {
                visible = 0;
                return false;
            }
            if (visible == tab && now < next) return false;
            visible = tab;
            next = now + 1;
            return true;
        }
    }
}
