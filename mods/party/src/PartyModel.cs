using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace Party;

/// <summary>What the party window and the HUD dock remember for this player.</summary>
sealed class WindowSettings
{
    [Setting("Show the party window", Hint = "Also: Ctrl+P")]
    public bool Open { get; set; } = true;

    [Setting("Collapse it to its title")]
    public bool Collapsed { get; set; }

    [Setting("Squad bar: also show clanmates' private squads", Hint = "Off: only the squads you control. The party window shows your clanmates either way")]
    public bool OthersTabs { get; set; }

    [Setting("Window place, across", Min = -4000, Max = 4000, Hint = "The classic interface's window; set by dragging it")]
    public int X { get; set; }

    [Setting("Window place, down", Min = -4000, Max = 4000, Hint = "The classic interface's window; set by dragging it")]
    public int Y { get; set; }
}

/// <summary>
/// What both looks of the party window show and do: <see cref="PartyDock"/> in the Meitou interface, <see cref="PartyWindow"/> in the classic one. Used
/// on the interface's thread from the snapshot alone.
/// </summary>
sealed class PartyModel
{
    const long DoubleClickMs = 400, ConfirmMs = 4000;

    readonly ModContext _context;
    readonly ModSettingsGroup _group;
    readonly HashSet<string> _open = [];

    CharacterId _clicked = CharacterId.None;
    long _clickedAt;
    string _asked = "";
    long _askedAt;
    WorldSnapshot? _for;
    readonly Dictionary<CharacterId, CharacterSnapshot> _characters = [];
    PartyView? _party;

    public PartyModel(ModContext context)
    {
        _context = context;
        _group = context.AddSettings(Settings);
    }

    public WindowSettings Settings { get; } = new();

    public void Toggle() => Keep(nameof(WindowSettings.Open), !Settings.Open);

    public void Collapse() => Keep(nameof(WindowSettings.Collapsed), !Settings.Collapsed);

    public void Keep(string key, object value) => _group.Settings.First(s => s.Key == key).Set(value);

    public bool IsOpen(string key) => _open.Contains(key);

    public CharacterSnapshot? Character(CharacterId id) => _characters.GetValueOrDefault(id);

    /// <summary>The player's main and private squads; null without either.</summary>
    public (CharacterSnapshot Main, IReadOnlyList<int> Squads)? PartyOf(SeatListing mate)
    {
        var party = _party?.Members.FirstOrDefault(m => m.Seat == mate.Seat) ?? default;
        return party.Squads is not null && Character(party.Main) is { } main ? (main, [.. party.Squads]) : null;
    }

    /// <summary>The other characters of a clanmate's private squads.</summary>
    public List<CharacterSnapshot> Others(WorldSnapshot snapshot, CharacterSnapshot main, IReadOnlyList<int> squads) =>
        [.. snapshot.PlayerSquads.Where(q => squads.Contains(q.Id)).SelectMany(q => q.Members).Where(id => id != main.Id).Select(Character).OfType<CharacterSnapshot>()];

    /// <summary>The viewer's own main.</summary>
    public CharacterId MyMain(WorldSnapshot snapshot) =>
        _party?.Members.FirstOrDefault(m => m.Seat == snapshot.Viewer.SeatId).Main ?? CharacterId.None;

    public static string NameOf(CharacterSnapshot main, SeatListing mate) => main.Name == mate.Name ? main.Name : $"{main.Name} ({mate.Name})";

    /// <summary>One line for the collapsed window: the first online clanmate in trouble, else how many are online.</summary>
    public (string Text, bool Bad) Summary(WorldSnapshot snapshot)
    {
        int online = 0;
        foreach (var mate in Clanmates(snapshot))
        {
            if (mate.Away) continue;

            online++;
            if (PartyOf(mate) is { } party && StatusOf(party.Main) is { Bad: true } status) return ($"{Short(party.Main.Name, 16)}: {status.Text}", true);
        }
        return (online == 0 ? "nobody online" : $"{online} online", false);
    }

    public static string RuleOf(WorldSnapshot snapshot, SquadView squad) =>
        squad.Controllers is null ? "stays while anyone is on" : OnlyMine(snapshot, squad) ? "leaves with you" : "leaves with its players";

    public void SetMain(CharacterId id) => _context.Enqueue(new MainCommand(id) { Tick = _context.Tick });

    public void Read(WorldSnapshot snapshot)
    {
        if (ReferenceEquals(_for, snapshot)) return;

        _for = snapshot;
        _party = snapshot.Extras.OfType<PartyView>().FirstOrDefault();
        _characters.Clear();
        foreach (var c in snapshot.Characters)
        {
            if (c.IsPlayer) _characters[c.Id] = c;
        }
    }

