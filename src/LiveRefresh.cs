namespace Workshop
{
    // Unity can draw the same frame several times for input, layout and repaint.
    internal sealed class LiveRefresh
    {
        int visible;
        float next;

        public bool Due(int tab, bool enabled, float now)
        {
            if (!enabled || (tab != WorkshopTabs.Forges && tab != WorkshopTabs.Progress))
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
