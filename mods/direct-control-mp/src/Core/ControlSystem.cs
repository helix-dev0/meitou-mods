using Meitou.Data.Gameplay.Combat;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace Meitou.DirectControl;

/// <summary>
/// The simulation side of direct control, one <see cref="Driver"/> per seat (MP fork; the original drove one character for the whole world, so a
/// server could not tell its players apart). A command goes to the driver of the seat that gave it (<see cref="SimCommand.Seat"/>: 0 in a single
/// player's game, the connection's seat on a server, stamped by Meitou and never taken from the payload). A seat may drive only a character it
/// may order (<see cref="MayDrive"/>, Meitou's <c>PlayerSeat.MayOrder</c>): checked when a command arrives from another machine
/// (<see cref="Allow"/>) and again every tick, so a seat that leaves or loses control of the squad lets go. One character is driven by one seat:
/// a seat taking it from another ends the other's control.
/// </summary>
sealed class ControlSystem(RngPurpose purpose, CombatConstants constants) : ITickSystem, IStateHashed, ICombatDefenceFilter, ISnapshotSource
{
    /// <summary>
    /// The drivers by seat, in seat order (sorted, so the tick and the hash are the same on every run).
    /// </summary>
    readonly SortedDictionary<int, Driver> _bySeat = [];

    readonly Kept _kept = new();

    /// <summary>
    /// The drivers that drive a character, in seat order: rebuilt in the inputs phase, read by the parallel phases.
    /// </summary>
    Driver[] _active = [];

    /// <summary>
    /// The seat of each of <see cref="_active"/>.
    /// </summary>
    int[] _seatOf = [];

    /// <summary>
    /// The mod's log (set by <see cref="ControlCore"/>), for one line per kind of event: a driver taking or losing a character, a refused command.
    /// </summary>
    public static Action<string>? Log;

    readonly HashSet<string> _told = [];

    void Tell(string kind, string line)
    {
        if (_told.Add(kind)) Log?.Invoke(line);
    }

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        _kept.Step(world);
        foreach (var command in commands)
        {
            if (command is ControlCommand control)
            {
                if (control is { Take: false, Character.IsNone: false } && _bySeat.GetValueOrDefault(control.Seat)?.Controlled != control.Character) continue;

                if (!control.Character.IsNone && !MayDrive(world, control.Seat, control.Character))
                {
                    Tell("refused" + control.Seat, $"seat {control.Seat} may not drive c:{control.Character.Slot}.{control.Character.Generation}: refused ({Why(world, control.Seat, control.Character)})");
                    continue;
                }

                if (!control.Character.IsNone)
                    Tell("took" + control.Seat + ":" + control.Character, $"seat {control.Seat} drives c:{control.Character.Slot}.{control.Character.Generation}");
                if (!control.Character.IsNone) TakeFromOthers(world, control.Seat, control.Character);
                if (!_bySeat.TryGetValue(control.Seat, out var driver))
                {
                    if (control.Character.IsNone) continue;
                    _bySeat[control.Seat] = driver = new Driver(purpose, constants, _kept);
                }

                driver.Take(world, control);
            }
            else if (command is SteerCommand or CombatPress or StanceCommand or SwapWeaponCommand && _bySeat.TryGetValue(command.Seat, out var driver))
            {
                if (command is SteerCommand) Tell("steer" + command.Seat, $"seat {command.Seat} steers");
                driver.Take(world, command);
            }
        }

        List<int>? done = null;
        foreach (var (seat, driver) in _bySeat)
        {
            if (!driver.Controlled.IsNone && (world.Players.Seat(seat) is not { Away: false } || !MayDrive(world, seat, driver.Controlled)))
            {
                Tell("stop" + seat + ":" + driver.Controlled + ":" + world.Tick / 300, $"seat {seat} lets go of c:{driver.Controlled.Slot}.{driver.Controlled.Generation} (left or lost control)");
                driver.Stop(world);
            }

            if (driver.Controlled.IsNone)
            {
                (done ??= []).Add(seat);
                continue;
            }

            driver.AfterInputs(world);
        }

        if (done is not null)
            foreach (int seat in done) _bySeat.Remove(seat);

