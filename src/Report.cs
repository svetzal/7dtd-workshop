using System;
using System.Collections.Generic;
using System.Linq;

namespace Workshop
{
    internal sealed class Page
    {
        public readonly string Title;
        public readonly List<string> Lines = new List<string>();
        public Page(string title) => Title = title;
    }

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

        public static string Fuel(bool required, bool lit, double supply, double queue, double melt, int woodSeconds)
        {
            if (!required) return "No fuel required";
            string state = lit ? "Burning" : "Off";
            string result = $"{state}   {Duration(supply)} fuel";
            // The same fire runs the crafting queue and all melt slots simultaneously.
            double demand = Math.Max(queue, melt);
            double deficit = demand - supply;
            if (deficit > 0)
            {
                result += $"   Short {Duration(deficit)}";
                if (woodSeconds > 0) result += $" (~{Math.Ceiling(deficit / woodSeconds)} wood)";
            }
            else if (demand > 0) result += "   Covered";
            else if (supply <= 0) result += "   Empty";
            return result;
        }

        public static string RecipeLine(string output, bool unlocked, string missingTool)
        {
            if (!unlocked) output += "   [locked]";
            if (!string.IsNullOrEmpty(missingTool)) output += $"   [needs {missingTool}]";
            return output;
        }

        public static IEnumerable<string> Totals(IEnumerable<(string name, int count)> items) =>
            items.GroupBy(i => i.name).OrderBy(g => g.Key)
                .Select(g => $"{g.Key}   x{g.Sum(i => (long)i.count):N0}");
    }
}
