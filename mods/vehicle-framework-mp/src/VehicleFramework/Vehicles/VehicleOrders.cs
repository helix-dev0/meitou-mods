using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace VehicleFramework.Vehicles;

/// <summary>
/// The player's orders to riders and the walks to a vehicle. Each tick's commands pass here before the systems take them:
/// a move order to a driver is its vehicle's (<see cref="PlayerMoves"/>) and goes no further for it; any other order makes a rider get out first and then carry it out
/// (once it may get out, <see cref="VehicleExits"/>);
/// an order to open a vehicle's storage or ammo store opens it for one of them wherever it is (<see cref="OpenStore"/>);
/// a <see cref="BoardOrder"/> sends its characters walking to the vehicle, and each takes a free seat once it gets there; a
/// <see cref="BoardCrewsOrder"/> sends those whose jobs its seats are to them (<see cref="BoardCrew"/>); a
/// <see cref="LeaveVehicleOrder"/> only gets its riders out; an attack (or shoot-at) order to one who works a weapon station is its stations'
/// target and keeps it seated, and one to whoever drives is the whole crew's and never gets the driver out (decided with the user:
/// <see cref="Attack"/>); a <see cref="SeatBodyOrder"/> sends one who carries somebody to put it in a seat; a <see cref="PickUpVehicleOrder"/>
/// sends one to pack the vehicle into its item. An order to a passenger of a closed deck walks it on the deck or is dropped
/// (<see cref="VehicleDecks.Order"/>); a board order seats it at once.
/// </summary>
internal sealed class VehicleOrders(VehicleSystem vehicles)
{
    /// <summary>
    /// How near the body's side a walker must come to get in (units past the body's footprint circle).
    /// </summary>
    const float BoardReach = 12;
    /// <summary>
    /// How far beside the body a walker is sent to get in.
    /// </summary>
    const float WalkGap = 5;

    /// <summary>
    /// The <see cref="Boarding.Seat"/> of a walk that takes no seat: the walker picks the vehicle up (<see cref="VehiclePacking"/>).
    /// </summary>
    const int NoSeat = -1;

    /// <summary>
    /// A walk to a seat, or to pick the vehicle up (<see cref="NoSeat"/>); <paramref name="Puts"/>: the walker puts the one it carries in the seat and stays out; <paramref name="Giver"/>: on a
    /// server the player's seat that ordered it, else 0.
    /// </summary>
    readonly record struct Boarding(CharacterId Character, VehicleId Vehicle, int Seat, bool Puts = false, int Giver = 0);

    /// <summary>
    /// The characters on their way to a seat, in order of their orders.
    /// </summary>
    readonly List<Boarding> _boarding = [];

    /// <summary>
    /// The characters on their way to a seat (for the state hash).
    /// </summary>
    public int BoardingCount => _boarding.Count;

    /// <summary>
    /// The move orders on their way to the vehicles.
    /// </summary>
    public PlayerMoves Moves { get; } = new(vehicles);

    /// <summary>
    /// Drops the walk of <paramref name="character"/> to a vehicle, if it is on one.
    /// </summary>
    public void Abandon(CharacterId character) => _boarding.RemoveAll(b => b.Character == character);

    /// <summary>
    /// Whether somebody is on the way to a seat of <paramref name="vehicle"/>.
    /// </summary>
    public bool Boards(VehicleId vehicle) => _boarding.Exists(b => b.Vehicle == vehicle);

    /// <summary>
    /// The commands with the riders' orders taken out where the vehicle carries them (serial, with the table in its inputs phase): a driver's move
    /// goes to its vehicle, a stop stops it, a board order starts its walks; every other order to a rider gets it out of its seat first. An
    /// order naming nobody (the selection) is only looked into while no selection or squad command of its seat came before it in the batch.
    /// </summary>
    public IReadOnlyList<SimCommand> Take(World world, IReadOnlyList<SimCommand> commands)
    {
        List<SimCommand>? kept = null;
        List<int>? selecting = null;   // the seats that changed their selection so far
        for (int k = 0; k < commands.Count; k++)
        {
            var command = commands[k];
            if (command is SelectCommand or SquadCommand) (selecting ??= []).Add(command.Seat);
            var given = TakeOne(world, command, selecting?.Contains(command.Seat) == true, out bool changed);
            if (changed && kept is null) kept = [.. commands.Take(k)];
            if (given is not null) kept?.Add(given);
        }

        return kept ?? commands;
    }

