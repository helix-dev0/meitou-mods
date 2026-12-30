using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace Party;

/// <summary>
/// The server's side: applies the players' changes to control lists and mains, and publishes who is who. It keeps no state of its own: lists are
/// Meitou's (saved and hashed with the clan's roles), a main is a character tag holding its player's member key (saved and hashed with the characters).
/// </summary>
sealed class PartySystem(string mod) : IWorldReady, ISnapshotSource
{
    /// <summary>How often the clans' members are looked at, in ticks.</summary>
    const int MembersEvery = 15;

    public void Ready(World world, bool fromSave) => LookAtMembers(world);

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        if (world.Tick % MembersEvery == 0) LookAtMembers(world);
        foreach (var command in commands)
        {
            if (command is SquadAccessCommand access) Apply(world, access);
            else if (command is MainCommand main) Apply(world, main);
        }
    }

    static void LookAtMembers(World world)
    {
        foreach (var faction in world.Players.Factions) OwnerPatch.SetMembers(faction.Roles, ControlLists.MembersOf(world, faction));
    }

    #region Control lists

    /// <summary>Whether the seat may change the squad: one of its clan's that it controls.</summary>
    public static bool Allows(World world, SquadAccessCommand command) =>
        world.Players.SeatOf(command) is { Faction.Exists: true } seat && world.Squads.Find(command.Squad) is { } squad
        && squad.Faction == seat.Faction.Index && seat.Faction.Roles.MayControl(squad.Id, seat.MemberKey);

    static void Apply(World world, SquadAccessCommand command)
    {
        if (!Allows(world, command))
        {
            world.Post(command, "You do not control that squad.");
            return;
        }

        var seat = world.Players.SeatOf(command)!;
        var faction = seat.Faction;
        var squad = world.Squads.Find(command.Squad)!;
        var other = world.Players.Seat(command.Member) is { } named && named.Faction == faction ? named : null;
        var members = ControlLists.MembersOf(world, faction);
        // An empty list is an owner-only squad, and one naming nobody of the clan falls back to the owner: name them before adding to it.
        var now = faction.Roles.ControllersOf(squad.Id)?.Where(members.Contains).ToList();
        if (now is { Count: 0 } && faction.Roles.Owner is { } owner) now.Add(owner);
        // An owner who stepped back in Meitou's own Squads tab controls nothing whatever the list says, until they or a clanmate undo it.
        bool steppedBack = ControlLists.OwnerSteppedBack(faction.Roles, squad.Id);
        bool ownerBack = steppedBack && other?.MemberKey == faction.Roles.Owner;

        List<string>? next;
        bool listAlone = ownerBack || command.Access is Access.Private or Access.Shared;
        string said;
        switch (command.Access)
        {
            case Access.Private:
                (next, said) = ([seat.MemberKey], $"{seat.Name} made {squad.Name} private.");
                break;
            case Access.Shared:
                (next, said) = (null, $"{seat.Name} shared {squad.Name} with the clan.");
                break;
            case Access.Allow when other is not null && (ownerBack || now is not null && !now.Contains(other.MemberKey)):
                (next, said) = (now is null || now.Contains(other.MemberKey) ? now : [.. now, other.MemberKey], $"{seat.Name} let {other.Name} control {squad.Name}.");
                break;
            case Access.Deny when other is not null && !ownerBack && (now ?? [.. members]).Contains(other.MemberKey):
                next = [.. (now ?? [.. members]).Where(k => k != other.MemberKey)];
                said = $"{other.Name} no longer controls {squad.Name}.";
                break;
            default:
                return;
        }

        if ((next ?? [.. members]).All(k => steppedBack && !listAlone && k == faction.Roles.Owner))
        {
            world.Post(command, "Someone must control the squad.");
            return;
        }

        if (next is not null && members.All(next.Contains)) next = null;
        if (ControlLists.Set(world, faction, squad, next, listAlone)) world.Post(faction, said);
    }

    #endregion

    #region Mains

    /// <summary>Whether the seat may make the character its main: one of its clan's in a squad it controls.</summary>
    public static bool Allows(World world, MainCommand command) =>
        world.Players.SeatOf(command) is { Faction.Exists: true } seat && world.Characters.TryResolveNext(command.Character, out int slot)
        && world.Characters.Cold(slot) is { IsPlayer: true } c && c.Faction == seat.Faction.Index
        && seat.Faction.Roles.MayControl(c.SquadId, seat.MemberKey);

    void Apply(World world, MainCommand command)
    {
        if (!Allows(world, command)) return;

        string key = world.Players.SeatOf(command)!.MemberKey;
        if (world.CharacterTags.Find(mod, key) is { IsNone: false } before) world.CharacterTags.Set(before, mod, null);
        world.CharacterTags.Set(command.Character, mod, key);
    }

    /// <summary>The character tagged as the player's main, while they control its squad; else the first member of their first private squad.</summary>
    CharacterId MainOf(World world, PlayerSeat seat, List<Squad> squads)
    {
        var tagged = world.CharacterTags.Find(mod, seat.MemberKey);
        bool theirs = !tagged.IsNone && world.Squads.All.Any(s => s.Faction == seat.Faction.Index && s.Members.Contains(tagged)
            && seat.Faction.Roles.MayControl(s.Id, seat.MemberKey));
        return theirs ? tagged : squads.FirstOrDefault(s => s.Members.Count > 0)?.Members[0] ?? CharacterId.None;
    }

    #endregion

    public object? Publish(World world)
    {
        var members = new List<PartyMember>();
        foreach (var seat in world.Players.Seats)
        {
            if (!seat.Faction.Exists || seat.Id == 0 && world.Settings.Server is not null) continue;

            var squads = SquadsOf(world, seat);
            members.Add(new(seat.Id, MainOf(world, seat, squads), [.. squads.Select(s => s.Id)]));
        }
        return new PartyView(members);
    }

    /// <summary>The squads whose list names the player (an owner-only squad: the owner's), none the owner stepped back from, the ones nobody else is on first.</summary>
    static List<Squad> SquadsOf(World world, PlayerSeat seat)
    {
        var roles = seat.Faction.Roles;
        return [.. world.Squads.All.Where(s => s.Faction == seat.Faction.Index
                && roles.ControllersOf(s.Id) is { } list && (list.Contains(seat.MemberKey) || list.Count == 0 && roles.Owner == seat.MemberKey)
                && roles.MayControl(s.Id, seat.MemberKey))
            .OrderBy(s => roles.ControllersOf(s.Id)!.Count).ThenBy(s => s.Id)];
    }
}
