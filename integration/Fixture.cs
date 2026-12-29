namespace Workshop
{
    public sealed class Diagnostics : IWorkshopView
    {
        int lines = 0;
        public int Scan(int? percent)
        {
#if BROKEN
            throw new System.InvalidOperationException("Scan failed");
#else
#if SECOND
            lines = 200 + (percent ?? 0);
#else
            lines = 100 + (percent ?? 0);
#endif
            return 1;
#endif
        }
        public int LineCount(int tab) => lines;
        public void Draw(int tab, int offset, int rows, string status) { }
    }
}
