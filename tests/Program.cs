using System;
using System.Globalization;
using SkillsTracker;

var english = CultureInfo.InvariantCulture;
var french = CultureInfo.GetCultureInfo("fr-FR");
var start = Progress.Calculate(0f, 0.25f, false);
Equal(0.25d, start.Current, "accumulator at level zero");
Equal(1d, start.Goal, "native level zero requirement");
Equal("25.00%", start.Format(DisplayMode.Current, english), "current percentage");
Equal("75,00%", start.Format(DisplayMode.Remaining, french), "remaining percentage in French");
Equal("0.25/1 XP", start.Format(DisplayMode.Absolute, english), "current absolute XP");
Equal("0.75/1 XP", start.Format(DisplayMode.Absolute | DisplayMode.Remaining, english), "remaining absolute XP");

var afterDeath = Progress.Calculate(1.7f, 0.5f, false);
Near(1.9142135, afterDeath.Goal, "fractional levels use the native floored threshold");
var total = Progress.Calculate(1.7f, 0.5f, true);
Equal(1.5d, total.Current, "earned XP includes completed thresholds and the current accumulator");
Near(20300.612258, total.Goal, "total goal is the sum of all thresholds", 0.001);
Equal("0.01%", total.Format(DisplayMode.Total, english), "cumulative percentage");
Equal("99.99%", total.Format(DisplayMode.Total | DisplayMode.Remaining, english), "cumulative remaining percentage");
Equal("1.5/20300.61 XP", total.Format(DisplayMode.Total | DisplayMode.Absolute, english), "cumulative absolute XP");
Equal("20299.11/20300.61 XP", total.Format(
    DisplayMode.Total | DisplayMode.Absolute | DisplayMode.Remaining, english), "cumulative remaining XP");
Near(total.Goal, Progress.Calculate(100f, 0f, true).Current, "total XP at level 100");
var max = Progress.Calculate(100f, 0f, false);
Equal("100.00%", max.Format(DisplayMode.Current, english), "current percentage at level 100");
Equal("0.00%", max.Format(DisplayMode.Remaining, english), "remaining percentage at level 100");
Equal("0/500.5 XP", max.Format(DisplayMode.Absolute | DisplayMode.Remaining, english), "last threshold at level 100");
Equal(0d, Progress.Calculate(12f, -0.5f, false).Current, "clamp negative XP");

var tracking = new Tracking();
const int run = 101;
const int jump = 102;
const int custom = 476197535;
tracking.RecordGain(run, 10d);
tracking.RecordGain(jump, 11d);
Equal(true, tracking.IsVisible(run, 14.999d), "shown until five seconds after XP");
tracking.RecordGain(run, 14d);
Equal(true, tracking.IsVisible(run, 18.999d), "XP refreshes the deadline");
Equal(false, tracking.IsVisible(jump, 16d), "independent expiration");
Equal(false, tracking.IsVisible(run, 19d), "hidden at five seconds");

tracking.SetPinned(run, true);
tracking.RecordGain(run, 50d);
Equal(true, tracking.IsVisible(run, 500d), "pinned skill remains past the deadline");
tracking.SetPinned(run, false);
Equal(false, tracking.IsVisible(run, 51d), "XP on pinned skills creates no timer");
tracking.RecordGain(run, 55d);
tracking.SetPinned(run, true);
tracking.SetPinned(run, false);
Equal(false, tracking.IsVisible(run, 56d), "pinning discards any existing timer");
tracking.RecordGain(run, 58d);
tracking.SetPinned(custom, true);
tracking.ClearTemporary();
Equal(false, tracking.IsVisible(run, 59d), "turning off auto clears temporary entries");
Equal(true, tracking.IsVisible(custom, 59d), "turning off auto preserves pins");
tracking.SetPinned(jump, true);
var saved = tracking.SavePins();
tracking.RecordGain(run, 60d);
tracking.LoadPins(saved + ",invalid");
Equal(true, tracking.IsPinned(custom), "load saved custom skill");
Equal(true, tracking.IsPinned(jump), "load a second saved skill");
Equal(false, tracking.IsVisible(run, 61d), "loading clears timers");
tracking.LoadPins(null);
Equal(false, tracking.IsPinned(custom), "pins do not leak to a different character");
Console.WriteLine("SkillsTracker XP and tracking checks passed.");

static void Equal<T>(T expected, T actual, string scenario)
{
    if (!Equals(expected, actual))
        throw new Exception($"{scenario}: expected {expected}, got {actual}");
}

static void Near(double expected, double actual, string scenario, double tolerance = 0.00001)
{
    if (!(Math.Abs(expected - actual) <= tolerance))
        throw new Exception($"{scenario}: expected {expected}, got {actual}");
}
