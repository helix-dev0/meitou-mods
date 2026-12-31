using System.Numerics;
using Meitou.Modding;
using Meitou.Simulation;

namespace Meitou.DirectControl;

/// <summary>
/// MP fork: the <c>dc</c> console command, a test and diagnosis aid. It drives the same path as the keys (Shift+V, WASD), so a game without a
/// keyboard (Meitou's control channel, a headless test) can check direct control end to end, and it reports what the pilot and the server think.
/// </summary>
sealed partial class Pilot
{
    /// <summary>
    /// A held move from the console (forward, right; each -1..1), added to the WASD keys until set back to zero.
    /// </summary>
    Vector2 _testHold;

    /// <summary>
    /// The block the console holds, as its <see cref="_blockSince"/>: <c>ClassicKeys</c> keeps it without the key down, still no longer than the
    /// longest held block. A later block does not match it, so nothing has to clear it.
    /// </summary>
    double _testBlock = -1;

    /// <summary>
    /// How many control ticks ran (the dc state line shows it: zero means the input hook is not reached).
    /// </summary>
    public long ControlTicks;

    public void AddTestCommand() => context.AddConsoleCommand("dc",
        "dc on [c:slot.gen] [force] | dc look <c:slot.gen> | dc walk <forward> <right> | dc off | dc state | dc squads | dc control <squad id> <seat> on|off | "
        + "dc manual on|off | dc press attack|dodge|block|blockup [direction 0-4] | dc stance sheathed|drawn | dc swap | dc bed | dc target c:slot.gen|none",
        "Direct Control (MP): turn on as Shift+V does (on the selected or the given character), hold a WASD move, turn off, show the state, "
        + "or fight as the manual combat keys do.",
        Console);

