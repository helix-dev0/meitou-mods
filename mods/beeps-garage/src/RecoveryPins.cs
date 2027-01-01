using System.Numerics;
using Meitou.Game.Ui;
using Meitou.Simulation;

namespace BeepsGarage;

/// <summary>
/// The stolen vehicles of the viewer's clan on the world map: where it was last seen, and the newest rumour. Neither has a name under it, as the
/// map puts one over the town's own; the tooltip says what it is.
/// </summary>
sealed class RecoveryPins(Func<string, string> vehicleName, Func<string, string> tr, Func<string, object, string> trOne) : IUiExtension
{
    // None of the legend's colours: a red dot there is an enemy.
    static readonly Vector4 Seen = new(0.85f, 0.35f, 0.95f, 1f), Rumoured = new(0.95f, 0.8f, 0.35f, 1f);

    RecoveryView? _view;
    string? _clan;
    UiMapMarker[] _markers = [];

    public string Id => "BeepsGarage.recovery";

    public void Register(UiRegistration registration) => registration.AddMapMarkers(map => Markers(map.Snapshot));

    UiMapMarker[] Markers(WorldSnapshot snapshot)
    {
        var view = snapshot.Extras.OfType<RecoveryView>().FirstOrDefault();
        string? clan = snapshot.Viewer.FactionId;
        if (ReferenceEquals(view, _view) && clan == _clan) return _markers;

        (_view, _clan) = (view, clan);
        return _markers = view is null ? [] : Of(view, clan, vehicleName, tr, trOne);
    }

    /// <summary>The markers of one clan's marks: none of another's.</summary>
    internal static UiMapMarker[] Of(RecoveryView view, string? clan, Func<string, string> vehicleName, Func<string, string> tr,
        Func<string, object, string> trOne)
    {
        var markers = new List<UiMapMarker>();
        foreach (var mark in view.Marks.Where(m => m.Clan == clan))
        {
            string name = vehicleName(mark.Definition);
            markers.Add(new(new(mark.X, mark.Z), "Movement", Seen, Tooltip: $"{trOne("Your {1}", name)}\n{tr("Stolen. Last seen here.")}", Scale: 2.5f));
            if (mark.Rumoured)
                markers.Add(new(new(mark.RumourX, mark.RumourZ), "NewDiscovered", Rumoured,
                    Tooltip: trOne("Word is, a {1} like yours was seen around here.", name), Scale: 1.5f));
        }

        return [.. markers];
    }
}