    /// <summary>
    /// One command after the riders' share is taken (<paramref name="changed"/> when it differs): itself, the order without the drivers it moved,
    /// or null when nothing is left of it.
    /// </summary>
    SimCommand? TakeOne(World world, SimCommand command, bool selectionChanged, out bool changed)
    {
        changed = false;
        if (vehicles.Owners.Stops(world, command))
        {
            changed = true;
            // What is on the mouse goes back where it came from, under the refused command's number so the player's interface takes that.
            return command is Items.HeldCommand held ? new Items.ReturnHeld { Serial = held.Serial, Seat = held.Seat, Tick = held.Tick } : null;
        }

        if (command is BoardOrder board)
        {
            changed = true;
            StartBoarding(world, board, Recipients(world, board, board.Characters));
            return null;
        }

        if (command is BoardCrewsOrder crews)
        {
            changed = true;
            foreach (var id in crews.Vehicles.Distinct())
                if (vehicles.Find(id) is { } v) BoardCrew(world, crews, v);
            return null;
        }

        if (command is SeatJobOrder job)
        {
            changed = true;
            if (job.SeatIndex == SeatJobOrder.Each) GiveSeats(world, Recipients(world, job, job.Characters), job.Vehicle);
            else vehicles.SeatJobs.Give(world, Recipients(world, job, job.Characters), job.Vehicle, job.SeatIndex);
            return null;
        }

        if (command is SeatBodyOrder put)
        {
            changed = true;
            StartPutting(world, put, Recipients(world, put, put.Characters));
            return null;
        }

        if (command is PickUpVehicleOrder pick)
        {
            changed = true;
            StartPacking(world, pick, Recipients(world, pick, [pick.Character]));
            return null;
        }

        if (command is EngineerJobOrder engineer)
        {
            changed = true;
            foreach (var id in Recipients(world, engineer, engineer.Characters))
                if (world.Characters.TryResolveNext(id, out int slot) && world.Characters.Next[slot].Alive && world.Characters.Cold(slot) is { IsPlayer: true } cold)
                    Production.PermaJobs.Give(cold, TaskType.JobBuilder, Production.PermaJob.Untargeted(TaskType.JobBuilder));
            return null;
        }

        if (command is RepairVehicleOrder repair)
        {
            changed = true;
            vehicles.Repairs.Order(world, Recipients(world, repair, repair.Characters), repair.Vehicle);
            return null;
        }

        if (command is BreakInOrder breakIn)
        {
            changed = true;
            vehicles.BreakIns.Order(world, breakIn, Recipients(world, breakIn, breakIn.Characters), breakIn.Vehicle);
            return null;
        }

        if (command is RefuelVehicleOrder refuel)
        {
            changed = true;
            vehicles.Refuels.Order(world, Recipients(world, refuel, refuel.Characters), refuel);
            return null;
        }

        if (command is RefuelJobOrder refuelling)
        {
            changed = true;
            foreach (var id in Recipients(world, refuelling, refuelling.Characters))
                if (world.Characters.TryResolveNext(id, out int slot) && world.Characters.Next[slot].Alive && world.Characters.Cold(slot) is { IsPlayer: true } cold)
                    Production.PermaJobs.GiveOffered(cold, VehicleRefuels.Type, VehicleRefuels.Site);
            return null;
        }

        if (command is StopVehicle halted)
        {
            changed = true;
            if (vehicles.Find(halted.Vehicle) is not { } v) return null;

            bool ordered = Ordered(v);
            if (v.PlayerMove is { Direct: false }) Moves.Withdraw(v);
            if (!ordered) return null;

            Stop(world, v);
            if (v.Flight is { Airborne: true, Mode: FlightMode.Land } flight) flight.LandAsked = true;
            return null;
        }

        if (command is LeaveVehicleOrder leave)
        {
            changed = true;
            foreach (var id in Recipients(world, leave, leave.Characters)) Leave(world, id);
            return null;
        }

        if (command is UnstuckCommand unstuck)
        {
            // The engine can't move one a seat holds, though it says it did: out of the seat first.
            if (unstuck.Characters.Count > 0 || !selectionChanged)
                foreach (var id in Recipients(world, unstuck, unstuck.Characters)) vehicles.Unseat(world, id, LeaveReason.Order);
            return command;
        }

        var named = command is StopCommand stop ? stop.Characters : OrderGiver.Ordered(command);
        if (named is null || named.Count == 0 && selectionChanged) return command;

        var who = Recipients(world, command, named);
        if (command is Items.OpenContainerOrder open && VehicleReach.StoreOf(vehicles, open.Fixture) is { } store)
            return OpenStore(world, open, store, who, out changed);

        var driven = new List<CharacterId>();
        var moved = new List<Vehicle>();
        foreach (var id in who) Answer(world, command, id, who, driven, moved);
        if (command is MoveOrder move && moved.Count > 0)
        {
            // One of them at anchor keeps them all where they are (decided by the user): their drivers stay, the order goes nowhere.
            if (moved.Find(VehicleAnchors.Holding) is { } anchored) Refuse(world, anchored, AnchoredText(anchored));
            else
            {
                foreach (var v in moved) v.Orderer = Giver(world, move);
                Moves.Take(world, moved, move.Target);
            }
        }
        if (driven.Count == 0) return command;

        changed = true;
        var keep = who.Where(id => !driven.Contains(id)).ToArray();
        return keep.Length == 0 ? null : OrderGiver.With(command, keep);
    }

    /// <summary>
    /// The order to open a store of <paramref name="v"/>, from whatever distance: it opens for one of <paramref name="who"/>
    /// (<see cref="VehicleReach.Opener"/>) where it is, the others left alone. Null when it is done here, else the order for that one, which the
    /// engine carries out at once (<see cref="VehicleReach.ByOrder"/>).
    /// </summary>
    Items.OpenContainerOrder? OpenStore(World world, Items.OpenContainerOrder open, Vehicle v, IReadOnlyList<CharacterId> who, out bool changed)
    {
        changed = false;
        var opener = VehicleReach.Opener(world, v, who);
        if (opener.IsNone || world.Players.SeatOf(open) is not { } seat) return open;

        changed = true;
        if (!VehicleReach.ByOrder(world, v, opener))
        {
            VehicleReach.Open(seat, opener, open.Fixture);
            return null;
        }

        Answer(world, open, opener, [opener], [], []);
        return open with { Characters = [opener] };
    }

