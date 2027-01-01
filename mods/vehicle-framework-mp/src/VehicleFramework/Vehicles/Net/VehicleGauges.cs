namespace VehicleFramework.Vehicles;

/// <summary>
/// The gauges, the third snapshot extra a server sends: each vehicle's figures, which change all the time but need not be seen at once, and the
/// light of day. Sent apart so that they go out at most once a second, and neither with every pose nor with the roster.
/// </summary>
public sealed record VehicleGauges(IReadOnlyList<VehicleGauge> All, bool Night, float Daylight)
{
    internal static readonly VehicleGauges None = new([], false, 1);
}

/// <summary>
/// A vehicle's figures, as <see cref="VehicleSnapshot"/> has them: <paramref name="Health"/> 0 to 1, <paramref name="Load"/> in kilograms.
/// </summary>
public sealed record VehicleGauge(VehicleId Id, float Health, float Load)
{
    public float Fuel { get; init; }
    public float FuelCargo { get; init; }
    /// <summary>
    /// The litres in each tank, in <see cref="VehicleSnapshot.Tanks"/>' order.
    /// </summary>
    public float[] Litres { get; init; } = [];
    public float FuelRate { get; init; } = -1;
    public float FuelPer100Km { get; init; } = -1;
    public float ElectricAsked { get; init; }
    public float ElectricLoad { get; init; }
    public float EngineLoad { get; init; }
    public int AmmoItems { get; init; }
    public int AmmoRounds { get; init; }
    public float? AmmoFill { get; init; }
    /// <summary>
    /// The power of whoever draws it by hand (0 for one with an engine).
    /// </summary>
    public float Watts { get; init; }
    public StationGauge[] Stations { get; init; } = [];
}

/// <summary>
/// A weapon station's figures (<see cref="StationView"/>): they flip during a fight.
/// </summary>
public readonly record struct StationGauge(bool Worked, bool Unpowered, bool Bears, CharacterId Target, CharacterId Ordered, WeaponGauge[] Weapons);

/// <summary>
/// A weapon's (<see cref="WeaponView"/>).
/// </summary>
public readonly record struct WeaponGauge(WeaponStatus Status, int Stored, int Carried);

/// <summary>
/// Publishes the gauges of a server's vehicles (<see cref="VehicleGauges"/>): the same ones until a second of ticks has passed, or until the
/// vehicles or what one is fitted with have changed, so that a refitted one is right at once. Nothing outside a server. It holds no state of the
/// world's.
/// </summary>
public sealed class VehicleGaugeSource : ITickSystem, ISnapshotSource
{
    VehicleGauges? _last;
    long _at;
    (VehicleId Id, VehicleDefinition Definition)[] _of = [];

    public object? Publish(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (world.Settings.Server is null) return null;
        if (world.SystemOf<VehicleSystem>() is not { Count: > 0 } vehicles) return VehicleGauges.None;

        var sent = vehicles.Sent();
        if (_last is not null && (world.Tick - _at) < MathF.Round(1 / world.TickSeconds) && Same(sent)) return _last;

        _at = world.Tick;
        _of = [.. sent.Select(v => (v.Id, v.Definition))];
        return _last = vehicles.Gauges();
    }

    bool Same(IReadOnlyList<Vehicle> sent)
    {
        if (sent.Count != _of.Length) return false;

        for (int i = 0; i < _of.Length; i++)
            if (sent[i].Id != _of[i].Id || !ReferenceEquals(sent[i].Definition, _of[i].Definition)) return false;

        return true;
    }
}
