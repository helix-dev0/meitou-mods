using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;

namespace VehicleFramework.Vehicles;

/// <summary>
/// What a server's players set about theft (<see cref="Display.PlayerSettings"/>): whether another faction can take a vehicle at all, how
/// near its own must stand to guard it (units), the game hours a player clan holds a stolen one, its owners playing, until it is its own, and
/// how many of those hours each part taken out of it before then costs.
/// </summary>
readonly record struct TheftRules(bool Stealing, float GuardRadius, float TitleHours, float PartHours = 24)
{
    internal static readonly TheftRules Default = new(true, 500, 240);
}

/// <summary>
/// What a vehicle is to a faction (<see cref="VehicleOwners.StandingOf"/>): nobody's, its own, or another's that it can take now, that
/// somebody guards, that stands safe in its offline clan's outpost, or that theft being off leaves to its own.
/// </summary>
enum Standing
{
    Free,
    Own,
    Unguarded,
    Guarded,
    Safe,
    TheftOff,
}

/// <summary>
/// Whose each vehicle is on a server, and what that lets a seat and a character do with it. A vehicle nobody owns is anybody's; a player's
/// character that takes a driving seat makes it its clan's. Everything that asks "may use" asks for the controller: the holder of a stolen
/// vehicle, else its owner. Theft never changes the owner until a player clan has held the vehicle long enough. Outside a server nothing is
/// claimed, nothing is refused and nothing stolen.
/// </summary>
sealed class VehicleOwners(VehicleSystem vehicles)
{
    /// <summary>
    /// The faction id of the faction at a place in the world's list, and the place of one (the game data's; a test gives its own).
    /// </summary>
    internal Func<int, string?> IdOf { get; set; } = index => vehicles.Data?.Relations?.FactionOf(index)?.Id;
    internal Func<string, int> IndexOf { get; set; } = id => vehicles.Data?.Relations?.IndexOf(id) ?? -1;

    internal static bool Allows(int owner, int faction) => owner < 0 || owner == faction;

    /// <summary>
    /// The place of the faction of string id <paramref name="id"/>, a player clan or any other; -1 for none, one the world has no longer
    /// or a dissolved clan.
    /// </summary>
    internal int Valid(World world, string? id)
    {
        if (id is null) return -1;

        int index = IndexOf(id);
        return index >= 0 && world.Players.Of(index) is not { Dissolved: true } ? index : -1;
    }

    /// <summary>
    /// The place of the faction <paramref name="v"/> is used by: who holds it stolen, else who owns it; -1 for nobody. A thief that is no
    /// player's clan holds nothing whose owner is gone.
    /// </summary>
    internal int Controller(World world, Vehicle v)
    {
        int holder = Valid(world, v.Holder), owner = Valid(world, v.Owner);
        return holder >= 0 && (owner >= 0 || world.Players.Of(holder) is not null) ? holder : owner;
    }

    /// <summary>
    /// Whether the faction at <paramref name="faction"/> is a player clan none of whose players is connected. Seat 0, the server's own, is
    /// nobody's.
    /// </summary>
    internal static bool Offline(World world, int faction)
    {
        if (world.Players.Of(faction) is not { } clan) return false;

        foreach (var seat in world.Players.Seats)
            if (seat.Id > 0 && !seat.Away && seat.Faction == clan) return false;
        return true;
    }

    /// <summary>
    /// Whether the clan that uses <paramref name="v"/> is offline, on a server.
    /// </summary>
    internal bool Offline(World world, Vehicle v) => world.Settings.Server is not null && Offline(world, Controller(world, v));

    /// <summary>
    /// Whether nobody can take or harm <paramref name="v"/> though nobody is there: it is its offline clan's own, not stolen, and stands in
    /// an outpost of theirs. A stolen one is never safe, so that an owner can always fetch it from an offline thief.
    /// </summary>
    static bool Safe(World world, Vehicle v, int controller) =>
        v.Holder is null && Offline(world, controller) && VehicleGuard.AtOwnOutpost(world, v.Position, controller);

    /// <summary>
    /// Whether another faction needs more than a seat to take <paramref name="v"/>: it must be broken into
    /// (<see cref="VehicleDefinition.BreakInSeconds"/>), or can't be boarded as it is.
    /// </summary>
    internal static bool Locked(Vehicle v) => !VehicleRiders.Usable(v) || v.Definition.BreakSeconds > 0;