    /// <summary>
    /// The characters an order names, or the selection when it names nobody; on a server only those its seat may order, as the engine's own
    /// orders are held to (<see cref="World.Ordered"/>).
    /// </summary>
    static IReadOnlyList<CharacterId> Recipients(World world, SimCommand command, IReadOnlyList<CharacterId> named) =>
        world.Settings.Server is not null ? world.Ordered(command, named) : named.Count > 0 ? named : [.. world.Player.Selection];

    /// <summary>
    /// A leave order's rider gets out, or waits for its vehicle to slow down (<see cref="VehicleExits"/>).
    /// </summary>
    void Leave(World world, CharacterId id)
    {
        vehicles.Exits.Forget(id);
        var table = world.Characters;
        var riding = table.TryResolveNext(id, out int slot) ? table.Cold(slot)?.Riding : null;
        var v = riding is { } r ? vehicles.Find(r.Vehicle) : null;
        if (v is not null && table.Cold(slot) is { Medical.Incapacitated: true }) return;   // one who is down is carried out, not told

        // Out of one in the air at once, as told: the rider falls (and with nobody at its controls, so does the vehicle).
        // Not off a deck: its rider waits for the landing, as for any other order.
        if (v is { Aloft: true, Definition.Deck: null })
        {
            vehicles.Drop(world, v, riding!.Seat, slot, table.Cold(slot)!, LeaveReason.Order);
            return;
        }

        if (v is null || VehicleExits.MayLeave(world, v, riding!.Seat, ordered: true))
        {
            vehicles.Unseat(world, id, LeaveReason.Order);
            return;
        }

        if (vehicles.Exits.Hold(world, id, v, null)) Moves.Withdraw(v);
    }

    /// <summary>
    /// What an order means for one recipient: a walk to a seat and a held exit end; an attack may be the weapons'
    /// (<see cref="Attack"/>); a driver's stop goes to its vehicle and its move adds the
    /// vehicle to <paramref name="moved"/> (told together, <see cref="PlayerMoves.Take"/>), and a passenger
    /// whose driver the same order names stays seated (both added to <paramref name="driven"/>); a rider given anything else gets out, or, while
    /// its vehicle goes too fast, waits for it to slow down and then gets out and carries the order out (<see cref="VehicleExits"/>; also
    /// added).
    /// </summary>
    void Answer(World world, SimCommand command, CharacterId id, IReadOnlyList<CharacterId> who, List<CharacterId> driven, List<Vehicle> moved)
    {
        Abandon(id);
        vehicles.Exits.Forget(id);
        vehicles.Repairs.Forget(id);
        vehicles.Refuels.Forget(world, id);
        vehicles.BreakIns.Forget(world, id);
        if (!world.Characters.TryResolveNext(id, out int slot)) return;

        // On a closed deck: the order walks it there, or is dropped.
        if (world.Characters.Cold(slot) is { Deck: { } place } aboard && vehicles.Find(place.Vehicle) is { } deck)
        {
            if (VehicleDecks.Order(world, deck, slot, aboard, place, command, who)) driven.Add(id);
            return;
        }

        if (world.Characters.Cold(slot)?.Riding is not { } seat) return;
        if (vehicles.Find(seat.Vehicle) is not { } v) return;

        // One who is down in its seat does nothing with an order, and stays.
        if (world.Characters.Cold(slot) is { Medical.Incapacitated: true })
        {
            driven.Add(id);
            return;
        }

        // Its own vehicle's inventory or ammo store is opened from the seat: the order goes on, the rider stays.
        if (command is Items.OpenContainerOrder open && (VehicleInventories.Owner(open.Fixture) == v.Id || VehicleAmmo.Owner(open.Fixture) == v.Id)) return;

        bool drives = v.Steers(seat.Seat);
        // The engine's rest order to the characters of a clan's last player as it leaves: a passenger stays aboard.
        if (!drives && command is Meitou.Simulation.FirstAid.RestOrder && world.Players.SeatOf(command) is { Away: true })
        {
            driven.Add(id);
            return;
        }

        if (Attacked(command) is { } target && Attack(world, v, seat.Seat, target, who))
        {
            driven.Add(id);
            return;
        }

        if (command is StopCommand) TakeBack(world, v, seat.Seat);

        bool steering = command is MoveOrder or StopCommand;
        bool led = steering && who.Any(v.DrivenBy);   // one who drives it is told the same: the others stay as they are
        // It goes nowhere, and its driver keeps the seat.
        if (drives && command is MoveOrder && (VehicleSupport.Refusal(world, v.Definition) ?? Refusal(v)) is { } why) Refuse(world, v, why);
        else if (drives && command is MoveOrder onto && VehicleDeckRoutes.OwnDeck(v, onto.Target) && v.PlayerMove is not { Direct: true })
        {
            // A point on its own deck is where the order sends the others (its riders and cars on their way aboard, one selection): it stays.
            // Steered by a held button it is steered on: that point stops it.
        }
        else if (drives && command is MoveOrder)
        {
            if (!moved.Contains(v)) moved.Add(v);   // several of a team told at once
        }
        else if (drives && command is StopCommand) Stop(world, v);
        else if (!VehicleExits.MayLeave(world, v, seat.Seat, ordered: true) && !led)
        {
            if (vehicles.Exits.Hold(world, id, v, OrderGiver.With(command, [id]))) Moves.Withdraw(v);
        }
        else if (!led)
        {
            VehicleRiders.Leave(world, v, seat.Seat, slot, LeaveReason.Order);
            return;
        }

        driven.Add(id);
    }

