using System;

namespace Workshop
{
    public static class WorkshopLayout
    {
        // Leave room around the frame on large screens. Keep the original fit on small ones.
        public static float Scale(int width, int height)
        {
            float fit = Math.Min(width / 1000f, height / 680f);
            return Math.Min(fit, Math.Max(1.2f, fit * .82f));
        }

        internal static int ClampPage(int offset, int rows, int count) =>
            Math.Min(offset, Math.Max(0, count - 1) / rows * rows);
    }
}