    /// <summary>The other players of the viewer's clan.</summary>
    public static IEnumerable<SeatListing> Clanmates(WorldSnapshot snapshot) =>
        snapshot.Players.Where(p => p.Faction == snapshot.Viewer.Faction && p.Seat != snapshot.Viewer.SeatId && p.PlayerName is not null);

    /// <summary>Whether the clan's owner stepped back from a squad in Meitou's own Squads tab; missing before Meitou 0.57.0.</summary>
    static readonly Func<SquadView, bool>? OwnerSteppedBack =
        typeof(SquadView).GetProperty("OwnerSteppedBack")?.GetGetMethod()?.CreateDelegate<Func<SquadView, bool>>();

    /// <summary>Whether the whole clan controls the squad, its owner too.</summary>
    public static bool Shared(SquadView squad) => squad.Controllers is null && OwnerSteppedBack?.Invoke(squad) != true;

    /// <summary>Whether that player of the clan controls the squad.</summary>
    public static bool Controls(SquadView squad, SeatListing player) => squad.ControlledBy(player.Seat, player.Role == FactionRole.Owner);

    public static bool Mine(WorldSnapshot snapshot, SquadView squad) =>
        squad.ControlledBy(snapshot.Viewer.SeatId, snapshot.Players.Any(p => p.Seat == snapshot.Viewer.SeatId && p.Role == FactionRole.Owner));

    public static (string Text, bool Bad) StatusOf(CharacterSnapshot c) => c.Body switch
    {
        null => ("", false),
        { Dead: true } => ("Dead", true),
        { BeingEaten: true } => ("Being eaten", true),
        { Unconscious: true } or { Coma: true } => ("Unconscious", true),
        _ when !c.CarriedBy.IsNone => ("Carried", true),
        _ when c.CombatMode => ("Fighting", true),
        { Bleeding: > 0.001f } => ("Bleeding", true),
        { NeedsAid: true } or { NeedsSplint: true } => ("Injured", true),
        _ when c.InBed => ("Resting", false),
        _ => ("Healthy", false),
    };

    /// <summary>The worst of the body parts and the blood, 0 to 1.</summary>
    public static float HealthOf(CharacterSnapshot c) => c.Body is not { } b ? 1
        : b.Dead ? 0 : Math.Clamp(Math.Min(float.IsNaN(b.WorstPart) ? 1 : b.WorstPart, b.Blood), 0, 1);

    public static string Short(string text, int most) => text.Length > most ? text[..(most - 1)] + "…" : text;

    public void Turn(string key)
    {
        if (!_open.Remove(key)) _open.Add(key);
    }

    /// <summary>
    /// Giving others control takes two clicks: the first one asks (true while it does), a second one within a few seconds does it. Taking it back is
    /// done at once.
    /// </summary>
    public bool Asking(string what) => _asked == what && Environment.TickCount64 - _askedAt < ConfirmMs;

    public void Confirm(string what, Action act)
    {
        bool sure = Asking(what);
        (_asked, _askedAt) = (sure ? "" : what, Environment.TickCount64);
        if (sure) act();
    }

    public static bool OnlyMine(WorldSnapshot snapshot, SquadView squad) =>
        squad.OfflineControllers == 0 && squad.Controllers is { } list && list.All(seat => seat == snapshot.Viewer.SeatId);

    public void Send(SquadView squad, Access access, int member = -1) =>
        _context.Enqueue(new SquadAccessCommand(squad.Id, access, member) { Tick = _context.Tick });

    public void Send(SimCommand command) => _context.Enqueue(command);

    /// <summary>Whether the player has someone selected who could follow <paramref name="target"/>.</summary>
    public bool CanSendAfter(CharacterId target)
    {
        foreach (var c in _characters.Values)
            if (c.Selected && c.Id != target) return true;
        return false;
    }

    public static string AfterTip(CharacterSnapshot target, bool can) =>
        can ? $"Your selected characters follow {target.Name}" : $"Select a character first to have them follow {target.Name}";

    /// <summary>The game's own Follow order, to everyone the player has selected: until a move order, Stop or a fight ends it.</summary>
    public void SendAfter(CharacterId target) => _context.Enqueue(new FollowOrder([], target) { Tick = _context.Tick });

    /// <summary>The first click shows the character; a second one right after goes there and follows, or stops following.</summary>
    public void Click(CharacterId id)
    {
        long now = Environment.TickCount64;
        bool twice = id == _clicked && now - _clickedAt < DoubleClickMs;
        (_clicked, _clickedAt) = (twice ? CharacterId.None : id, now);
        if (!twice) Look(id);
        else if (Host.Following == id) Host.StopFollowing();
        else Host.Follow(id);
    }

    public void Look(CharacterId id)
    {
        if (!Host.Inspect(id)) _context.Enqueue(new InspectCommand(id) { Tick = _context.Tick });
    }
}