    /// <summary>
    /// The player's attack on <paramref name="target"/>, to the rider of <paramref name="seat"/>. To whoever drives it is the vehicle's: all its
    /// gunners take the target, and the driver stays with the vehicle as it was, also when nobody aboard can shoot (the player is told, once for
    /// all of <paramref name="who"/> that drive it). To a gunner it is that one's stations'. False: it is neither's, and goes on as any other order.
    /// </summary>
    bool Attack(World world, Vehicle v, int seat, CharacterId target, IReadOnlyList<CharacterId> who)
    {
        if (!v.Steers(seat)) return VehicleWeapons.Order(world, v, seat, target);

        if (!VehicleWeapons.Order(world, v, target) && who.First(v.DrivenBy) == v.Riders[seat])
            vehicles.Owners.Tell(world, v, Texts.Tr("{1} can't attack: nobody aboard works an armed weapon.", v.Definition.Text(v.Definition.Name)));
        return true;
    }

    /// <summary>
    /// A stop takes back what an attack order to the same rider set (<see cref="Attack"/>).
    /// </summary>
    static void TakeBack(World world, Vehicle v, int seat)
    {
        if (v.Steers(seat)) VehicleWeapons.Order(world, v, CharacterId.None);
        else VehicleWeapons.Order(world, v, seat, CharacterId.None);
    }

    /// <summary>
    /// Why <paramref name="v"/> takes no move order now, as the player is told (null: it takes one).
    /// </summary>
    internal static string? Refusal(Vehicle v)
    {
        var d = v.Definition;
        return !d.Operable ? Texts.Tr("{1} can't move without: {2}.", d.Text(d.Name), string.Join(", ", d.Missing.Select(s => d.Text(s.Name.Length > 0 ? s.Name : s.Id))))
            : d.Powerless ? VehicleSystem.PowerlessText(d)
            : v is { Broken: true, Aloft: false } ? Texts.Tr("{1} is broken and needs repair.", d.Text(d.Name))
            : v.Dry ? VehicleSystem.DryText(d, FuelTanks.Of(v).Any(t => FuelTanks.Litres(v, t) > 0))
            : VehicleSystem.Unharnessed(v) ? VehicleSystem.UnharnessedText(d)
            : null;
    }

    internal static string AnchoredText(Vehicle v) => Texts.Tr("{1} lies at anchor: weigh the anchor first.", v.Definition.Text(v.Definition.Name));

    /// <summary>
    /// Tells the player why <paramref name="v"/> takes no move order: once for all those of a button held down.
    /// </summary>
    void Refuse(World world, Vehicle v, string why)
    {
        if (v.Route.SinceOrder >= VehicleRoute.SteerGap) vehicles.Owners.Tell(world, v, why);
        v.Route.SinceOrder = 0;
    }

    /// <summary>
    /// The player's stop: <paramref name="v"/>'s order ends where it is (<see cref="VehicleRoute.Halt"/>; <see cref="VehicleColumns"/> stops its
    /// column with it).
    /// </summary>
    void Stop(World world, Vehicle v)
    {
        Moves.Withdraw(v);
        v.Claim?.End(ClaimEnd.Ordered);
        v.Route.Halt(v);
        vehicles.Combat.Ordered(world, v);
    }

    /// <summary>
    /// Whether the player's stop would end something: a mod has <paramref name="v"/> (<see cref="VehicleClaim"/>), or a move order takes it
    /// somewhere now (planned, waiting for its turn, on any of its stages): not under direct control, nor while the combat AI drives it, nor yet
    /// by one just given (<see cref="PlayerMoves"/>).
    /// </summary>
    public static bool Ordered(Vehicle v) => v.Claim is not null || VehicleConvoys.UnderWay(v) && !v.Route.Steering && !VehicleCombat.Drives(v);

    /// <summary>
    /// The character the player's order attacks or shoots at (null: it is no such order). A fight the game starts for its character is left to
    /// the rules for any order: it always names its source or its cause, which the player's Attack All, not marked as picked either, does not.
    /// </summary>
    static CharacterId? Attacked(SimCommand command) => command switch
    {
        Combat.AttackOrder attack when attack.Picked || attack is { Source: null, Cause: null } => attack.Target,
        Combat.ShootAtOrder shoot => shoot.Target,
        _ => null,
    };

