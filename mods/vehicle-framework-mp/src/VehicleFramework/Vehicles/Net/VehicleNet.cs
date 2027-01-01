using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace VehicleFramework.Vehicles;

/// <summary>
/// What of the framework crosses between a server and a joined player's game: the three snapshot extras, and the orders a player gives. No other
/// command of the framework's is registered, so none that spawns, removes, places, harms or cheats can arrive from another machine.
/// </summary>
static class VehicleNet
{
    /// <summary>
    /// One command type that crosses, its name on the wire and what a server takes of it at all.
    /// </summary>
    internal abstract record Crossing(Type Type)
    {
        internal abstract void Register(ModContext mod);
        internal abstract ModCommandType Entry(string mod);
    }

    sealed record Crossing<T>(string Name, ICommandCodec<T> Codec, Func<T, bool> Shaped) : Crossing(typeof(T)) where T : SimCommand
    {
        internal override void Register(ModContext mod) => mod.RegisterCommand(Name, Codec, Allow);
        internal override ModCommandType Entry(string mod) => ModCommandType.Of(mod, Name, Codec, Allow);
        bool Allow(World world, T command) => Shaped(command);
    }

    internal static IReadOnlyList<Crossing> Commands { get; } =
    [
        new Crossing<BoardOrder>("board", CommandCodecs.Board, o => o.Vehicle.Value > 0 && o.Characters.Count > 0),
        new Crossing<SeatBodyOrder>("put", CommandCodecs.Put, o => o.Vehicle.Value > 0 && o.Characters.Count > 0),
        new Crossing<LeaveVehicleOrder>("leave", CommandCodecs.Leave, o => o.Characters.Count > 0),
        new Crossing<RepairVehicleOrder>("repair", CommandCodecs.Repair, o => o.Vehicle.Value > 0 && o.Characters.Count > 0),
        new Crossing<RecoverVehicle>("recover", CommandCodecs.Recover, o => o.Vehicle.Value > 0),
        new Crossing<PickUpVehicleOrder>("pickup", CommandCodecs.PickUp, o => o.Vehicle.Value > 0),
        new Crossing<BreakInOrder>("breakin", CommandCodecs.BreakIn, o => o.Vehicle.Value > 0 && o.Characters.Count > 0),
        new Crossing<RefuelVehicleOrder>("refuel", CommandCodecs.Refuel, o => o.Vehicle.Value > 0 && o.Characters.Count > 0),
        new Crossing<RefuelJobOrder>("refueljob", CommandCodecs.RefuelJob, o => o.Characters.Count > 0),
        new Crossing<EngineerJobOrder>("engineerjob", CommandCodecs.EngineerJob, o => o.Characters.Count > 0),
        new Crossing<SeatJobOrder>("seatjob", CommandCodecs.SeatJob,
            o => o.Vehicle.Value > 0 && o.Characters.Count > 0 && o.SeatIndex >= SeatJobOrder.Each && o.SeatIndex < Wire.MostSeats),
        new Crossing<BoardCrewsOrder>("crews", CommandCodecs.Crews, o => o.Vehicles.Count is > 0 and <= CommandCodecs.MostCrews),
        new Crossing<StopVehicle>("stop", CommandCodecs.Stop, o => o.Vehicle.Value > 0),
        new Crossing<VehicleLightsOrder>("lights", CommandCodecs.Lights, o => o.Vehicle.Value > 0),
        new Crossing<SetFuelTap>("tap", CommandCodecs.Tap, o => o.Vehicle.Value > 0 && Wire.Crosses(o.Slot) && Enum.IsDefined(o.Switch)),
        new Crossing<SetWeaponSwitch>("weapon", CommandCodecs.Weapon,
            o => o.Vehicle.Value > 0 && Wire.Crosses(o.Station) && (uint)o.Weapon < Wire.MostWeapons && Enum.IsDefined(o.Switch)),
        new Crossing<SetSpeedLimit>("speed", CommandCodecs.Speed, o => o.Vehicle.Value > 0 && Enum.IsDefined(o.Limit)),
        new Crossing<SetCombatStance>("stance", CommandCodecs.Stance, o => o.Vehicle.Value > 0 && Enum.IsDefined(o.Stance)),
    ];

    /// <summary>
    /// Whether a joined player's game can send a command of <paramref name="type"/> of the framework's.
    /// </summary>
    internal static bool Crosses(Type type) => Commands.Any(c => c.Type == type);

    /// <summary>
    /// <paramref name="components"/> is read as the roster is: one a mod registers later counts too.
    /// </summary>
    internal static void Register(ModContext mod, IReadOnlyDictionary<string, VehicleDefinition> definitions,
        IReadOnlyDictionary<string, ComponentDefinition> components)
    {
        mod.RegisterSnapshotExtra("roster", new RosterCodec(definitions, components));
        mod.RegisterSnapshotExtra("motions", new MotionsCodec());
        mod.RegisterSnapshotExtra("gauges", new GaugesCodec());
        foreach (var command in Commands) command.Register(mod);
    }
}
