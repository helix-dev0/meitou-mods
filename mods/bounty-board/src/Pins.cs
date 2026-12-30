using System.Numerics;
using Meitou.Game.Ui;

namespace BountyBoard;

/// <summary>
/// The board's markers on the world map: a flag where the clan last saw each pinned target, none before it has. Targets close together share
/// one flag, as overlapping flags would hide all but one. A flag has no name under it: the map only puts a label below, over the town's own name, so
/// the tooltip says who is there.
/// </summary>
sealed class Pins(Board board) : IUiExtension
{
    static readonly Vector4 Wanted = new(1f, 0.33f, 0.2f, 1f), Over = new(0.6f, 0.6f, 0.6f, 1f);

    /// <summary>About a town's width: flags nearer than this overlap on the map.</summary>
    const float Near = 1500;

    IReadOnlyList<Row>? _rows;
    UiMapMarker[] _markers = [];

    public string Id => "helix.bounty-board";

    public void Register(UiRegistration registration) => registration.AddMapMarkers(map => Markers(board.Rows(map.Snapshot)));

    UiMapMarker[] Markers(IReadOnlyList<Row> rows)
    {
        if (ReferenceEquals(rows, _rows)) return _markers;

        _rows = rows;
        List<(Vector2 At, List<Row> Rows)> spots = [];
        foreach (var row in rows)
        {
            if (!row.Line.Pin || row.At is not { } at) continue;   // never seen: nothing to flag
            int spot = spots.FindIndex(s => Vector2.Distance(s.At, at) < Near);
            if (spot < 0) spots.Add((at, [row]));
            else spots[spot].Rows.Add(row);
        }
        return _markers = [.. spots.Select(s => Marker(s.At, s.Rows))];
    }

    static UiMapMarker Marker(Vector2 at, List<Row> here) => new(at, "Movement",
        here.Exists(r => r.Line.Status == BountyStatus.Wanted) ? Wanted : Over,
        Tooltip: string.Join("\n \n", here.Select(r => $"{r.Target.Name}\nBounty\t{r.Reward}\nPaid by\t{r.Payers}\nStatus\t{r.Status}\n{r.Where}")),
        Scale: 2.5f);
}
