using System.Numerics;

namespace VehicleFramework.Vehicles;

/// <summary>
/// What of a vehicle changes every tick it moves: its pose, speed and wheels, its engine, horn and turrets.
/// </summary>
public readonly record struct VehicleMotion(VehicleId Id, Vector3 Position, Quaternion Rotation, float Speed, WheelView[] Wheels)
{
    /// <summary>
    /// Whether its engine runs or is starting (false for one drawn by hand), the seconds since that start, and its driver's throttle.
    /// </summary>
    public bool EngineOn { get; init; }
    public float EngineAge { get; init; }
    public float Throttle { get; init; }
    /// <summary>
    /// The tick its horn last sounded (negative: never).
    /// </summary>
    public long HornTick { get; init; } = -1;
    /// <summary>
    /// Each weapon station's angles (<see cref="StationView.Angles"/>).
    /// </summary>
    public float[][] Angles { get; init; } = [];
    /// <summary>
    /// Its course under direct control (<see cref="VehicleSnapshot.Course"/>).
    /// </summary>
    public SteeredCourse? Course { get; init; }
}

/// <summary>
/// The motions, the second snapshot extra a server sends beside the roster (<see cref="VehicleViews"/>): a changed extra is sent whole, so the
/// roster stays unsent while vehicles only move. The third are the <see cref="VehicleGauges"/>.
/// </summary>
public sealed record VehicleMotions(IReadOnlyList<VehicleMotion> All)
{
    internal static readonly VehicleMotions None = new([]);

    sealed record Result(VehicleViews Views, VehicleGauges? Gauges, IReadOnlyList<VehicleSnapshot> Vehicles);

    /// <summary>
    /// The last join, kept for the roster and the gauges it was made with: the display asks many times a frame.
    /// </summary>
    Result? _joined;

    /// <summary>
    /// The roster's vehicles, in its order, each with its motion; one that is in only one of the two is left out.
    /// </summary>
    public IReadOnlyList<VehicleSnapshot> Join(VehicleViews views) => Join(views, null);

    /// <summary>
    /// The same with each one's figures from <paramref name="gauges"/>; one they don't tell of has full health (none destroyed) and no figures.
    /// </summary>
    internal IReadOnlyList<VehicleSnapshot> Join(VehicleViews views, VehicleGauges? gauges)
    {
        ArgumentNullException.ThrowIfNull(views);
        if (_joined is { } last && ReferenceEquals(last.Views, views) && ReferenceEquals(last.Gauges, gauges)) return last.Vehicles;

        var motions = new Dictionary<VehicleId, VehicleMotion>(All.Count);
        foreach (var motion in All) motions[motion.Id] = motion;
        var figures = new Dictionary<VehicleId, VehicleGauge>(gauges?.All.Count ?? 0);
        foreach (var gauge in gauges?.All ?? []) figures[gauge.Id] = gauge;

        var vehicles = new List<VehicleSnapshot>(views.All.Count);
        foreach (var v in views.All)
            if (motions.TryGetValue(v.Id, out var m)) vehicles.Add(Joined(v, m, figures.GetValueOrDefault(v.Id), gauges));

        _joined = new Result(views, gauges, vehicles);
        return vehicles;
    }