    /// <summary>
    /// Sends each character that can sit walking to a free seat of the vehicle, in the seats' order, the first to <paramref name="wanted"/> when it
    /// is free (-1: the first free one); one already in the vehicle moves to <paramref name="wanted"/> at once (it stays where it is without one);
    /// one in another vehicle gets out first; those beyond the seats stay. Nobody boards a broken or overturned vehicle (the player is told).
    /// </summary>
    void StartBoarding(World world, BoardOrder order, IReadOnlyList<CharacterId> who)
    {
        int wanted = order.SeatIndex;
        if (vehicles.Find(order.Vehicle) is not { } v) return;
        if (Barred(v) is { } why)
        {
            world.Post(order, why);
            return;
        }

        var table = world.Characters;
        foreach (var id in who)
        {
            if (!table.TryResolveNext(id, out int slot) || table.Cold(slot) is not { } cold) continue;

            if (Unfit(world, v, wanted, slot) is { } refused)
            {
                world.Post(order, refused);
                wanted = -1;
                continue;
            }

            // Who takes another's goes to a driving seat of it: there is no other way to take one.
            bool foreign = !vehicles.Owners.MayUse(world, v, cold.Faction);
            int asked = wanted >= 0 && wanted < v.Riders.Length && Free(v, wanted, id) && VehicleRiders.Boards(v, wanted, cold)
                && (!foreign || v.Definition.Drives(wanted)) ? wanted : -1;
            wanted = -1;   // only the first character's choice
            if (cold.Riding is { } riding && riding.Vehicle == v.Id)
            {
                if (asked >= 0) VehicleRiders.Switch(world, v, asked, slot);
                continue;
            }

            if (cold.Riding is { } other && vehicles.Find(other.Vehicle) is { } old) VehicleRiders.Leave(world, old, other.Seat, slot, LeaveReason.Reseat);
            if (Reaches(world, v, slot) && (asked >= 0 ? asked : FreeSeat(world, v, slot, driving: foreign)) is >= 0 and var seat)
                Send(world, v, seat, slot, Giver(world, order));
        }
    }

    /// <summary>
    /// Why the character in <paramref name="slot"/> is not sent aboard for the shafts' sake, as the giver is told (null: they do not keep it
    /// off): one asked into them that they do not take (<see cref="Draught.Refusal"/>) is not seated elsewhere instead, and an animal
    /// with no other seat to go to learns why a free place in them is not its own.
    /// </summary>
    string? Unfit(World world, Vehicle v, int wanted, int slot)
    {
        if (!v.Definition.AnimalDrawn) return null;

        var cold = world.Characters.Cold(slot)!;
        var id = world.Characters.IdOf(slot);
        int shafts = wanted >= 0 && wanted < v.Riders.Length && v.Definition.DraughtSeat(wanted) ? wanted
            : wanted < 0 && VehicleRiders.Animal(cold) && cold.Riding?.Vehicle != v.Id && FreeSeat(world, v, slot) < 0
                ? Enumerable.Range(0, v.Riders.Length).FirstOrDefault(s => v.Definition.DraughtSeat(s) && Free(v, s, id), -1)
                : -1;
        return shafts >= 0 ? Draught.Refusal(v.Definition, cold) : null;
    }

    /// <summary>
    /// Sends everybody on foot who has a seat of <paramref name="v"/> as a job to it, from any distance and whether their Jobs switch is on or off:
    /// it is an order, no job run by the game's chooser (<see cref="VehicleSeatJobs"/>). One whose seat somebody else has goes to the first free one that
    /// is nobody's job, one in another vehicle stays there. One aboard moves over to its own seat if that is free, unless its driving is wanted
    /// (<see cref="VehicleExits.Committed"/>). Nobody boards a broken or overturned vehicle (the player is told). On a server only those of the
    /// crew the giver may order go, to a vehicle it may use.
    /// </summary>
    void BoardCrew(World world, BoardCrewsOrder order, Vehicle v)
    {
        var table = world.Characters;
        int[] crew = VehicleSeatJobs.Crew(world, v);
        bool[] told = Told(world, order, v, crew);
        int[] afoot = [.. Enumerable.Range(0, crew.Length).Where(s => told[s] && Reaches(world, v, crew[s]))];
        if (Barred(v) is { } why)
        {
            if (afoot.Length > 0) world.Post(order, why);
            return;
        }

        // None of them holds another's seat by the walk it was on.
        foreach (int seat in afoot) _boarding.RemoveAll(b => b.Character == table.IdOf(crew[seat]));
        for (int seat = 0; seat < crew.Length; seat++)
            if (told[seat]) MoveOver(world, v, seat, crew[seat]);
        foreach (int seat in afoot)
            if ((Free(v, seat, CharacterId.None) ? seat : FreeSeat(world, v, crew[seat], crew)) is >= 0 and var to)
                Send(world, v, to, crew[seat], Giver(world, order));
    }

    /// <summary>
    /// Which of the <paramref name="crew"/> (<see cref="VehicleSeatJobs.Crew"/>) <paramref name="order"/> is to, by seat: every holder; on a
    /// server those its seat may order, and none of a vehicle it may not use (whose giver is told when some of them are its own).
    /// </summary>
    bool[] Told(World world, BoardCrewsOrder order, Vehicle v, int[] crew)
    {
        var told = Array.ConvertAll(crew, slot => slot >= 0);
        if (world.Settings.Server is null) return told;

        var table = world.Characters;
        CharacterId[] holders = [.. crew.Where(slot => slot >= 0).Select(table.IdOf)];
        // Naming nobody would stand for the selection.
        IReadOnlyList<CharacterId> own = holders.Length == 0 ? [] : world.Ordered(order, holders);
        bool stopped = own.Count > 0 && vehicles.Owners.Stops(world, order, v);
        for (int seat = 0; seat < crew.Length; seat++)
            told[seat] = told[seat] && !stopped && own.Contains(table.IdOf(crew[seat]))
                && vehicles.Owners.MayUse(world, v, table.Cold(crew[seat])!.Faction);
        return told;
    }

