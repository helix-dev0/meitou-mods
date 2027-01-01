using System.Globalization;
using Stockroom.Core;

namespace Stockroom.Window;

/// <summary>Numbers and phrases as the window writes them. No game types: checked without the game.</summary>
static class Words
{
    public static string Count(int n) => n.ToString("#,0", CultureInfo.InvariantCulture);

    /// <summary>A rate a day: whole from 100 up, else one decimal.</summary>
    public static string Rate(float v) =>
        v >= 100 ? MathF.Round(v).ToString("#,0", CultureInfo.InvariantCulture) : (MathF.Round(v * 10) / 10).ToString("0.#", CultureInfo.InvariantCulture);

    public static string Net(float v) => MathF.Abs(v) < .05f ? "0" : (v > 0 ? "+" : "-") + Rate(MathF.Abs(v));

    public static string Cats(long n) => "c." + n.ToString("#,0", CultureInfo.InvariantCulture);

    public static string Percent(float fill) => (int)MathF.Round(Math.Clamp(fill, 0, 1) * 100) + "%";

    /// <summary>"A, B, C, D, E and 2 more".</summary>
    public static string Few(IReadOnlyList<string> names, int most = 5) =>
        string.Join(", ", names.Take(most)) + (names.Count > most ? $" and {names.Count - most} more" : "");

    public static string Days(int n) => n == 1 ? "1 day" : Count(n) + " days";

    public static string Hours(float n)
    {
        int whole = (int)n;
        return whole == 1 ? "1 game hour" : $"{whole} game hours";
    }

    public const string Measuring = "Measuring", MeasuringCrop = "Measuring, needs one whole crop";

    /// <summary>What holds a machine back. <paramref name="stillMakes"/>: it made something lately, so it is short of an item, not out of it.</summary>
    public static string Why(Holdup holdup, string lacks, bool stillMakes, bool mine) => holdup switch
    {
        Holdup.Broken => "Broken",
        Holdup.NoPower => "No power",
        Holdup.Full => "Storage is full",
        Holdup.Lacks => (stillMakes ? "Short of " : "Out of ") + (lacks.Length > 0 ? lacks : "supplies"),
        Holdup.NoOrder => "Nothing to make",
        Holdup.Growing => "Growing",
        Holdup.Ripe => "Ripe, nobody harvesting",
        Holdup.Nobody => mine ? "Nobody mining" : "Nobody working",
        _ => Running,
    };

    public const string Running = "Running well", Idle = "Idle";

    /// <summary>"1 of 3 has miners".</summary>
    public static string Staffed(int with, int of, bool mine) => $"{with} of {of} {(with == 1 ? "has" : "have")} {(mine ? "miners" : "workers")}";
}