    static VehicleSnapshot Joined(VehicleSnapshot v, in VehicleMotion m, VehicleGauge? g, VehicleGauges? gauges)
    {
        var d = v.Definition;
        // As many wheels as this game's definition has: the display goes through them by it.
        var wheels = m.Wheels;
        if (wheels.Length != d.Wheels.Count) Array.Resize(ref wheels, d.Wheels.Count);
        bool engine = d.Power.Source == PowerSource.Engine;
        bool on = engine ? m.EngineOn : v.HasDriver && !v.Broken && d.Operable;

        var joined = v with
        {
            Position = m.Position,
            Rotation = m.Rotation,
            Speed = m.Speed,
            Wheels = wheels,
            Steer = Steered(d, wheels),
            EngineOn = on,
            // A hand-drawn one has no start to hear.
            EngineAge = engine ? m.EngineAge : on ? MotionsCodec.MostAge : 0,
            Throttle = m.Throttle,
            HornTick = m.HornTick,
            Course = m.Course,
            Night = gauges?.Night ?? false,
            Daylight = gauges?.Daylight ?? 1,
            Health = v.Destroyed ? 0 : g?.Health ?? 1,
            Stations = Stations(v, m, g),
        };
        if (g is null) return joined;

        var tanks = v.Tanks.Select((t, i) => i < g.Litres.Length ? t with { Litres = g.Litres[i] } : t).ToArray();
        return joined with
        {
            Load = g.Load,
            Fuel = g.Fuel,
            FuelCargo = g.FuelCargo,
            Tanks = tanks,
            FuelUnused = tanks.Where(t => !t.Transport && !t.Tap.Use).Sum(t => t.Litres),
            FuelRate = g.FuelRate,
            FuelPer100Km = g.FuelPer100Km,
            ElectricAsked = g.ElectricAsked,
            ElectricLoad = g.ElectricLoad,
            EngineLoad = g.EngineLoad,
            AmmoItems = g.AmmoItems,
            AmmoRounds = g.AmmoRounds,
            AmmoFill = g.AmmoFill,
            Watts = g.Watts,
        };
    }

    /// <summary>
    /// The steering as it is drawn, by the first wheel that steers (the driver's own is not sent).
    /// </summary>
    static float Steered(VehicleDefinition d, WheelView[] wheels)
    {
        if (!(d.MaxSteer > 0)) return 0;

        for (int w = 0; w < wheels.Length; w++)
            if (d.Wheels[w].Steers) return wheels[w].Steer / d.MaxSteer;

        return 0;
    }

    /// <summary>
    /// The roster's stations (their switches) with the motions' angles and the gauges' figures.
    /// </summary>
    static StationView[] Stations(VehicleSnapshot v, in VehicleMotion m, VehicleGauge? g)
    {
        var stations = new StationView[v.Stations.Length];
        for (int i = 0; i < stations.Length; i++)
        {
            var view = v.Stations[i] with { Angles = i < m.Angles.Length ? m.Angles[i] : [] };
            if (g is null || i >= g.Stations.Length)
            {
                stations[i] = view;
                continue;
            }

            var s = g.Stations[i];
            stations[i] = view with
            {
                Worked = s.Worked,
                Unpowered = s.Unpowered,
                Bears = s.Bears,
                Aiming = !s.Target.IsNone,
                Operator = s.Worked ? Operator(v, v.Definition.Stations[i].Seat) : CharacterId.None,
                Target = s.Target,
                Ordered = s.Ordered,
                Weapons = [.. view.Weapons.Select((w, k) => k < s.Weapons.Length
                    ? w with { Status = s.Weapons[k].Status, Stored = s.Weapons[k].Stored, Carried = s.Weapons[k].Carried }
                    : w)],
                Looks = [.. view.Weapons.Select((_, k) => new WeaponLook(0, 0) { Loading = k < s.Weapons.Length && s.Weapons[k].Status == WeaponStatus.Reloading })],
            };
        }

        return stations;
    }

    /// <summary>
    /// Who works a station of <paramref name="seat"/> (-1: the driver's).
    /// </summary>
    static CharacterId Operator(VehicleSnapshot v, int seat)
    {
        if (seat >= 0) return seat < v.Riders.Length ? v.Riders[seat] : CharacterId.None;

        for (int s = 0; s < v.Riders.Length; s++)
            if (!v.Riders[s].IsNone && v.Definition.Drives(s) && !(s < v.Passive.Length && v.Passive[s])) return v.Riders[s];

        return CharacterId.None;
    }
}

/// <summary>
/// Publishes the motions of a server's vehicles (<see cref="VehicleMotions"/>): a system of its own, since a system publishes one extra.
/// Nothing outside a server. It holds no state.
/// </summary>
public sealed class VehicleMotionSource : ITickSystem, ISnapshotSource
{
    public object? Publish(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (world.Settings.Server is null) return null;

        return world.SystemOf<VehicleSystem>() is { Count: > 0 } vehicles ? new VehicleMotions(vehicles.Motions()) : VehicleMotions.None;
    }
}