    string Console(ConsoleCommandContext c)
    {
        const string NotOn = "direct control is off";
        var args = c.Arguments;
        string verb = args.Count > 0 ? args[0] : "state";
        switch (verb)
        {
            case "on":
            {
                var id = args.Count > 1 && Parse(args[1]) is { } given ? given : c.Selected.Count > 0 ? c.Selected[0] : CharacterId.None;
                bool force = args.Count > 2 && args[2] == "force"; // skip this game's own check: the server's must refuse then
                if (HostAccess.Find(c.Snapshot, id) is not { } ch || !force && !Fit(c.Snapshot, ch)) return $"no controllable character {Show(id)}";
                if (On) TurnOff();
                Manual = !settings.Classic;
                TurnOn(ch.Id);
                return $"on {Show(ch.Id)} {ch.Name}";
            }
            case "walk" when args.Count >= 3 && float.TryParse(args[1], System.Globalization.CultureInfo.InvariantCulture, out float f)
                                             && float.TryParse(args[2], System.Globalization.CultureInfo.InvariantCulture, out float r):
                _testHold = new Vector2(Math.Clamp(f, -1, 1), Math.Clamp(r, -1, 1));
                return $"hold forward {_testHold.X} right {_testHold.Y}";
            case "squads":
                return string.Join("; ", c.Snapshot.PlayerSquads.Select(q =>
                    $"{q.Id} {q.Name} [{string.Join(",", q.Members.Select(Show))}] controllers={(q.Controllers is null ? "all" : string.Join(",", q.Controllers))} offline={q.OfflineControllers}"));
            case "control" when args.Count >= 4 && int.TryParse(args[1], out int squad) && int.TryParse(args[2], out int seat):
                context.Enqueue(new Meitou.Simulation.Factions.SquadControlCommand(squad, seat, args[3] == "on") { Tick = context.Tick });
                return $"squad {squad} seat {seat} {args[3]} sent";
            case "look" when args.Count >= 2: // the camera goes to a character, as a double click on its portrait sends it (PlayerInterface.CentreOn)
                if (Parse(args[1]) is not { } seen || HostAccess.Find(c.Snapshot, seen) is null) return $"no character {args[1]}";
                HostAccess.Follow = seen;
                return $"camera on {Show(seen)}";
            case "off":
                _testHold = Vector2.Zero;
                TurnOff();
                return "off";
            case "manual" when args.Count >= 2 && args[1] is "on" or "off":
                if (!On) return NotOn;
                if (Manual != (args[1] == "on")) ToggleManual();
                return $"manual={Manual}";
            case "press" when args.Count >= 2:
            {
                int direction = 0;
                if (args.Count > 2 && (!int.TryParse(args[2], out direction) || direction is < 0 or > 4)) return "the direction is 0..4";
                if (!On || !Manual || HostAccess.Find(c.Snapshot, Controlled) is not { } fighter) return "direct control or manual combat is off";
                return Press(fighter, args[1], direction);
            }
            case "stance" when args.Count >= 2 && args[1] is "sheathed" or "drawn":
                if (!On) return NotOn;
                Send(new StanceCommand(Controlled, args[1] == "sheathed") { Tick = Now });
                return $"stance {args[1]} sent";
            case "swap":
                if (!On) return NotOn;
                Send(new SwapWeaponCommand(Controlled) { Tick = Now });
                return "swap sent";
            case "bed": // the right click's order on the nearest bed: a character in one is "stuck" when it wants to step
            {
                if (!On || HostAccess.Find(c.Snapshot, Controlled) is not { } sleeper) return NotOn;
                if (c.Snapshot.Beds.MinBy(b => Vector3.DistanceSquared(b.Position, sleeper.Position)) is not { } bed) return "no bed";
                Send(new Meitou.Simulation.Locks.UseBedOrder([Controlled], bed.Id) { Tick = Now });
                return $"bed {bed.Id} {Vector3.Distance(bed.Position, sleeper.Position):F0} away";
            }
            case "target" when args.Count >= 2:
                if (!On) return NotOn;
                if (args[1] == "none") _lock = CharacterId.None;
                else if (Parse(args[1]) is { } aimed && HostAccess.Find(c.Snapshot, aimed) is not null) _lock = aimed;
                else return $"no character {args[1]}";
                return $"target {Show(_lock)}";
            default:
            {
                var me = On ? HostAccess.Find(c.Snapshot, Controlled) : null;
                var view = c.Snapshot.Extra<DriverViews>();
                return $"ticks={ControlTicks} on={On} controlled={Show(Controlled)} manual={Manual} view={View} hold={_testHold.X},{_testHold.Y} " +
                       $"pos={(me is null ? "-" : $"{me.Position.X:F0},{me.Position.Z:F0}")} session={HostAccess.Session?.GetType().Name ?? "none"} " +
                       $"server-drivers={view?.Views.Count ?? 0} mine={(view?.Of(Controlled) is { } v ? $"stuck={v.Stuck} reward={v.RewardShown}" : "-")} " +
                       $"tick={c.Snapshot.Tick} block={_blockSince >= 0} drawn={me?.WeaponDrawn.ToString() ?? "-"} " +
                       $"backdrawn={me?.BackDrawn.ToString() ?? "-"} orders={me?.Orders.ToString().Replace(" ", "") ?? "-"} " +
                       $"lastperfect={HostState.LastPerfect} seat={c.Snapshot.Viewer.SeatId} follow={(HostAccess.Follow is { } f ? Show(f) : "none")}";
            }
        }
    }

    /// <summary>
    /// A manual combat key from the console, through what the key calls.
    /// </summary>
    string Press(CharacterSnapshot me, string press, int direction)
    {
        switch (press)
        {
            case "attack":
                bool ready = _clock >= _attackReady;
                Attack(me, direction);
                return ready ? $"attack {direction}" : "attack not ready";
            case "dodge":
                Send(new CombatPress(me.Id, PressKind.Dodge) { Tick = Now });
                return "dodge";
            case "block":
                if (_blockSince >= 0) return "block already held";
                BlockDown(me, direction);
                if (_blockSince < 0) return "block not ready";
                _testBlock = _blockSince;
                return $"block {direction}";
            case "blockup":
                if (_blockSince < 0) return "block not held";
                BlockUp(me);
                return "blockup";
            default:
                return "dc press attack|dodge|block|blockup [direction 0-4]";
        }
    }

    static CharacterId? Parse(string s)
    {
        var parts = s.StartsWith("c:", StringComparison.Ordinal) ? s[2..].Split('.') : [];
        return parts.Length == 2 && int.TryParse(parts[0], out int slot) && int.TryParse(parts[1], out int gen) ? new CharacterId(slot, gen) : null;
    }

    static string Show(CharacterId id) => id.IsNone ? "none" : $"c:{id.Slot}.{id.Generation}";
}