    /// <summary>
    /// The character in <paramref name="slot"/>, if it sits in <paramref name="v"/>, stays aboard (a held exit ends) and moves over to its own
    /// <paramref name="seat"/> (<see cref="BoardCrew"/>); one who is down stays where it is.
    /// </summary>
    void MoveOver(World world, Vehicle v, int seat, int slot)
    {
        if (world.Characters.Cold(slot) is not { Riding: { } riding, Medical: not { Incapacitated: true } } || riding.Vehicle != v.Id) return;

        vehicles.Exits.Forget(world.Characters.IdOf(slot));
        bool drives = v.Steers(riding.Seat) && VehicleExits.Committed(world, v);
        if (!drives && Free(v, seat, CharacterId.None)) VehicleRiders.Switch(world, v, seat, slot);
    }

    /// <summary>
    /// Gives each of <paramref name="who"/> a seat of <paramref name="vehicle"/> as a job (<see cref="SeatJobOrder.Each"/>).
    /// </summary>
    void GiveSeats(World world, IReadOnlyList<CharacterId> who, VehicleId vehicle)
    {
        if (vehicles.Find(vehicle) is not { Destroyed: false } v) return;

        foreach (var id in who)
            if (world.Characters.TryResolveNext(id, out int slot) && SeatFor(world, v, slot) is >= 0 and var seat)
                vehicles.SeatJobs.Give(world, [id], vehicle, seat);
    }

    /// <summary>
    /// The seat of <paramref name="v"/> the character in <paramref name="slot"/> gets as a job when none is asked for: the one it has, else the one
    /// it sits in or walks to, else the first free one; none that is somebody else's job (-1: no seat).
    /// </summary>
    int SeatFor(World world, Vehicle v, int slot)
    {
        int[] crew = VehicleSeatJobs.Crew(world, v);
        int held = Array.IndexOf(crew, slot);
        if (held >= 0) return held;

        var id = world.Characters.IdOf(slot);
        int own = Array.IndexOf(v.Riders, id);
        int walk = _boarding.FindIndex(b => b.Character == id && b.Vehicle == v.Id && !b.Puts);
        if (own < 0 && walk >= 0) own = _boarding[walk].Seat;
        return own >= 0 && crew[own] < 0 ? own : FreeSeat(world, v, slot, crew);
    }

    /// <summary>
    /// Why nobody can board <paramref name="v"/> now, as the player is told (null: they can, <see cref="VehicleRiders.Usable"/>).
    /// </summary>
    static string? Barred(Vehicle v) =>
        VehicleRiders.Usable(v) ? null
        : v.Broken ? Texts.Tr("{1} can't be boarded until it is repaired.", v.Definition.Text(v.Definition.Name))
        : Texts.Tr("{1} can't be boarded while it lies overturned.", v.Definition.Text(v.Definition.Name));

    /// <summary>
    /// Whether the character in <paramref name="slot"/> can set out for a seat of <paramref name="v"/>: free, on its feet, in no seat, and not on another
    /// vehicle's deck, unless <paramref name="v"/> is parked there (it walks to it over that deck).
    /// </summary>
    bool Reaches(World world, Vehicle v, int slot) =>
        VehicleRiders.CanSit(world, slot) && (OtherDeck(v, world.Characters.Cold(slot)!) is not { } deck || v.Carrier?.Vehicle == deck.Id);

    /// <summary>
    /// The vehicle on whose closed deck <paramref name="cold"/> stands (null: on none, or on <paramref name="v"/>'s own).
    /// </summary>
    Vehicle? OtherDeck(Vehicle v, CharacterCold cold) => cold.Deck is { } place && place.Vehicle != v.Id ? vehicles.Find(place.Vehicle) : null;

    /// <summary>
    /// The character in <paramref name="slot"/> sets out for <paramref name="seat"/> of <paramref name="v"/>; a passenger of its deck sits down at
    /// once (its seats are on the deck).
    /// </summary>
    void Send(World world, Vehicle v, int seat, int slot, int giver)
    {
        var id = world.Characters.IdOf(slot);
        vehicles.BreakIns.Forget(world, id);
        var cold = world.Characters.Cold(slot)!;
        var deck = OtherDeck(v, cold);
        if (cold.Deck is not null && deck is null)
        {
            VehicleDecks.Leave(world, v, slot, id);
            VehicleRiders.Seat(world, v, seat, slot);
            return;
        }

        _boarding.RemoveAll(b => b.Character == id);
        _boarding.Add(new Boarding(id, v.Id, seat, Giver: giver));
        if (deck is not null) VehicleDecks.WalkTo(world, deck, slot, cold, cold.Deck!, WalkPoint(v, seat));
        else world.GiveOrder(id, TaskType.MoveCusOrdered, point: WalkPoint(v, seat));
    }

    /// <summary>
    /// The first seat, in the seats' order, that is free for the character in <paramref name="slot"/> and takes it, and with <paramref name="crew"/>
    /// (<see cref="VehicleSeatJobs.Crew"/>) is nobody's job (-1: none).
    /// </summary>
    int FreeSeat(World world, Vehicle v, int slot, int[]? crew = null, bool driving = false)
    {
        var id = world.Characters.IdOf(slot);
        var cold = world.Characters.Cold(slot)!;
        for (int s = 0; s < v.Riders.Length; s++)
            if (Free(v, s, id) && VehicleRiders.Boards(v, s, cold) && (crew is null || crew[s] < 0) && (!driving || v.Definition.Drives(s))) return s;

        return -1;
    }