    /// <summary>
    /// What <paramref name="v"/> is to the faction at <paramref name="faction"/>. With theft switched off only the owner of a stolen one
    /// still takes it back.
    /// </summary>
    internal Standing StandingOf(World world, Vehicle v, int faction)
    {
        int controller = world.Settings.Server is null ? -1 : Controller(world, v);
        if (controller < 0) return Standing.Free;
        if (controller == faction) return Standing.Own;
        if (!vehicles.Theft.Stealing && !(v.Holder is not null && Valid(world, v.Owner) == faction)) return Standing.TheftOff;
        if (Safe(world, v, controller)) return Standing.Safe;

        return VehicleGuard.Guarded(world, v, controller, vehicles.Theft.GuardRadius) ? Standing.Guarded : Standing.Unguarded;
    }

    /// <summary>
    /// Whether the faction at <paramref name="faction"/> can take <paramref name="v"/> from another now.
    /// </summary>
    internal bool MayTake(World world, Vehicle v, int faction) => faction >= 0 && StandingOf(world, v, faction) == Standing.Unguarded;

    /// <summary>
    /// Whether a character of the faction at <paramref name="faction"/> may use <paramref name="v"/>: on a server it works there
    /// (<see cref="VehicleSupport"/>) and the faction controls it, or nobody does.
    /// </summary>
    internal bool MayUse(World world, Vehicle v, int faction) =>
        world.Settings.Server is null || VehicleSupport.OnServer(v.Definition) && Allows(Controller(world, v), faction);

    /// <summary>
    /// Whether <paramref name="v"/> takes no harm: on a server, while its clan is offline and it is safe there (not stolen, in its outpost).
    /// </summary>
    internal bool Shielded(World world, Vehicle v) => world.Settings.Server is not null && Safe(world, v, Controller(world, v));

    /// <summary>
    /// Why no part of <paramref name="v"/> is taken out yet (null: one may be): a stolen one gives a part for every
    /// <see cref="TheftRules.PartHours"/> it has been held with its owners playing, those already gone from it counted.
    /// </summary>
    internal string? TooSoon(World world, Vehicle v)
    {
        if (world.Settings.Server is null || v.Holder is null) return null;

        double left = vehicles.Theft.PartHours * (double)(v.Stripped + VehicleFitting.Gone(v) + 1) - v.HeldHours;
        if (left <= 0) return null;

        int hours = (int)Math.Ceiling(left);
        return hours == 1 ? Texts.Tr("You can take the next part in 1 hour.") : Texts.Tr("You can take the next part in {1} hours.", hours);
    }

    /// <summary>
    /// Whether <paramref name="command"/> names a vehicle its seat may not use: then whoever gave it is told why, and it is carried out nowhere.
    /// Seat 0 is the server's own (a joined player's command carries its connection's seat) and may use anybody's.
    /// </summary>
    internal bool Stops(World world, SimCommand command) =>
        world.Settings.Server is not null && Named(world, command) is { } v && Stops(world, command, v);

    /// <summary>
    /// The same for a command that names <paramref name="v"/>.
    /// </summary>
    internal bool Stops(World world, SimCommand command, Vehicle v)
    {
        if (world.Settings.Server is null) return false;

        var why = VehicleSupport.Refusal(world, v.Definition);
        if (why is null && command.Seat != 0)
        {
            if (world.Players.SeatOf(command) is not { } seat) why = OthersText(v);
            else if (!Allows(Controller(world, v), seat.Faction.Index)) why = Bars(world, v, command, seat.Faction.Index);
        }
        if (why is null) return false;

        world.Post(command, why);
        return true;
    }

    /// <summary>
    /// Why the faction at <paramref name="faction"/> may not give <paramref name="command"/> to <paramref name="v"/>, another's: null only for
    /// an order to a driving seat of one it can take by sitting there, and to break into one nobody looks after.
    /// </summary>
    string? Bars(World world, Vehicle v, SimCommand command, int faction)
    {
        if (command is BreakInOrder) return StandingOf(world, v, faction) is var found && found == Standing.Unguarded ? null : KeptText(v, found);
        if (command is not BoardOrder board || board.SeatIndex >= 0 && board.SeatIndex < v.Definition.Seats.Count && !v.Definition.Drives(board.SeatIndex))
            return OthersText(v);

        var standing = StandingOf(world, v, faction);
        return standing != Standing.Unguarded ? KeptText(v, standing)
            : Locked(v) ? Texts.Tr("It is locked. Break in first.")
            : null;
    }

