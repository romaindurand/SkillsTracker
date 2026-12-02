using System;
using System.Globalization;

namespace SkillsTracker
{
    [Flags]
    internal enum DisplayMode
    {
        Current = 0,
        Remaining = 1,
        Absolute = 2,
        Total = 4
    }

    internal readonly struct Progress
    {
        private const int MaxLevel = 100;
        private static readonly double[] Cumulative = BuildThresholds();

        internal readonly double Current;
        internal readonly double Goal;

        private Progress(double current, double goal)
        {
            Current = current;
            Goal = goal;
        }

        internal static Progress Calculate(float level, float accumulator, bool total)
        {
            int completed = Math.Max(0, Math.Min(MaxLevel, (int)level));
            int step = Math.Min(completed, MaxLevel - 1);
            double threshold = Threshold(step);
            double current = completed == MaxLevel ? threshold : Math.Max(0, Math.Min(threshold, accumulator));

            return total
                ? new Progress(Cumulative[step] + current, Cumulative[MaxLevel])
                : new Progress(current, threshold);
        }

        internal string Format(DisplayMode mode, CultureInfo culture)
        {
            double value = (mode & DisplayMode.Remaining) != 0 ? Goal - Current : Current;
            return (mode & DisplayMode.Absolute) != 0
                ? value.ToString("0.##", culture) + "/" + Goal.ToString("0.##", culture) + " XP"
                : (value / Goal * 100).ToString("F2", culture) + "%";
        }

        // Skills.Skill.GetNextLevelRequirement uses floor(level + 1) and float arithmetic.
        private static float Threshold(int level) => 0.5f * (float)Math.Pow(level + 1, 1.5) + 0.5f;

        private static double[] BuildThresholds()
        {
            var thresholds = new double[MaxLevel + 1];
            for (int level = 0; level < MaxLevel; level++)
                thresholds[level + 1] = thresholds[level] + Threshold(level);
            return thresholds;
        }
    }
}