    /// <summary>
    /// Sends the one of <paramref name="who"/>, a person on its feet, to the vehicle to pick it up; one who rides another gets out first. When it
    /// can't be picked up as it is, its player is told at once and nobody moves.
    /// </summary>
    void StartPacking(World world, PickUpVehicleOrder order, IReadOnlyList<CharacterId> who)
    {
        var table = world.Characters;
        if (who.Count == 0 || vehicles.Find(order.Vehicle) is not { } v || VehiclePacking.Item(v) is null) return;

        var id = who[0];
        if (!table.TryResolveNext(id, out int slot) || table.Cold(slot) is not { IsPlayer: true } cold || !VehicleRiders.Acts(cold)) return;

        if (VehiclePacking.Refusal(world, vehicles, v) is { } why)
        {
            world.Post(order, why);
            return;
        }

        bool near = Near(table.Next[slot].Position, v);
        if (cold.Deck is not null && !near) return;
        if (cold.Riding is { } other && vehicles.Find(other.Vehicle) is { } old) VehicleRiders.Leave(world, old, other.Seat, slot, LeaveReason.Reseat);
        if (!VehicleRiders.CanSit(world, slot)) return;

        _boarding.RemoveAll(b => b.Character == id);
        vehicles.Exits.Forget(id);
        vehicles.Repairs.Forget(id);
        vehicles.Refuels.Forget(world, id);
        vehicles.BreakIns.Forget(world, id);
        _boarding.Add(new Boarding(id, v.Id, NoSeat, Giver: Giver(world, order)));
        if (!near) world.GiveOrder(id, TaskType.MoveCusOrdered, point: Beside(v, 1, 0));
    }

    /// <summary>
    /// The first of <paramref name="who"/> that carries somebody <paramref name="seat"/> takes walks to the vehicle with it, to put it there
    /// (at once when it stands at the vehicle). Nobody is put in a broken or overturned vehicle, nor in a walking seat.
    /// </summary>
    void StartPutting(World world, SeatBodyOrder order, IReadOnlyList<CharacterId> who)
    {
        int seat = order.SeatIndex;
        if (vehicles.Find(order.Vehicle) is not { } v || !VehicleRiders.Usable(v) || seat < 0 || seat >= v.Riders.Length || !Free(v, seat, CharacterId.None)) return;
        if (v.Definition.Seats[seat].Walks) return;

        var table = world.Characters;
        foreach (var id in who)
        {
            if (!table.TryResolveNext(id, out int slot) || Carried(world, v, seat, slot) < 0) continue;

            _boarding.RemoveAll(b => b.Character == id);
            vehicles.BreakIns.Forget(world, id);
            _boarding.Add(new Boarding(id, v.Id, seat, Puts: true, Giver: Giver(world, order)));
            if (!Near(table.Next[slot].Position, v)) world.GiveOrder(id, TaskType.MoveCusOrdered, point: WalkPoint(v, seat));
            return;
        }
    }

    /// <summary>
    /// The slot of the one the character in <paramref name="slot"/> carries, when it can put it in <paramref name="seat"/> of
    /// <paramref name="v"/> (-1: it is down itself, carries nobody, or nobody the seat takes).
    /// </summary>
    static int Carried(World world, Vehicle v, int seat, int slot)
    {
        var table = world.Characters;
        if (!table.Next[slot].Alive || table.Cold(slot) is not { Riding: null, Carrying.IsNone: false, Medical: not { Incapacitated: true } } cold) return -1;
        if (!table.TryResolveNext(cold.Carrying, out int body) || !VehicleRiders.CanBePut(world, body)) return -1;

        return VehicleRiders.Takes(v, seat, table.Cold(body)!) ? body : -1;
    }

    /// <summary>
    /// Whether nobody sits in <paramref name="seat"/> nor walks to it, <paramref name="who"/> aside: told to board twice, one keeps the seat it is on its way to.
    /// </summary>
    bool Free(Vehicle v, int seat, CharacterId who) =>
        v.Riders[seat].IsNone && !_boarding.Exists(b => b.Vehicle == v.Id && b.Seat == seat && b.Character != who);

    /// <summary>
    /// The point beside the body a walker to <paramref name="seat"/> is sent to (the seat's side).
    /// </summary>
    static Vector3 WalkPoint(Vehicle v, int seat)
    {
        var place = v.Definition.Seats[seat];
        if (place.Walks) return v.Position + Vector3.Transform(place.Position, v.Rotation);   // where it stands

        return Beside(v, place.Side, place.Position.Z);
    }

    /// <summary>
    /// The point beside the body's <paramref name="side"/> (-1 right, 1 left), <paramref name="along"/> it.
    /// </summary>
    static Vector3 Beside(Vehicle v, float side, float along)
    {
        var local = new Vector3(side * (v.Definition.Size.X / 2 + WalkGap), 0, along);
        // One that lies fallen: beside where it will stand.
        var turn = v.Down ? Quaternion.CreateFromAxisAngle(Vector3.UnitY, VehicleRecovery.Heading(v.Rotation)) : v.Rotation;
        return v.Position + Vector3.Transform(local, turn);
    }

