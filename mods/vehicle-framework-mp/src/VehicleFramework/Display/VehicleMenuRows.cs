using System.Numerics;
using Meitou.Game.Ui;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Display;

/// <summary>
/// What a vehicle's menu is built over: the snapshot on screen, the selected characters and the tick as it opened, where its rows' commands go,
/// whether Shift is held (asked as a row is chosen) and the windows its rows open.
/// </summary>
sealed record MenuAsk(WorldSnapshot Shown, IReadOnlyList<CharacterId> Selected, long Tick, Action<SimCommand> Enqueue, Func<bool> Shift, IMenuWindows Windows)
{
    /// <summary>
    /// Whether the toolbar sets the vehicle (<see cref="VehicleToolbar.Sets"/>): the menu leaves out what is there.
    /// </summary>
    public bool OnToolbar { get; init; }

    /// <summary>
    /// Whether this is a joined player's game (<see cref="VehicleRole.Remote"/>): the menu sends only what a server takes from it.
    /// </summary>
    public bool Remote => Shown.VehicleRole == VehicleRole.Remote;
}

/// <summary>
/// The windows a vehicle's rows open: a picker, a container and the vehicle's own.
/// </summary>
interface IMenuWindows
{
    void Pick(IPicker picker);
    void OpenContainer(string key);
    void ShowInfo(VehicleId vehicle);
}

/// <summary>
/// The rows of a vehicle's right-click menu for the selected characters, in this order. One character's place in it: Put in when it carries
/// somebody, Change seat when it sits in the vehicle, else Board (Harness when only the shafts take it); each opens the seat picker (<see cref="SeatPicker"/>), but a vehicle's only seat is
/// taken directly while it is free (with Shift held, as a job). Several characters only have Board, and take the free seats in their order (with
/// Shift held, each has one as a job; a vehicle's only seat goes to the first of them). Then Exit vehicle (Let go, Unharness) for those in it, Harness and Unharness of an animal-drawn one's animals for a selection without one (<c>Shafts</c>), its anchors' and ramps'
/// for its driver, its lights and flight mode, its flying height and combat stance for its driver, Repair while it is damaged (with Shift held: the
/// Engineer job), Refuel while it stands and its tanks or transport tank take fuel (with Shift held: the Refuelling job), Recover while it lies
/// flipped, Inventory (its only one, else the inventory picker, <see cref="StorePicker"/>), Pick up for one that packs into an item (the nearest
/// selected character on its feet) and Vehicle info. A wreck's are Exit vehicle, Pick up (as its <see cref="VehicleDefinition.WreckItem"/>,
/// once its parts are out) and Vehicle info, whose window its parts are taken out in. While the toolbar has the vehicle (<see cref="MenuAsk.OnToolbar"/>), its anchors, an only
/// ramp, lights, flight mode, height and stance are left to it.
/// <para>A row that would be refused says why in a few words: the engine cuts what does not fit its row and has no tooltip for one.</para>
/// <para>A joined player's game has the same rows but the anchors' and ramps', which no vehicle a server runs has, and a row sends only what crosses
/// (<see cref="VehicleNet.Crosses"/>); another clan's vehicle has one row: Take or Break in while it can be taken, else Board, unavailable, with
/// why.</para>
/// </summary>
static class VehicleMenuRows
{
    /// <summary>
    /// The game sorts a menu's rows by its own captions, and some of these are the same words (Inventory, Repair, Put in): the space, which does
    /// not show, keeps them in the order given here.
    /// </summary>
    const string OwnCaption = " ";