    /// <summary>
    /// Why a vehicle of <paramref name="standing"/> can't be taken.
    /// </summary>
    internal static string KeptText(Vehicle v, Standing standing) => standing switch
    {
        Standing.Guarded => Texts.Tr("Somebody is guarding it."),
        Standing.Safe => Texts.Tr("Its owners are away and it stands in their outpost."),
        _ => OthersText(v),
    };

    /// <summary>
    /// Whether the character in <paramref name="slot"/> may sit down in <paramref name="seat"/> of <paramref name="v"/> though its faction
    /// does not use it: anybody who takes no command of it (a seat that drives nothing, one out cold), and a player's character who takes it
    /// by sitting down, which it then does.
    /// </summary>
    internal bool Admits(World world, Vehicle v, int seat, int slot)
    {
        if (world.Settings.Server is null || !v.Definition.Drives(seat)) return true;

        var cold = world.Characters.Cold(slot)!;
        if (cold.Medical is { Incapacitated: true } || Allows(Controller(world, v), cold.Faction)) return true;

        return cold.IsPlayer && !Locked(v) && VehicleSupport.OnServer(v.Definition) && MayTake(world, v, cold.Faction)
            && Take(world, v, cold.Faction, world.Characters.IdOf(slot));
    }

    /// <summary>
    /// <paramref name="v"/> becomes the faction's at <paramref name="faction"/>, guarded or not: stolen, or back with its owner. False, and
    /// nothing changes, for one nobody owns or that faction has already, and for a faction the world has not.
    /// </summary>
    internal bool Take(World world, Vehicle v, int faction, CharacterId by)
    {
        int from = world.Settings.Server is null ? -1 : Controller(world, v);
        if (from < 0 || faction < 0 || from == faction || IdOf(faction) is not { } id || Valid(world, id) != faction) return false;

        string name = v.Definition.Text(v.Definition.Name);
        string lost = Texts.Tr("Your {1} was taken near {2}.", name, PlaceNear(world, v.Position, from));
        bool back = Valid(world, v.Owner) == faction;
        string gained = back ? Texts.Tr("You have your {1} back.", name) : Texts.Tr("You took the {1} of {2}.", name, NameOf(world, from));
        ClearTheft(v);
        if (!back) (v.Holder, v.TakenHours) = (id, world.GameHours);
        v.Reserved = null;
        v.Claim?.End(ClaimEnd.Unable);
        Notices.Post(world, from, lost);
        Notices.Post(world, faction, gained);
        Refresh(world, v);
        vehicles.Listeners.Taken(world, v.Id, from, faction, by);
        return true;
    }

    /// <summary>
    /// Where <paramref name="at"/> is, in words the faction at <paramref name="clan"/> knows: its outpost there, else the nearest town.
    /// </summary>
    string PlaceNear(World world, Vector3 at, int clan)
    {
        foreach (var town in world.Buildings.Towns)
        {
            float x = town.Position.X - at.X, z = town.Position.Z - at.Z;
            if (town.Owner == clan && x * x + z * z <= town.Radius * town.Radius) return town.Name;
        }

        string? nearest = null;
        float least = float.MaxValue;
        foreach (var site in vehicles.Data?.Sites ?? [])
        {
            float x = site.Position.X - at.X, z = site.Position.Z - at.Z;
            if (x * x + z * z >= least || site.Town.ShownName() is not { Length: > 0 } name) continue;

            (nearest, least) = (name, x * x + z * z);
        }

        return nearest ?? Texts.Tr("the wilds");
    }