        _active = [.. _bySeat.Values];
        _seatOf = [.. _bySeat.Keys];
    }

    /// <summary>
    /// Another seat's driver of <paramref name="character"/> lets it go: one character, one driver.
    /// </summary>
    void TakeFromOthers(World world, int seat, CharacterId character)
    {
        foreach (var (other, driver) in _bySeat)
            if (other != seat && driver.Controlled == character) driver.Stop(world);
    }

    public void Move(World world, Partition partition)
    {
        foreach (var driver in _active) driver.Move(world, partition);
    }

    /// <summary>
    /// The driver of the character in slot <paramref name="slot"/>, or null.
    /// </summary>
    Driver? AtSlot(World world, int slot)
    {
        foreach (var driver in _active)
            if (world.Characters.TryResolveNext(driver.Controlled, out int s) && s == slot) return driver;

        return null;
    }

    public bool MaySwing(World world, int i) => AtSlot(world, i)?.MaySwing(world, i) ?? true;

    public int SwingDirection(World world, int i) => AtSlot(world, i)?.SwingDirection(world, i) ?? 0;

    public void Swung(World world, int i) => AtSlot(world, i)?.Swung(world, i);

    public int Defence(World world, in DefenceChoiceAsk ask)
    {
        foreach (var driver in _active)
            if (driver.Controlled == ask.Defender) return driver.Defence(world, ask);

        return ask.Technique;
    }

    public object? Publish(World world)
    {
        if (_active.Length == 0) return null;

        var views = new DriverView[_active.Length];
        for (int k = 0; k < _active.Length; k++)
        {
            var d = _active[k];
            views[k] = new DriverView(d.Controlled, d.RewardShown, d.Stuck, d.LastPerfect, _seatOf[k]);
        }

        return new DriverViews(views);
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_bySeat.Count);
        foreach (var (seat, driver) in _bySeat)
        {
            hasher.Add(seat);
            driver.Hash(ref hasher);
        }

        _kept.Hash(ref hasher);
    }

    /// <summary>
    /// Whether seat <paramref name="seat"/> may drive <paramref name="id"/>: a live player character of the seat's faction in a squad the seat may
    /// control (seat 0, the host's and the world's own, any squad of its faction), as Meitou's <c>PlayerSeat.MayOrder</c>.
    /// </summary>
    public static bool MayDrive(World world, int seat, CharacterId id)
    {
        if (world.Players.Seat(seat) is not { } s || id.IsNone) return false;
        if (!world.Characters.TryResolveNext(id, out int slot) || world.Characters.Cold(slot) is not { IsPlayer: true } c) return false;

        if (!s.Faction.Exists) return false;

        return s.Id == 0 ? s.Faction.Includes(c) : c.Faction == s.Faction.Index && s.Faction.Roles.MayControl(c.SquadId, s.MemberKey);
    }

    /// <summary>
    /// Which part of <see cref="MayDrive"/> fails, for the log.
    /// </summary>
    static string Why(World world, int seat, CharacterId id)
    {
        if (world.Players.Seat(seat) is not { } s) return "no such seat";
        if (!world.Characters.TryResolveNext(id, out int slot)) return "character not resolved";
        if (world.Characters.Cold(slot) is not { } c) return "no character in slot";
        return $"isPlayer={c.IsPlayer} charFaction={c.Faction} seatFaction={s.Faction.Index} exists={s.Faction.Exists} squad={c.SquadId} " +
               $"mayControl={s.Faction.Roles.MayControl(c.SquadId, s.MemberKey)}";
    }

    /// <summary>
    /// Whether a world takes a command of the mod's from another machine (<c>RegisterCommand</c>'s check): the seat may drive the character, and the
    /// values are ones the mod's own settings and keys can make.
    /// </summary>
    public static bool Allow(World world, SimCommand command) => command switch
    {
        ControlCommand c => (c.Character.IsNone || MayDrive(world, c.Seat, c.Character)) && Sound(c.Tuning),
        SteerCommand c => MayDrive(world, c.Seat, c.Character) && float.IsFinite(c.Direction.X) && float.IsFinite(c.Direction.Y)
            && c.Direction.LengthSquared() <= 1.01f && c.Mode is null or < Simulation.Movement.SpeedMode.Count
            // The pilot wraps its yaw into -pi..pi; NaN and infinity fail too.
            && MathF.Abs(c.FaceYaw) <= MathF.PI + 0.01f,
        CombatPress c => MayDrive(world, c.Seat, c.Character) && Enum.IsDefined(c.Kind) && c.Direction is >= 0 and <= 4,
        StanceCommand c => MayDrive(world, c.Seat, c.Character),
        SwapWeaponCommand c => MayDrive(world, c.Seat, c.Character),
        _ => false,
    };

    /// <summary>
    /// Tuning inside the ranges of the settings page (<see cref="ControlSettings"/>), so a client cannot send a faster walk than its menu allows.
    /// </summary>
    static bool Sound(Tuning t)
    {
        // Each value against its own row's [Setting(Min, Max)], so the settings page stays the one place that says them.
        static bool In(string row, double value) =>
            Attribute.GetCustomAttribute(typeof(ControlSettings).GetProperty(row)!, typeof(Modding.SettingAttribute)) is Modding.SettingAttribute range
            && value >= range.Min && value <= range.Max;

        return In(nameof(ControlSettings.SpeedMult), t.SpeedMult) && In(nameof(ControlSettings.DodgeSkillBonus), t.DodgeSkillBonus)
            && In(nameof(ControlSettings.AttackWindowMs), t.AttackWindowMs) && In(nameof(ControlSettings.AttackApproachMs), t.AttackApproachMs)
            && In(nameof(ControlSettings.AttackRecoveryMs), t.AttackRecoveryMs) && In(nameof(ControlSettings.BlockCooldownMs), t.BlockCooldownMs)
            && In(nameof(ControlSettings.PerfectBlockWindowMs), t.PerfectBlockWindowMs)
            && In(nameof(ControlSettings.PerfectBlockRewardMs), t.PerfectBlockRewardMs)
            && In(nameof(ControlSettings.DodgeWindowMs), t.DodgeWindowMs) && In(nameof(ControlSettings.DodgeCooldownMs), t.DodgeCooldownMs)
            && In(nameof(ControlSettings.DodgeRecoveryMs), t.DodgeRecoveryMs);
    }
}

/// <summary>
/// What one driver shows its player: the driven character and the seat driving it, the perfect-block reward, whether a wanted step is blocked, and the last perfect block.
/// </summary>
public readonly record struct DriverView(CharacterId Character, bool RewardShown, bool Stuck, long LastPerfect, int Seat);

/// <summary>
/// The snapshot extra of <see cref="ControlSystem"/> (every driver; each player's game reads its own character's), sent to joined players.
/// </summary>
public sealed record DriverViews(IReadOnlyList<DriverView> Views)
{
    public DriverView? Of(CharacterId character)
    {
        foreach (var v in Views)
            if (v.Character == character) return v;

        return null;
    }
}