    internal static List<UiMenuVerb> Of(VehicleSnapshot vehicle, MenuAsk ask)
    {
        var characters = ask.Shown.Characters.Where(c => ask.Selected.Contains(c.Id)).ToList();
        if (characters.Count == 0) return [];

        var rows = new List<UiMenuVerb>();
        if (ask.Remote)
        {
            if (!VehicleOwners.Allows(vehicle.Owner, ask.Shown.Viewer.Faction)) return [Others(vehicle, ask)];

            var send = ask.Enqueue;
            ask = ask with { Enqueue = command => { if (VehicleNet.Crosses(command.GetType())) send(command); } };
        }

        if (!vehicle.Destroyed && (characters.Count == 1 ? Seat(vehicle, characters[0], ask) : BoardAll(vehicle, characters, ask)) is { } seat) rows.Add(seat);
        Exit(rows, vehicle, characters, ask);
        // Nothing of a wreck is set or worked on.
        if (!vehicle.Destroyed)
        {
            Shafts(rows, vehicle, characters, ask);
            if (!ask.Remote)
            {
                Anchor(rows, vehicle, ask);
                Ramps(rows, vehicle, ask);
            }
            Switches(rows, vehicle, ask);
            Work(rows, vehicle, ask);
            Inventory(rows, vehicle, ask);
        }
        PickUp(rows, vehicle, characters, ask);
        rows.Add(new(Texts.Tr("Vehicle info"), () => ask.Windows.ShowInfo(vehicle.Id)));
        return [.. rows.Select(r => r with { Caption = r.Caption + OwnCaption })];
    }

    /// <summary>
    /// The one row of another faction's vehicle, by what the server last said of it (<see cref="VehicleSnapshot.Theft"/>): while nobody looks
    /// after it Take, or Break in when sitting down is not enough; else Board, unavailable, with why.
    /// </summary>
    static UiMenuVerb Others(VehicleSnapshot vehicle, MenuAsk ask)
    {
        var theft = vehicle.Theft;
        // With theft off only its owner takes a stolen one back.
        bool open = (theft & VehicleTheft.TheftOff) == 0 || (theft & VehicleTheft.Stolen) != 0 && vehicle.TitleOwner == ask.Shown.Viewer.Faction;
        string? why = !open ? null
            : (theft & VehicleTheft.Guarded) != 0 ? Texts.Tr("guarded")
            : (theft & VehicleTheft.Safe) != 0 ? Texts.Tr("in their outpost")
            : null;

        if (open && why is null && (theft & VehicleTheft.Unguarded) != 0)
        {
            var who = ask.Selected.ToArray();
            return (theft & VehicleTheft.Locked) != 0
                ? new UiMenuVerb(Texts.Tr("Break in"), () => ask.Enqueue(new BreakInOrder(who, vehicle.Id) { Tick = ask.Tick }))
                : new UiMenuVerb(Texts.Tr("Take"), () => ask.Enqueue(new BoardOrder(who, vehicle.Id) { Tick = ask.Tick }));
        }

        why ??= Texts.Tr("another clan's");
        return Refusable(vehicle.Destroyed ? Texts.Tr("Break in") : Texts.Tr("Board"), why, () => { });
    }

    /// <summary>
    /// The row for the seat of <paramref name="one"/>, the only character selected, or of the one it carries. One who sits in the vehicle's
    /// only seat has it too: the picker gives that seat as a job. Unavailable while the vehicle seats nobody or has no seat that takes the
    /// character, and for a carried one also while none of those is free: with all taken the picker still shows by whom, and gives a job.
    /// </summary>
    static UiMenuVerb Seat(VehicleSnapshot vehicle, CharacterSnapshot one, MenuAsk ask)
    {
        var d = vehicle.Definition;
        // Read now: the snapshot's characters are reused while the menu is open.
        var (who, carried) = (one.Id, one.Carrying);
        bool puts = !carried.IsNone, aboard = vehicle.Riders.Contains(who), only = vehicle.Riders.Length == 1;

        var sitter = puts ? ask.Shown.Characters.FirstOrDefault(c => c.Id == carried) : one;
        bool open = sitter is not null && !SeatPicker.Dead(sitter)
            && (puts ? FreeSeat(vehicle, sitter, carried: true) : vehicle.Usable && AnySeat(vehicle, sitter));
        string caption = puts ? Texts.Tr("Put in") : aboard ? Texts.Tr("Change seat") : sitter is not null && Harnesses(vehicle, sitter) ? Texts.Tr("Harness")
            : only && d.Seats[0].Walks ? d.SeatName(0) : Texts.Tr("Board");
        return new UiMenuVerb(caption, Choose) { Unavailable = !open };

        void Choose()
        {
            if (!only || !vehicle.Riders[0].IsNone)
                ask.Windows.Pick(new SeatPicker(vehicle.Id, who, carried));
            else if (!puts && ask.Shift()) ask.Enqueue(new SeatJobOrder([who], vehicle.Id, 0) { Tick = ask.Tick });
            else if (open && puts) ask.Enqueue(new SeatBodyOrder([who], vehicle.Id, 0) { Tick = ask.Tick });
            else if (open) ask.Enqueue(new BoardOrder([who], vehicle.Id) { SeatIndex = 0, Tick = ask.Tick });
        }
    }