    /// <summary>
    /// The vehicle a command names: an order to open one of its inventories, to arrange it or to read out of it among them, and a move of an
    /// item that is on the seat's mouse out of one (the engine asks no mod about where an item on the mouse came from).
    /// </summary>
    Vehicle? Named(World world, SimCommand command) => command switch
    {
        BoardOrder o => vehicles.Find(o.Vehicle),
        SeatBodyOrder o => vehicles.Find(o.Vehicle),
        SeatJobOrder o => vehicles.Find(o.Vehicle),
        RepairVehicleOrder o => vehicles.Find(o.Vehicle),
        RefuelVehicleOrder o => vehicles.Find(o.Vehicle),
        RecoverVehicle o => vehicles.Find(o.Vehicle),
        PickUpVehicleOrder o => vehicles.Find(o.Vehicle),
        BreakInOrder o => vehicles.Find(o.Vehicle),
        StopVehicle o => vehicles.Find(o.Vehicle),
        VehicleLightsOrder o => vehicles.Find(o.Vehicle),
        SetFuelTap o => vehicles.Find(o.Vehicle),
        SetWeaponSwitch o => vehicles.Find(o.Vehicle),
        SetSpeedLimit o => vehicles.Find(o.Vehicle),
        SetCombatStance o => vehicles.Find(o.Vehicle),
        InstallComponent o => vehicles.Find(o.Vehicle),
        RemoveComponent o => vehicles.Find(o.Vehicle),
        OpenContainerOrder { Fixture: { } site } => Holder(site),
        Meitou.Simulation.Production.ArrangeMachine { Site: { } site } => Holder(site),
        Meitou.Simulation.Trading.ReadBlueprint { From: { Holder: ItemHolder.Site, Site: { } site } } => Holder(site),
        PlaceHeld or GiveHeld or DropHeld when world.Players.SeatOf(command)?.Held?.From is { Holder: ItemHolder.Site, Site: { } site } => Holder(site),
        _ => null,
    };

    Vehicle? Holder(string site) => VehicleReach.StoreOf(vehicles, site) ?? VehicleComponents.Of(vehicles, site);

    /// <summary>
    /// Why <paramref name="actor"/> may move no item into or out of the inventory <paramref name="site"/> names: it is another clan's vehicle, or
    /// one a server runs not. Null when it may, outside a server and for a container that is no vehicle's.
    /// </summary>
    internal string? Refusal(World world, string site, CharacterId actor)
    {
        if (world.Settings.Server is null || Holder(site) is not { } v) return null;
        if (VehicleSupport.Refusal(world, v.Definition) is { } unsupported) return unsupported;

        int owner = Controller(world, v);
        return owner < 0 || world.Characters.TryResolveNext(actor, out int slot) && world.Characters.Cold(slot) is { } cold && Allows(owner, cold.Faction)
            ? null
            : OthersText(v);
    }

    internal static string OthersText(Vehicle v) => Texts.Tr("{1} belongs to another clan.", v.Definition.Text(v.Definition.Name));

    /// <summary>
    /// A character took <paramref name="seat"/> of <paramref name="v"/>: a player's, on its feet, in a driving seat makes a vehicle nobody owns
    /// its clan's.
    /// </summary>
    internal void Took(World world, Vehicle v, int seat, CharacterCold cold)
    {
        if (world.Settings.Server is null || !v.Definition.Drives(seat) || !cold.IsPlayer || cold.Medical is { Incapacitated: true }) return;

        if (Controller(world, v) < 0 && IdOf(cold.Faction) is { } id)
        {
            v.Owner = id;
            ClearTheft(v);
        }
    }

    /// <summary>
    /// <paramref name="v"/> is stolen no longer.
    /// </summary>
    internal static void ClearTheft(Vehicle v)
    {
        v.Holder = null;
        v.TakenHours = v.HeldHours = 0;
        v.Stripped = 0;
    }

    /// <summary>
    /// Closes a vehicle's inventory that a seat of another clan has open or is walking to: the vehicle may have become somebody's since.
    /// </summary>
    internal void CloseForeign(World world)
    {
        if (world.Settings.Server is null) return;

        foreach (var seat in world.Players.Seats)
        {
            if (seat.Id == 0) continue;
            if (Foreign(world, seat, seat.OpenContainer)) seat.OpenContainer = null;
            if (Foreign(world, seat, seat.OpeningContainer)) seat.OpeningContainer = null;
        }
    }

    bool Foreign(World world, PlayerSeat seat, string? site) => site is not null && Holder(site) is { } v && !MayUse(world, v, seat.Faction.Index);

