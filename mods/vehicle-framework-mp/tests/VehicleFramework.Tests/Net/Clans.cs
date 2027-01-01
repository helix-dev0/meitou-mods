using System.Numerics;
using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Player;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// A server's world with two clans, each played by a seat of its own (seat 0 is the server's). The engine makes clans and seats itself only,
/// so they are made through its internals; the clans' faction ids, which come from the game's data, are made up.
/// </summary>
sealed class Clans : IDisposable
{
    public const int SeatA = 1, SeatB = 2;

    public SimWorld Sim { get; }
    public PlayerFaction A { get; }
    public PlayerFaction B { get; }

    public Clans(byte[]? save = null, IVehicleListener? listener = null, IReadOnlyDictionary<string, VehicleDefinition>? definitions = null,
        IEnumerable<ComponentDefinition>? components = null, bool production = false, bool combat = false, Meitou.Data.Gameplay.Combat.TurretCatalog? turrets = null,
        IEnumerable<ComponentDefinition>? records = null, Func<WorkshopAsk, string?>? workshop = null)
    {
        Sim = new SimWorld(listener is null ? null : [listener], definitions, server: new ServerScaling(), carrying: true, save: save,
            components: components, production: production, combat: combat, turrets: turrets, records: records, workshop: workshop);
        var players = Sim.World.Players;
        A = players.Factions[0];
        A.Index = 0;
        B = (PlayerFaction)Call(players, "AddFaction", [typeof(int)], 1);
        Assert.Equal(SeatA, ((PlayerSeat)Call(players, "AddSeat", [typeof(PlayerFaction)], A)).Id);
        Assert.Equal(SeatB, ((PlayerSeat)Call(players, "AddSeat", [typeof(PlayerFaction)], B)).Id);
        Shows(SeatA);
        Shows(SeatB);
        Ids(Sim.Vehicles);
    }

    public static void Ids(VehicleSystem vehicles)
    {
        vehicles.Owners.IdOf = index => $"clan-{index}";
        vehicles.Owners.IndexOf = id => int.Parse(id["clan-".Length..]);
    }

    static object Call(PlayerRoster players, string method, Type[] types, object argument) =>
        typeof(PlayerRoster).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic, types)!.Invoke(players, [argument])!;

    /// <summary>
    /// A second player of clan A: its seat's number.
    /// </summary>
    public int AddMate()
    {
        int id = ((PlayerSeat)Call(Sim.World.Players, "AddSeat", [typeof(PlayerFaction)], A)).Id;
        Shows(id);
        return id;
    }

    /// <summary>
    /// The game of the player at <paramref name="seat"/> shows the world: it has told the server where it looks, as a server's hub puts it on
    /// the seat.
    /// </summary>
    public void Shows(int seat) => Seat(seat).ViewPosition = Vector3.Zero;

    /// <summary>
    /// The player at <paramref name="seat"/> is gone, and back with a game that still loads: connected, and looking nowhere.
    /// </summary>
    public void Loading(int seat) => (Seat(seat).Away, Seat(seat).ViewPosition) = (false, null);

    /// <summary>
    /// Founds an outpost of <paramref name="clan"/> at <paramref name="at"/>: what keeps its vehicles safe while it is offline.
    /// </summary>
    public void Outpost(PlayerFaction clan, Vector3 at) => Sim.InTick(world => world.Buildings.AddTown(at, clan.Index));

    public CharacterId Add(PlayerFaction clan, float x, float z)
    {
        var id = Sim.AddCharacter(x, z, player: true);
        Cold(id).Faction = clan.Index;
        Cold(id).Medical = new MedicalState([]);   // the engine keeps a window open only for an opener with a body
        return id;
    }

    public CharacterCold Cold(CharacterId id)
    {
        Assert.True(Sim.World.Characters.TryResolveNext(id, out int slot));
        return Sim.World.Characters.Cold(slot)!;
    }

    public Vector3 At(CharacterId id)
    {
        Assert.True(Sim.World.Characters.TryResolveNext(id, out int slot));
        return Sim.World.Characters.Next[slot].Position;
    }

    public PlayerSeat Seat(int id) => Sim.World.Players.Seat(id)!;

    /// <summary>
    /// A hand cart, and clan A's character at its bar.
    /// </summary>
    public (Vehicle Cart, CharacterId Puller) Pulled()
    {
        var cart = Sim.Get(Sim.Spawn(TestVehicles.Puller));
        var puller = Add(A, 0, 30);
        Assert.True(Sim.Seat(cart.Id, puller, 0));
        Sim.RunSeconds(1);
        Heard(A);
        Heard(B);
        return (cart, puller);
    }

    /// <summary>
    /// Queues a command of the seat's, as one that came over its connection, and runs the tick that takes it.
    /// </summary>
    public void Give(int seat, Func<long, SimCommand> make)
    {
        Sim.Send(tick => make(tick) with { Seat = seat });
        Sim.Run(1);
    }

    /// <summary>
    /// What the clan was told since last asked.
    /// </summary>
    public IReadOnlyList<string> Heard(PlayerFaction clan) => Sim.World.TakeMessages(clan);

    public void Dispose() => Sim.Dispose();
}