    /// <summary>
    /// Board for several characters: those not in a seat of the vehicle take its free seats in the seats' order, as on a right click on it. With
    /// Shift held every one of them, those in it too, has a seat as a job. Null when they all sit in it.
    /// </summary>
    static UiMenuVerb? BoardAll(VehicleSnapshot vehicle, List<CharacterSnapshot> characters, MenuAsk ask)
    {
        var outside = characters.Where(c => !vehicle.Riders.Contains(c.Id)).ToList();
        if (outside.Count == 0) return null;

        CharacterId[] all = [.. ask.Selected], who = [.. all.Where(id => !vehicle.Riders.Contains(id))];
        bool only = vehicle.Riders.Length == 1;
        return new UiMenuVerb(Texts.Tr("Board"), () => ask.Enqueue(
            !ask.Shift() ? new BoardOrder(who, vehicle.Id) { Tick = ask.Tick }
            : only ? new SeatJobOrder(who, vehicle.Id, 0) { Tick = ask.Tick }
            : new SeatJobOrder(all, vehicle.Id, SeatJobOrder.Each) { Tick = ask.Tick }))
        {
            Unavailable = !outside.Any(c => c.Carrying.IsNone && FreeSeat(vehicle, c, carried: false)),
        };
    }

    /// <summary>
    /// Whether the only places <paramref name="vehicle"/> has for <paramref name="sitter"/> are in its shafts.
    /// </summary>
    static bool Harnesses(VehicleSnapshot vehicle, CharacterSnapshot sitter) =>
        AnySeat(vehicle, sitter) && Enumerable.Range(0, vehicle.Riders.Length)
            .All(s => vehicle.Definition.DraughtSeat(s) || !SeatPicker.Takes(vehicle.Definition, s, sitter, carried: false));

    static bool AnySeat(VehicleSnapshot vehicle, CharacterSnapshot sitter) =>
        Enumerable.Range(0, vehicle.Riders.Length).Any(s => SeatPicker.Takes(vehicle.Definition, s, sitter, carried: false));

    static bool FreeSeat(VehicleSnapshot vehicle, CharacterSnapshot sitter, bool carried) =>
        Enumerable.Range(0, vehicle.Riders.Length).Any(s => SeatPicker.Free(vehicle, s) && SeatPicker.Takes(vehicle.Definition, s, sitter, carried));

    /// <summary>
    /// Exit vehicle for the selected characters in a seat of it; Let go when they all walk with it, Unharness when they are all in its shafts.
    /// </summary>
    static void Exit(List<UiMenuVerb> rows, VehicleSnapshot vehicle, List<CharacterSnapshot> characters, MenuAsk ask)
    {
        var riders = characters.Select(c => c.Id).Where(vehicle.Riders.Contains).ToArray();
        if (riders.Length == 0) return;

        bool walking = riders.All(id => vehicle.Definition.Seats[Array.IndexOf(vehicle.Riders, id)].Walks);
        bool harnessed = riders.All(id => vehicle.Definition.DraughtSeat(Array.IndexOf(vehicle.Riders, id)));
        string caption = harnessed ? Texts.Tr("Unharness") : walking ? Texts.Tr("Let go") : Texts.Tr("Exit vehicle");
        rows.Add(new(caption, () => ask.Enqueue(new LeaveVehicleOrder(riders) { Tick = ask.Tick })));
    }

