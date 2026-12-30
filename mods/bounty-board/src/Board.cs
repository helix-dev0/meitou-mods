using System.Globalization;
using System.Numerics;
using Meitou.Simulation;

namespace BountyBoard;

/// <summary>One line of the viewer's board as text, for the window, the pins and the console.</summary>
sealed record Row(BountyLine Line, Target Target, string Reward, string Payers, string Where, string Status, Vector2? At, string? HandIn);

/// <summary>The viewer's own clan's board out of the snapshot, its texts remade only when a line or the hour changes.</summary>
sealed class Board(Targets targets)
{
    BountyLine[] _lines = [];
    Row[] _rows = [];
    long _hour;

    public IReadOnlyList<Row> Rows(WorldSnapshot snapshot)
    {
        var lines = BountyView.In(snapshot)?.Of(snapshot) ?? [];
        long hour = (long)snapshot.Clock.GameHours;
        if (hour == _hour && lines.SequenceEqual(_lines)) return _rows;

        (_lines, _hour) = ([.. lines], hour);
        return _rows = [.. _lines.Select(line => RowOf(line, snapshot.Clock.GameHours))];
    }

    Row RowOf(BountyLine line, double now)
    {
        bool ordinary = line.Key.StartsWith('@');
        var target = ordinary ? targets.Ordinary(line) : targets.Of(line.Key, line.Poster, line.Seen);
        // The bounty as the clan last saw it; a line never seen with one keeps what the poster or the record says, as a trophy poster always does.
        if (!ordinary && line.Reward > 0 && Posters.Of(line.Poster, line.Key)?.Trophy is null)
            target = target with { Reward = line.Reward, Payers = targets.Names(line.Payers), Factions = line.Payers };
        Vector2? at = line.Seen ? new(line.X, line.Z) : null;
        string where = at is { } seen ? $"last seen near {targets.TownNear(seen) ?? "nowhere"}, {Ago(now - line.Hours)}"
            : target.Hint ?? "whereabouts unknown";
        // Seen and with no bounty on their head (King Gurgler): a trophy poster's sum is gone from the line.
        return new(line, target,
            target.Reward > 0 ? Money(target.Reward) : "-",
            target.Payers ?? (line.Seen ? "no bounty on them" : "not on the poster"),
            where, line.Status.ToString(), at, targets.HandIn(line, target));
    }

    public static string Money(int amount) => "c." + amount.ToString("N0", CultureInfo.InvariantCulture);

    static string Ago(double hours) => hours switch
    {
        < 1 => "just now",
        < 2 => "1 hour ago",
        < 24 => $"{(int)hours} hours ago",
        < 48 => "1 day ago",
        _ => $"{(int)(hours / 24)} days ago",
    };
}
