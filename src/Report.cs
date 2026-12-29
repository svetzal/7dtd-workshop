using System;

namespace Workshop
{
    internal static class Report
    {
        public const int Radius = 15;

        public static bool InRange(float dx, float dy, float dz) =>
            dx * dx + dy * dy + dz * dz <= Radius * Radius;

        public static bool CanInspect(bool placed, bool owned, bool busy) =>
            placed && owned && !busy;

        public static double Remaining(int count, float current, float each) =>
            count <= 0 ? 0 : Math.Max(0, current) + (count - 1) * Math.Max(0, each);

        public static string Duration(double seconds)
        {
            long s = (long)Math.Ceiling(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