    /// <summary>
    /// How near a vehicle's middle an animal stands to be harnessed by the row of <see cref="Shafts"/> (units, along the ground).
    /// </summary>
    const float ShaftsReach = 200;

    /// <summary>
    /// The shafts of an animal-drawn vehicle for a selection without animals, as the engine keeps a mod's rows off the menu of animals alone:
    /// Harness with the name of the clan's nearest animal on its feet near it that the shafts take, while a place in them is free, and Unharness
    /// for the clan's animals in them. Too big or too small for them, the simulation says.
    /// </summary>
    static void Shafts(List<UiMenuVerb> rows, VehicleSnapshot vehicle, List<CharacterSnapshot> characters, MenuAsk ask)
    {
        var d = vehicle.Definition;
        if (d.Draught is null || characters.Any(c => c.Animal)) return;

        int clan = characters[0].Faction, free = -1;
        bool Ours(CharacterSnapshot c) => c.Animal && c.IsPlayer && c.Faction == clan && !SeatPicker.Dead(c);
        for (int s = vehicle.Riders.Length - 1; s >= 0; s--)
        {
            if (d.DraughtSeat(s) && SeatPicker.Free(vehicle, s)) free = s;
        }

        if (free >= 0)
        {
            float Away(CharacterSnapshot c) => Vector2.Distance(new(c.Position.X, c.Position.Z), new(vehicle.Position.X, vehicle.Position.Z));
            var near = ask.Shown.Characters.Where(c => Ours(c) && c.Body is not ({ Unconscious: true } or { Crawling: true })
                    && Away(c) <= ShaftsReach && Fits(d.Draught, c) && !ask.Shown.Vehicles.Any(v => v.Riders.Contains(c.Id)))
                .MinBy(Away);
            if (near is not null)
            {
                var (who, seat) = (near.Id, free);   // read now: the snapshot's characters are reused while the menu is open
                rows.Add(new(Texts.Tr("Harness {1}", near.Name),
                    () => ask.Enqueue(new BoardOrder([who], vehicle.Id) { SeatIndex = seat, Tick = ask.Tick })));
            }
        }

        CharacterId[] drawing = [.. ask.Shown.Characters
            .Where(c => Ours(c) && Array.IndexOf(vehicle.Riders, c.Id) is >= 0 and var s && d.DraughtSeat(s)).Select(c => c.Id)];
        if (drawing.Length > 0) rows.Add(new(Texts.Tr("Unharness"), () => ask.Enqueue(new LeaveVehicleOrder(drawing) { Tick = ask.Tick })));
    }

    static bool Fits(DraughtDefinition shafts, CharacterSnapshot animal) =>
        shafts.Bodies.Count == 0 || animal.Appearance?.BodyMesh is not { } path || shafts.Bodies.ContainsKey(path[(path.LastIndexOfAny(['/', '\\']) + 1)..]);

    /// <summary>
    /// Drop anchor / Weigh anchor: offered when a selected character drives a hull with anchors; Weigh while any anchor is let go (waiting,
    /// falling or down: one falling is hauled back), else Drop (one being hauled up falls again). The ramp's rows are offered the same way.
    /// </summary>
    static void Anchor(List<UiMenuVerb> rows, VehicleSnapshot vehicle, MenuAsk ask)
    {
        if (ask.OnToolbar || vehicle.Anchors.Count == 0 || !Drives(vehicle, ask.Selected)) return;

        bool drop = VehicleSettings.DropsAnchor(vehicle);
        var refusal = vehicle.AnchorRefusal is { } why ? VehicleAnchors.Brief(why) : null;
        rows.Add(Refusable(drop ? Texts.Tr("Drop anchor") : Texts.Tr("Weigh anchor"), refusal,
            () => ask.Enqueue(new AnchorOrder(vehicle.Id, drop) { Tick = ask.Tick })));
    }

