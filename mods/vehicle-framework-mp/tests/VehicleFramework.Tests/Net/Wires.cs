using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// The codecs over bytes as the engine runs them.
/// </summary>
static class Wires
{
    public static RosterCodec Roster { get; } = new(TestVehicles.All, TestVehicles.Components);
    public static MotionsCodec Motions { get; } = new();
    public static GaugesCodec Gauges { get; } = new();

    public static VehicleSnapshot Cart(int id) => new(new VehicleId(id), TestVehicles.CartDefinition.Stocked, Vector3.Zero, Quaternion.Identity, [],
        [CharacterId.None, CharacterId.None]);

    public static byte[] Bytes<T>(ISnapshotExtraCodec<T> codec, T extra) where T : class
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) codec.Write(writer, extra);
        return stream.ToArray();
    }

    public static T Read<T>(ISnapshotExtraCodec<T> codec, byte[] bytes) where T : class
    {
        using var reader = new BinaryReader(new MemoryStream(bytes, writable: false), System.Text.Encoding.UTF8);
        return codec.Read(reader);
    }

    public static VehicleViews Across(VehicleViews views) => Read(Roster, Bytes(Roster, views));
    public static VehicleMotions Across(VehicleMotions motions) => Read(Motions, Bytes(Motions, motions));
    public static VehicleGauges Across(VehicleGauges gauges) => Read(Gauges, Bytes(Gauges, gauges));

    /// <summary>
    /// What a server publishes for its world's vehicles.
    /// </summary>
    public static IReadOnlyList<object> Published(SimWorld server) => [.. new[]
    {
        server.Vehicles.Publish(server.World), new VehicleMotionSource().Publish(server.World), new VehicleGaugeSource().Publish(server.World),
    }.OfType<object>()];

    /// <summary>
    /// The three extras of every vehicle of <paramref name="sim"/>, as a server would send them, whether it is one or not.
    /// </summary>
    public static (VehicleViews Views, VehicleMotions Motions, VehicleGauges Gauges) Of(SimWorld sim) =>
        (Assert.IsType<VehicleViews>(sim.Vehicles.Publish(sim.World)), new VehicleMotions(sim.Vehicles.Motions()), sim.Vehicles.Gauges());

    /// <summary>
    /// The engine's own path for a mod's extras: the types registered, encoded by their exact type, decoded by their key.
    /// </summary>
    public static ModSnapshotExtras Extras(IReadOnlyDictionary<string, VehicleDefinition>? definitions = null)
    {
        var extras = new ModSnapshotExtras();
        extras.Add(ModExtraType.Of("test", "roster", new RosterCodec(definitions ?? TestVehicles.All, TestVehicles.Components)));
        extras.Add(ModExtraType.Of("test", "motions", new MotionsCodec()));
        extras.Add(ModExtraType.Of("test", "gauges", new GaugesCodec()));
        return extras;
    }

    /// <summary>
    /// What a joined player's game has of the server's world.
    /// </summary>
    public static WorldSnapshot Joined(SimWorld server) => Across(server, Published(server), Extras());

    /// <summary>
    /// The same for a world of any kind (<see cref="Of"/>): what a joined player's game would have of it.
    /// </summary>
    public static WorldSnapshot Joined(SimWorld sim, IReadOnlyDictionary<string, VehicleDefinition> definitions)
    {
        var (views, motions, gauges) = Of(sim);
        return Across(sim, [views, motions, gauges], Extras(definitions));
    }

    static WorldSnapshot Across(SimWorld sim, IReadOnlyList<object> published, ModSnapshotExtras extras) =>
        new(sim.Tick, []) { Extras = extras.Decode(extras.Encode(published)) };
}