    /// <summary>
    /// Tells the clan that controls <paramref name="v"/>; outside a server the player. On a server nobody is told of a vehicle nobody owns: the
    /// engine's own message would reach the first clan, whoever's doing it was.
    /// </summary>
    internal void Tell(World world, Vehicle v, string text)
    {
        if (world.Settings.Server is null) world.Post(text);
        else if (world.Players.Of(Controller(world, v)) is { } clan) world.Post(clan, text);
    }

    /// <summary>
    /// A faction's name as the players know it.
    /// </summary>
    internal string NameOf(World world, int faction) =>
        world.Players.Of(faction)?.FactionName ?? vehicles.Data?.Relations?.FactionOf(faction)?.Name ?? Texts.Tr("another clan");

    /// <summary>
    /// Every this many ticks the sweep looks at each vehicle, each in its own tick by its id.
    /// </summary>
    internal const int SweepTicks = 30;

    /// <summary>
    /// What waits to be told to clans that are away.
    /// </summary>
    internal VehicleNotices Notices => field ??= new VehicleNotices(this);

    /// <summary>
    /// The server's look at its vehicles, a thirtieth of them a tick: the hours of a stolen one counted and what becomes of it
    /// (<see cref="Held"/>), and what the players' menus say of each (<see cref="Refresh"/>).
    /// </summary>
    internal void Sweep(World world)
    {
        if (world.Settings.Server is null) return;

        foreach (var v in vehicles.All)
        {
            if (world.Tick % SweepTicks != v.Id.Value % SweepTicks) continue;

            if (v.Holder is not null) Held(world, v);
            Refresh(world, v);
        }
    }

    /// <summary>
    /// A stolen vehicle's turn: back to its owner when the thief is gone; the thief's at once when the owner is (nobody's when the thief is no
    /// player's clan); else, while a player of the owning clan is connected, its hours counted, and a player clan's after enough of them.
    /// </summary>
    void Held(World world, Vehicle v)
    {
        int holder = Valid(world, v.Holder), owner = Valid(world, v.Owner);
        bool players = world.Players.Of(holder) is not null;
        if (holder < 0 || owner < 0)
        {
            if (holder >= 0) v.Owner = players ? v.Holder : null;
            ClearTheft(v);
            return;
        }

        if (Offline(world, owner)) return;

        // By the ticks that passed, not by the clock's reading: a clock that jumps hands over nothing.
        v.HeldHours += SweepTicks * (double)world.TickSeconds / World.SecondsPerGameHour;
        if (!players || v.HeldHours < vehicles.Theft.TitleHours) return;

        v.Owner = v.Holder;
        ClearTheft(v);
        string name = v.Definition.Text(v.Definition.Name);
        Notices.Post(world, holder, Texts.Tr("The {1} is yours now.", name));
        Notices.Post(world, owner, Texts.Tr("Your {1} is lost to {2} for good.", name, NameOf(world, holder)));
    }

    /// <summary>
    /// Works out what a joined player's menu says of <paramref name="v"/> (<see cref="Vehicle.Theft"/>): nothing of one nobody owns.
    /// </summary>
    internal void Refresh(World world, Vehicle v)
    {
        int controller = world.Settings.Server is null ? -1 : Controller(world, v);
        if (controller < 0)
        {
            v.Theft = VehicleTheft.None;
            return;
        }

        var theft = Locked(v) ? VehicleTheft.Locked : VehicleTheft.None;
        if (v.Holder is not null) theft |= VehicleTheft.Stolen;
        if (!vehicles.Theft.Stealing) theft |= VehicleTheft.TheftOff;
        theft |= Safe(world, v, controller) ? VehicleTheft.Safe
            : VehicleGuard.Guarded(world, v, controller, vehicles.Theft.GuardRadius) ? VehicleTheft.Guarded
            : VehicleTheft.Unguarded;
        v.Theft = theft;
    }

    /// <summary>
    /// Whose the engine takes the items of <paramref name="v"/>'s inventories for (taking another's is theft).
    /// </summary>
    internal static int ContainerOwner(World world, Vehicle v) =>
        world.Settings.Server is null || world.SystemOf<VehicleSystem>() is not { } system ? world.Player.Faction : system.Owners.Controller(world, v);
}