    /// <summary>
    /// Lower ramp / Raise ramp: offered when a selected character drives the vehicle and it has a ramp, one for each of its ramps (a named ramp's
    /// as Lower: and Raise: its name); lowering is unavailable with the reason while the simulation would refuse it, raising is told by it. The
    /// toolbar moves all of a vehicle's ramps together, so several keep their rows beside it.
    /// </summary>
    static void Ramps(List<UiMenuVerb> rows, VehicleSnapshot vehicle, MenuAsk ask)
    {
        int count = vehicle.Definition.Ramps.Count;
        if (count == 0 || ask.OnToolbar && count == 1 || !Drives(vehicle, ask.Selected)) return;

        for (int i = 0; i < count; i++)
        {
            var ramp = vehicle.Definition.Ramps[i];
            int index = i;
            bool lower = !(i < vehicle.Ramps.Count ? vehicle.Ramps[i].Down : vehicle.RampDown);
            void Give() => ask.Enqueue(new RampOrder(vehicle.Id, lower) { Ramp = index, Tick = ask.Tick });
            string name = ramp.Name is { Length: > 0 } named ? vehicle.Definition.Text(named) : "";
            string label = name.Length == 0
                ? lower ? Texts.Tr("Lower ramp") : Texts.Tr("Raise ramp")
                : lower ? Texts.Tr("Lower: {1}", name) : Texts.Tr("Raise: {1}", name);
            rows.Add(Refusable(label, lower && vehicle.RampRefusal is { } why ? VehicleRamps.Brief(why) : null, Give));
        }
    }

    /// <summary>
    /// Its lights, off or back to auto, its flight mode, what it does where it is sent, and for its driver its flying height and combat stance,
    /// each row naming the state it sets, the one after the present one; none of them beside the toolbar, which sets them all.
    /// </summary>
    static void Switches(List<UiMenuVerb> rows, VehicleSnapshot vehicle, MenuAsk ask)
    {
        if (ask.OnToolbar) return;

        if (vehicle.Definition.Lights.Count > 0)
        {
            bool off = !vehicle.LightsOff;
            rows.Add(new(off ? Texts.Tr("Turn lights off") : Texts.Tr("Turn lights on"),
                () => ask.Enqueue(new VehicleLightsOrder(vehicle.Id, off) { Tick = ask.Tick })));
        }

        if (vehicle.Flight is { } flight)
        {
            var next = VehicleSettings.Next(flight.Mode);
            rows.Add(new(next == FlightMode.Hover ? Texts.Tr("Set mode: fly and hover") : Texts.Tr("Set mode: fly and land"),
                () => ask.Enqueue(new FlightModeOrder(vehicle.Id, next) { Tick = ask.Tick })));
        }

        if (!Drives(vehicle, ask.Selected)) return;

        if (vehicle.Flight is { } flown)
        {
            float metres = VehicleSettings.NextHeight(flown.CruiseHeight);
            rows.Add(new(Texts.Tr("Set flying height: {1,num} m", (int)metres),
                () => ask.Enqueue(new SetFlightHeight(vehicle.Id, metres) { Tick = ask.Tick })));
        }

        var stance = VehicleSettings.Next(vehicle.CombatStance);
        string caption = stance switch
        {
            CombatStance.Evade => Texts.Tr("Set combat AI: evade"),
            CombatStance.Off => Texts.Tr("Set combat AI: off"),
            _ => Texts.Tr("Set combat AI: auto"),
        };
        rows.Add(new(caption, () => ask.Enqueue(new SetCombatStance(vehicle.Id, stance) { Tick = ask.Tick })));
    }