    /// <summary>
    /// The move orders that wait (<see cref="PlayerMoves"/>) and the walks to a vehicle, each tick (serial): a walker that got near enough sits or
    /// picks it up; one that stopped walking elsewhere, can no longer do so, or whose vehicle or seat went, gives up.
    /// </summary>
    public void Step(World world)
    {
        Moves.Step(world);
        var table = world.Characters;
        for (int k = _boarding.Count - 1; k >= 0; k--)
        {
            var b = _boarding[k];
            bool found = table.TryResolveNext(b.Character, out int slot);
            bool packs = b.Seat == NoSeat;
            if (!found || vehicles.Find(b.Vehicle) is not { Packed: false } v
                || !packs && (!VehicleRiders.Usable(v) || b.Seat >= v.Riders.Length || !v.Riders[b.Seat].IsNone)
                || !(b.Puts ? Carried(world, v, b.Seat, slot) >= 0 : VehicleRiders.CanSit(world, slot)))
            {
                _boarding.RemoveAt(k);
                continue;
            }

            var cold = table.Cold(slot)!;
            if (!StillMay(world, b, v, cold))
            {
                _boarding.RemoveAt(k);
                continue;
            }

            var at = table.Next[slot].Position;
            if (packs ? Near(at, v) : InReach(at, v, b.Seat))
            {
                if (packs) VehiclePacking.PickUp(world, vehicles, v, slot, cold);
                else if (b.Puts) Put(world, v, b.Seat, slot);
                else Sit(world, v, b.Seat, slot, cold);
            }
            else if (cold.Running is { Row: TaskType.MoveCusOrdered } || cold.Deck is { Goal: not null }) continue;

            _boarding.RemoveAt(k);
        }
    }

    static int Giver(World world, SimCommand order) => world.Settings.Server is null ? 0 : order.Seat;

    /// <summary>
    /// On a server a walk is checked again each tick, up to its end: the vehicle may have become another clan's, and the walker another's to
    /// order.
    /// </summary>
    bool StillMay(World world, Boarding b, Vehicle v, CharacterCold cold)
    {
        if (world.Settings.Server is null) return true;

        // A walk to another's driving seat goes on while sitting there would take it.
        if (!vehicles.Owners.MayUse(world, v, cold.Faction))
        {
            bool takes = !b.Puts && b.Seat != NoSeat && v.Definition.Drives(b.Seat);
            var standing = vehicles.Owners.StandingOf(world, v, cold.Faction);
            if (!takes || standing != Standing.Unguarded || VehicleOwners.Locked(v) || !VehicleSupport.OnServer(v.Definition))
            {
                if (world.Players.Of(cold.Faction) is { } clan) world.Post(clan, VehicleOwners.KeptText(v, takes ? standing : Standing.Own));
                return false;
            }
        }

        return b.Giver == 0
            || world.Ordered(new LeaveVehicleOrder([b.Character]) { Seat = b.Giver, Tick = world.Tick }, [b.Character]).Contains(b.Character);
    }

    /// <summary>
    /// The walker in <paramref name="slot"/> takes <paramref name="seat"/> of <paramref name="v"/>; one that walked over the deck the vehicle
    /// is parked on leaves that deck.
    /// </summary>
    void Sit(World world, Vehicle v, int seat, int slot, CharacterCold cold)
    {
        if (cold.Deck is { } place && vehicles.Find(place.Vehicle) is { } deck) VehicleDecks.Leave(world, deck, slot, world.Characters.IdOf(slot));
        VehicleRiders.Seat(world, v, seat, slot);
    }

    /// <summary>
    /// The character in <paramref name="slot"/> lets go of the one it carries, who is put in <paramref name="seat"/> of <paramref name="v"/>;
    /// the carrier stops where it stands.
    /// </summary>
    static void Put(World world, Vehicle v, int seat, int slot)
    {
        int body = Carried(world, v, seat, slot);
        if (body < 0 || world.SystemOf<Meitou.Simulation.Carrying.CarrySystem>() is not { } carry || !carry.LetGo(world, slot)) return;

        Ai.TaskStart.Stand(world.Characters, slot);
        VehicleRiders.Seat(world, v, seat, body);
    }

    /// <summary>
    /// Whether a point is within reach of getting into the vehicle (X and Z, past its footprint circle by <see cref="BoardReach"/>).
    /// </summary>
    static bool Near(Vector3 at, Vehicle v) =>
        Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(v.Position.X, v.Position.Z)) < v.Definition.Radius + BoardReach;

    /// <summary>
    /// Whether a point is within reach of <paramref name="seat"/>: of the vehicle, or of the point a walker to the seat is sent to, which a walk
    /// ends up to the engine's arrival distance short of. That can be out of reach of the body, as ahead of a cart's bar.
    /// </summary>
    internal static bool InReach(Vector3 at, Vehicle v, int seat)
    {
        if (Near(at, v)) return true;

        var place = WalkPoint(v, seat);
        return Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(place.X, place.Z)) < BoardReach;
    }

    public void Forget(VehicleId vehicle)
    {
        _boarding.RemoveAll(b => b.Vehicle == vehicle);
        Moves.Forget(vehicle);
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_boarding.Count);
        foreach (var b in _boarding)
        {
            hasher.Add(b.Character);
            hasher.Add(b.Vehicle.Value);
            hasher.Add(b.Seat);
            hasher.Add(b.Puts);
            if (b.Giver != 0) hasher.Add(b.Giver);
        }

        Moves.Hash(ref hasher);
    }
}
