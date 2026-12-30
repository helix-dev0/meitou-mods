using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;

namespace Foreman.Core;

/// <summary>
/// What the window reads and sends, on the interface's thread, from the snapshot alone. Call <see cref="Read"/> first in every frame; it does nothing until
/// there is a new snapshot. A change shows when the server has made it, so nothing is guessed here.
/// </summary>
sealed class ClientModel(ModContext context)
{
    readonly Dictionary<CharacterId, CharacterSnapshot> _characters = [];
    readonly Dictionary<CharacterId, PersonRow> _people = [];
    readonly Dictionary<int, SquadRow> _rows = [];
    WorldSnapshot? _for;

    /// <summary>The viewer's own clan.</summary>
    public ClanView Clan { get; private set; } = ClanView.Empty;
    /// <summary>The squads the viewer controls, in the tabs' order: the only ones to show.</summary>
    public IReadOnlyList<SquadView> Squads { get; private set; } = [];
    /// <summary>Whether the server runs Foreman and has sent something.</summary>
    public bool Connected { get; private set; }

    public void Read(WorldSnapshot snapshot)
    {
        if (ReferenceEquals(_for, snapshot)) return;

        _for = snapshot;
        var view = snapshot.Extras.OfType<ForemanView>().FirstOrDefault();
        Connected = view is not null;
        var clan = view?.Clans.FirstOrDefault(c => c.Faction == snapshot.Viewer.Faction) ?? ClanView.Empty;
        if (!ReferenceEquals(clan, Clan))
        {
            Clan = clan;
            _people.Clear();
            foreach (var row in clan.People) _people[row.Id] = row;
            _rows.Clear();
            foreach (var row in clan.Squads) _rows[row.Squad] = row;
        }
        bool owner = snapshot.Players.Any(p => p.Seat == snapshot.Viewer.SeatId && p.Role == FactionRole.Owner);
        Squads = [.. snapshot.PlayerSquads.Where(s => s.ControlledBy(snapshot.Viewer.SeatId, owner))];
        _characters.Clear();
        foreach (var c in snapshot.Characters)
            if (c.IsPlayer) _characters[c.Id] = c;
    }

    /// <summary>The game's own view of someone: name, skills, health, task, job list.</summary>
    public CharacterSnapshot? Character(CharacterId id) => _characters.GetValueOrDefault(id);
    /// <summary>Their row of the grid; null when their squad is not ticked.</summary>
    public PersonRow? Person(CharacterId id) => _people.GetValueOrDefault(id);
    /// <summary>Null: neither ticked nor run by the AI.</summary>
    public SquadRow? Row(int squad) => _rows.GetValueOrDefault(squad);
    /// <summary>The outfit someone wears after all: their own or their squad's; null for none.</summary>
    public Outfit? OutfitOf(PersonRow person) =>
        (person.Outfit == Outfit.AsSquad ? Row(person.Squad)?.Outfit ?? Outfit.None : person.Outfit) is var id && id > 0 ? Clan.Outfits.FirstOrDefault(o => o.Id == id) : null;

    /// <summary>For the commands: <c>model.Send(new ManageSquad(id, true) { Tick = model.Tick })</c>.</summary>
    public long Tick => context.Tick;

    public void Send(ForemanCommand command) => context.Enqueue(command);
}