    /// <summary>
    /// Repair and Refuel, the work on it of the selected characters not seated (with Shift held the job of the kind instead, as on a building),
    /// and Recover, which sets a tilted vehicle upright nearby, a hull that touches the ground or lies capsized on the water.
    /// </summary>
    static void Work(List<UiMenuVerb> rows, VehicleSnapshot vehicle, MenuAsk ask)
    {
        if (vehicle.Health < 1)
        {
            rows.Add(new(Texts.Tr("Repair"), () => ask.Enqueue(ask.Shift()
                ? new EngineerJobOrder([.. ask.Selected]) { Tick = ask.Tick }
                : new RepairVehicleOrder([.. ask.Selected], vehicle.Id) { Tick = ask.Tick })));
        }

        if (vehicle.Refuelable)
        {
            rows.Add(new(Texts.Tr("Refuel"), () => ask.Enqueue(ask.Shift()
                ? new RefuelJobOrder([.. ask.Selected]) { Tick = ask.Tick }
                : new RefuelVehicleOrder([.. ask.Selected], vehicle.Id) { Tick = ask.Tick })));
        }

        if (vehicle.Recoverable) rows.Add(new(Texts.Tr("Recover"), () => ask.Enqueue(new RecoverVehicle(vehicle.Id) { Tick = ask.Tick })));
    }

    /// <summary>
    /// Inventory: opens its only store, else the inventory picker; none for a vehicle without one.
    /// </summary>
    static void Inventory(List<UiMenuVerb> rows, VehicleSnapshot vehicle, MenuAsk ask)
    {
        if (vehicle.Stores.Length == 0) return;

        rows.Add(new(Texts.Tr("Inventory"), () =>
        {
            if (vehicle.Stores.Length == 1) ask.Windows.OpenContainer(vehicle.Stores[0].Key);
            else ask.Windows.Pick(new StorePicker(vehicle.Id));
        }));
    }

    /// <summary>
    /// Pick up, for a vehicle that packs into an item (<see cref="VehicleDefinition.PackedItem"/>): the nearest selected person on its feet goes
    /// and picks it up. Unavailable with the reason while it can't be, as far as the snapshot tells; whether that one has room for the item, the
    /// simulation says.
    /// </summary>
    static void PickUp(List<UiMenuVerb> rows, VehicleSnapshot vehicle, List<CharacterSnapshot> characters, MenuAsk ask)
    {
        bool wreck = vehicle.Destroyed;
        if ((wreck ? vehicle.Definition.WreckItem : vehicle.Definition.PackedItem) is null) return;

        var nearest = characters.Where(c => !c.Animal && !SeatPicker.Dead(c) && c.Carrying.IsNone)
            .OrderBy(c => Vector3.DistanceSquared(c.Position, vehicle.Position)).FirstOrDefault();
        if (nearest is null) return;

        var who = nearest.Id;   // read now: the snapshot's characters are reused while the menu is open
        var refusal = (vehicle.Theft & VehicleTheft.Stolen) != 0 ? VehiclePacking.StolenText(brief: true)
            : VehiclePacking.Refusal(vehicle.Definition, damaged: !wreck && vehicle.Health < 1, occupied: vehicle.Riders.Any(r => !r.IsNone),
                loaded: vehicle.Items > 0 || vehicle.AmmoItems > 0, brief: true)
            ?? (vehicle.PartsLeft ? VehiclePacking.PartsText(brief: true) : null);
        rows.Add(Refusable(Texts.Tr("Pick up"), refusal, () => ask.Enqueue(new PickUpVehicleOrder(who, vehicle.Id) { Tick = ask.Tick })));
    }

    /// <summary>
    /// Whether one of <paramref name="selected"/> drives <paramref name="vehicle"/>.
    /// </summary>
    static bool Drives(VehicleSnapshot vehicle, IReadOnlyList<CharacterId> selected) =>
        vehicle.Definition.DriverSeat is >= 0 and var seat && selected.Contains(vehicle.Riders[seat]);

    /// <summary>
    /// A row the simulation would refuse for <paramref name="refusal"/> (null: it would not) is unavailable, the reason after its caption; a
    /// Shift click still gives it and the simulation tells the reason.
    /// </summary>
    static UiMenuVerb Refusable(string caption, string? refusal, Action give) => refusal is null
        ? new UiMenuVerb(caption, give)
        : new UiMenuVerb(Texts.Tr("{1} ({2})", caption, refusal.TrimEnd('.', '。')), give) { Unavailable = true };
}
