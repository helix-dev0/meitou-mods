using System.Globalization;
using Meitou.Modding;
using Meitou.Simulation;

namespace Party;

/// <summary>The console's way to everything the window does, for tests and diagnosis. It leaves every check to the server.</summary>
sealed class PartyConsole(PartyModel model)
{
    public const string Usage = "party | party private|shared <squad> | party allow|deny <squad> <seat> | party main|look|follow|after <slot.gen> | party stop|window|collapse";

    public string Run(ConsoleCommandContext c)
    {
        var args = c.Arguments;
        switch (args.Count > 0 ? args[0] : "")
        {
            case "":
                return State(c.Snapshot);
            case "window":
                model.Toggle();
                return model.Settings.Open ? "open" : "closed";
            case "collapse":
                model.Collapse();
                return model.Settings.Collapsed ? "collapsed" : "expanded";
            case "stop":
                Host.StopFollowing();
                return "stopped";
            case "private" or "shared" or "allow" or "deny" when args.Count > 1 && int.TryParse(args[1], out int squad):
                int seat = args.Count > 2 && int.TryParse(args[2], out int given) ? given : -1;
                model.Send(new SquadAccessCommand(squad, Enum.Parse<Access>(args[0], true), seat) { Tick = c.Tick });
                return $"{args[0]} squad {squad} sent";
            case "main" when Id(args) is { } id:
                model.Send(new MainCommand(id) { Tick = c.Tick });
                return "main sent";
            case "look" when Id(args) is { } id:
                model.Look(id);
                return "shown";
            case "follow" when Id(args) is { } id:
                return Host.Follow(id) ? "following" : "cannot follow";
            case "after" when Id(args) is { } id:
                model.SendAfter(id);
                return "follow order sent";
            default:
                return Usage;
        }
    }

    static CharacterId? Id(IReadOnlyList<string> args)
    {
        if (args.Count < 2 || args[1].Replace("c:", "").Split('.') is not [var slot, var generation]) return null;
        return int.TryParse(slot, CultureInfo.InvariantCulture, out int s) && int.TryParse(generation, CultureInfo.InvariantCulture, out int g)
            ? new CharacterId(s, g) : null;
    }

    static string Show(CharacterId id) => id.IsNone ? "none" : $"{id.Slot}.{id.Generation}";

    static string State(WorldSnapshot snapshot)
    {
        var party = snapshot.Extras.OfType<PartyView>().FirstOrDefault();
        var byId = snapshot.Characters.Where(c => c.IsPlayer).ToDictionary(c => c.Id);
        string players = string.Join(" ", snapshot.Players.Where(p => p.Faction == snapshot.Viewer.Faction).Select(p =>
        {
            var m = party?.Members.FirstOrDefault(m => m.Seat == p.Seat) ?? default;
            return $"[{p.Seat} {p.Name} {p.Role}{(p.Away ? " away" : "")} main={(m.Squads is null ? "?" : Show(m.Main))} squads={string.Join(",", m.Squads ?? [])}]";
        }));
        string Controlling(SquadView squad) =>
            string.Join(",", snapshot.Players.Where(p => p.Faction == snapshot.Viewer.Faction && PartyModel.Controls(squad, p)).Select(p => p.Seat).Order());
        string squads = string.Join(" ", snapshot.PlayerSquads.Select(q =>
            $"[{q.Id} {q.Name} may={Controlling(q)} shared={PartyModel.Shared(q)} members={string.Join(",", q.Members.Select(id => Show(id) + (byId.GetValueOrDefault(id)?.Body is { } b ? $"/{b.WorstPart:0.00}" : "")))}"
            + $" list={(q.Controllers is null ? "open" : string.Join(",", q.Controllers))}+{q.OfflineControllers}]"));
        var shown = snapshot.Characters.Where(c => c.Inspected || c.Selected).Select(c =>
            $"{Show(c.Id)}{(c.Selected ? " selected" : "")}{(c.Inspected ? " inspected" : "")} skills={c.Skills is not null} parts={c.HealthParts.Count}");
        return $"me={snapshot.Viewer.SeatId} players={players} squads={squads} shown=[{string.Join("; ", shown)}] following={(Host.Following is { } f ? Show(f) : "none")}";
    }
}
