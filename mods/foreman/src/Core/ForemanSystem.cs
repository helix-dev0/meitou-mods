using Foreman.Gear;
using Foreman.Work;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace Foreman.Core;

/// <summary>The simulation side: takes the players' commands, keeps the roster, runs the gear and the work side, saves, hashes and publishes.</summary>
sealed partial class ForemanSystem : IPausedCommandHandler, IStateHashed, ISnapshotSource, Meitou.Modding.IModSaveData
{
    /// <summary>How often the roster is looked at and the two sides get their step: three times a second at 30 ticks.</summary>
    public const int StepTicks = 10;
    /// <summary>Game hours between two looks of Optimize while it is switched on.</summary>
    public const double AutoHours = 1;
    const int PruneTicks = StepTicks * 5400;

    readonly string _mod;
    readonly ForemanState _state = new();
    readonly IWork _work;
    readonly IGear _gear;
    readonly IClean _clean;
    readonly Roster _roster;
    ForemanView? _view;
    /// <summary>The save's data as it was, when this build could not read it: Foreman does nothing then, and saves those bytes again.</summary>
    byte[]? _unread;
    bool _told;
    const string Unread = "Taskmaster could not read its data in this save (a newer version, or damaged). It does nothing and keeps the data as it is.";

    public ForemanSystem(string mod, PopulationData data, IWork work, IGear gear, IClean clean)
    {
        (_mod, _work, _gear, _clean) = (mod, work, gear, clean);
        _roster = new Roster(mod, data, _state, work, gear, clean);
    }

    /// <summary>Commands are applied at once, paused or not, with the roster brought up to date; what follows from them is planned in the next step.</summary>
    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        bool any = false;
        foreach (var command in commands)
        {
            if (_unread is not null)
            {
                if (command is ForemanCommand) world.Post(command, Unread);
                continue;
            }
            if (command is StopCommand stop)
            {
                if (!any) _roster.Sync(world);
                any = true;
                foreach (var id in world.Ordered(stop, stop.Characters))
                    foreach (var crew in _roster.Crews)
                        if (crew.Workers.FirstOrDefault(w => w.Id == id) is { } worker)
                        {
                            _gear.Stopped(world, worker);
                            _clean.Stopped(world, worker);
                        }
                continue;
            }
            if (command is not ForemanCommand asked) continue;
            if (!any) _roster.Sync(world);
            any = true;
            Apply(world, asked);
            _roster.Sync(world);
        }
        if (any) _view = null;
    }

    public void SlowWorld(World world)
    {
        if (world.Tick % StepTicks != 0) return;
        if (_unread is not null)
        {
            // Once, when there is somebody to hear it.
            if (!_told && (!world.IsMultiplayer || world.Players.AnyPresent()))
            {
                _told = true;
                world.PostAll(Unread);
            }
            return;
        }

        if (world.Tick % PruneTicks == 0) _roster.Prune(world);
        _roster.Sync(world);
        foreach (var crew in _roster.Crews)
        {
            Look(world, crew);
            _work.Watch(world, crew, worker =>
            {
                _gear.Alarm(world, worker);
                _clean.Alarm(world, worker);
            });
            _gear.Step(world, crew);
            _clean.Step(world, crew);
            _work.Step(world, crew);
        }
        _view = null;
    }

    #region Commands

    void Apply(World world, ForemanCommand command)
    {
        // The server's check; what a window offers does not matter.
        if (world.Players.SeatOf(command) is not { Faction: { Exists: true } faction } seat) return;

        var clan = _state.Of(_roster.KeyOf(faction));
        switch (command)
        {
            case ManageSquad c:
                if (SquadOf(world, seat, c.Squad) is not { } squad) world.Post(command, "You do not control that squad.");
                else if (c.Managed && squad.Autonomous) world.Post(command, $"{squad.Name} is run by Squad Autonomy.");
                else if (c.Managed != Ticks.Of(squad, _mod) is not null)
                {
                    Ticks.Set(squad, _mod, c.Managed ? Outfit.None : null);
                    if (c.Managed) Join(world, seat, clan, squad);
                }
                break;
            case SquadOutfit c:
                if (SquadOf(world, seat, c.Squad) is not { } dressed) world.Post(command, "You do not control that squad.");
                else if (Ticks.Of(dressed, _mod) is not null && (c.Outfit == Outfit.None || clan.Outfits.ContainsKey(c.Outfit)))
                {
                    Ticks.Set(dressed, _mod, c.Outfit);
                    clan.GearDue = true;
                }
                break;
            case ExcludePeople c:
                foreach (var (_, person) in People(world, command, seat, clan, c.People)) person.Excluded = c.Excluded;
                break;
            case SetPriority c:
                foreach (var (id, person) in People(world, command, seat, clan, c.People))
                {
                    if (person.Priorities is not { } grid || !Priority.Valid(c.Value)) continue;
                    person.Priorities = [.. grid];
                    person.Priorities[(int)c.Category] = c.Value;
                    if (c.Category == Category.Guard && c.Value == Priority.Off) person.Turret = "";
                    person.Emptied = c.Value == Priority.Off ? person.Emptied | 1 << (int)c.Category : person.Emptied & ~(1 << (int)c.Category);
                    // What is set by hand while Optimize keeps the grid up is theirs from then on.
                    // Optimize never touches Guard, so nothing there is marked.
                    if (c.Category != Category.Guard && world.Squads.Find(world.Characters.Cold(id.Slot)!.SquadId) is { } of && Ticks.Auto(of, _mod).HasFlag(AutoParts.Work))
                        person.Kept |= 1 << (int)c.Category;
                    clan.WorkDue = true;
                }
                break;
            case PersonOutfit c:
                if (c.Outfit is not (Outfit.None or Outfit.AsSquad) && !clan.Outfits.ContainsKey(c.Outfit)) break;
                foreach (var (_, person) in People(world, command, seat, clan, c.People)) (person.Outfit, person.AutoDressed) = (c.Outfit, false);
                clan.GearDue = true;
                break;
            case EquipNow c:
                var asked = People(world, command, seat, clan, c.People).Select(p => p.Id).ToHashSet();
                if (_roster.Crews.FirstOrDefault(r => r.Faction == faction) is { } crew)
                    _gear.EquipNow(world, crew, [.. crew.Workers.Where(w => asked.Contains(w.Id))]);
                break;
            case SaveOutfit { Outfit: { Valid: true } outfit }:
                if (outfit.Id == 0 && clan.Outfits.Count >= Outfit.Most) world.Post(command, $"A clan has at most {Outfit.Most} outfits.");
                // Only Optimize marks an outfit as its own; a change keeps the mark, whatever the sender says.
                else if (outfit.Id == 0) clan.Outfits[clan.NextOutfit] = outfit with { Id = clan.NextOutfit++, Kind = AutoKind.None };
                else if (clan.Outfits.TryGetValue(outfit.Id, out var old)) clan.Outfits[outfit.Id] = outfit with { Kind = old.Kind };
                clan.GearDue = true;
                break;
            case DeleteOutfit c when clan.Outfits.Remove(c.Outfit):
                foreach (var person in clan.People.Values)
                    if (person.Outfit == c.Outfit) (person.Outfit, person.AutoDressed) = (Outfit.AsSquad, false);
                foreach (var worn in world.Squads.All)
                    if (worn.Faction == faction.Index && Ticks.Of(worn, _mod) == c.Outfit) Ticks.Set(worn, _mod, Outfit.None);
                clan.GearDue = true;
                break;
            case SetWalls c:
                var here = _roster.Crews.FirstOrDefault(r => r.Faction == faction);
                foreach (var (id, person) in People(world, command, seat, clan, c.People))
                {
                    person.Walls = c.Leave ? WallRule.Leave : WallRule.Stay;
                    clan.WorkDue = clan.GearDue = true;
                    if (!c.Leave && here?.Workers.FirstOrDefault(w => w.Id == id) is { } staying)
                    {
                        _gear.Stays(world, here, staying);
                        _clean.Stays(world, here, staying);
                    }
                }
                break;
            case SetStation { Setting.Valid: true } c when Theirs(world, faction, c.Site):
                if (c.Setting != clan.Stations.GetValueOrDefault(c.Site, StationSetting.Default)) LogStation(world, seat, c.Site, c.Setting);
                if (c.Setting == StationSetting.Default) clan.Stations.Remove(c.Site);
                else clan.Stations[c.Site] = c.Setting;
                clan.WorkDue = true;
                break;
            case UseStore c when Theirs(world, faction, c.Site):
                if (c.Used) clan.ClosedStores.Remove(c.Site);
                else clan.ClosedStores.Add(c.Site);
                clan.GearDue = true;
                break;
            case SetSettings c:
                clan.Settings = c.Settings & BaseSettings.Known;
                clan.WorkDue = clan.GearDue = true;
                break;
            case ReleaseEveryone:
                Release(world, command, seat, clan);
                break;
            case AutoWork c:
                Switch(world, command, seat, clan, AutoParts.Work, c.On);
                break;
            case UndoWork:
                UndoGrid(world, seat, clan);
                Switch(world, command, seat, clan, AutoParts.Work, false);
                break;
            case AutoGear c:
                Switch(world, command, seat, clan, AutoParts.Gear, c.On);
                break;
            case UndoGear:
                UndoOutfits(world, seat, clan);
                Switch(world, command, seat, clan, AutoParts.Gear, false);
                break;
        }
    }

    void Release(World world, ForemanCommand command, PlayerSeat seat, ClanState clan)
    {
        int others = 0;
        foreach (var squad in world.Squads.All)
        {
            if (squad.Faction != seat.Faction.Index || Ticks.Of(squad, _mod) is null) continue;
            if (seat.Faction.Roles.MayControl(squad.Id, seat.MemberKey)) Ticks.Set(squad, _mod, null);
            else others++;
        }
        _roster.Sync(world);
        int away = clan.People.Values.Count(p => p.Original is not null) - (_roster.Crews.FirstOrDefault(c => c.Faction == seat.Faction)?.Workers.Count ?? 0);
        world.Post(command, "Taskmaster let everyone go; they have their own jobs back."
            + (others > 0 ? $" Squads other players control and still have ticked: {others}." : "")
            + (away > 0 ? $" People who are away and get theirs when they return: {away}." : ""));
    }

    #region Optimize

    /// <summary>The ticked squads of the seat's clan that it controls, but for those the AI runs.</summary>
    List<Squad> Controlled(World world, PlayerSeat seat) =>
        [.. world.Squads.All.Where(s => s.Faction == seat.Faction.Index && Ticks.Managed(s, _mod) && seat.Faction.Roles.MayControl(s.Id, seat.MemberKey))];

    /// <summary>What is kept about the members of a squad, those who are away and those left out too.</summary>
    static IEnumerable<(Person Person, CharacterId Id)> Records(World world, ClanState clan, Squad squad)
    {
        foreach (var id in squad.Members)
            if (world.Characters.Cold(id.Slot) is { } cold && !cold.LastingId.IsNone && clan.People.TryGetValue(cold.LastingId.Value, out var person))
                yield return (person, id);
    }

    /// <summary>Optimize goes on anew for someone: what they set by hand is its to change again, and Undo starts from what they have now.</summary>
    static void Anew(Person person, AutoParts parts)
    {
        if (parts.HasFlag(AutoParts.Work)) (person.Kept, person.WorkUndo) = (0, null);
        if (parts.HasFlag(AutoParts.Gear)) person.GearUndo = null;
    }

    /// <summary>A squad ticked by someone whose other ticked squads all have Optimize on has it on too; its people are seen to at the next look.</summary>
    void Join(World world, PlayerSeat seat, ClanState clan, Squad squad)
    {
        var others = Controlled(world, seat).Where(s => s.Id != squad.Id).ToList();
        var parts = others.Count == 0 ? AutoParts.None : others.Aggregate(AutoParts.Work | AutoParts.Gear, (all, s) => all & Ticks.Auto(s, _mod));
        if (parts == AutoParts.None) return;

        Ticks.SetAuto(squad, _mod, parts);
        foreach (var (person, _) in Records(world, clan, squad)) Anew(person, parts);
    }

    /// <summary>Optimize on or off for one tab, for the ticked squads the seat controls. On also does it once at once.</summary>
    void Switch(World world, ForemanCommand command, PlayerSeat seat, ClanState clan, AutoParts part, bool on)
    {
        var squads = Controlled(world, seat);
        if (on && squads.Count == 0) world.Post(command, "Nobody to optimize: tick a squad you control first.");
        foreach (var squad in squads)
        {
            var had = Ticks.Auto(squad, _mod);
            Ticks.SetAuto(squad, _mod, on ? had | part : had & ~part);
            if (!on) continue;

            foreach (var (person, _) in Records(world, clan, squad))
            {
                if (part == AutoParts.Work) person.Kept = 0;
                // Where it was on already, Undo still goes back to before that.
                if ((had & part) == 0) Anew(person, part);
            }
        }
        if (!on || squads.Count == 0 || _roster.Crews.FirstOrDefault(c => c.Faction == seat.Faction) is not { } crew) return;

        if (clan.NextLook <= world.GameHours) clan.NextLook = world.GameHours + AutoHours;
        List<Worker> people = [.. crew.Workers.Where(w => squads.Any(s => s.Id == w.Cold.SquadId))];
        if (part == AutoParts.Work) OptimizeGrid(world, crew, people, keep: false);
        else OptimizeOutfits(world, crew, people, command);
    }

    /// <summary>Every <see cref="AutoHours"/>: all the clan's squads that have Optimize on, together. It says nothing.</summary>
    void Look(World world, Crew crew)
    {
        if (world.GameHours < crew.State.NextLook) return;

        List<Worker> With(AutoParts part) => [.. crew.Workers.Where(w => world.Squads.Find(w.Cold.SquadId) is { } squad && Ticks.Auto(squad, _mod).HasFlag(part))];
        var work = With(AutoParts.Work);
        var gear = With(AutoParts.Gear);
        if (work.Count == 0 && gear.Count == 0) return;

        crew.State.NextLook = world.GameHours + AutoHours;
        OptimizeGrid(world, crew, work, keep: true);
        OptimizeOutfits(world, crew, gear, null);
    }

    void OptimizeGrid(World world, Crew crew, IReadOnlyList<Worker> people, bool keep)
    {
        if (people.Count == 0) return;

        var rows = _work.Optimize(world, crew, people, keep);
        foreach (var worker in people)
        {
            var person = worker.Data;
            var row = rows[worker.Lasting];
            if (person.Priorities!.AsSpan().SequenceEqual(row)) continue;

            person.WorkUndo = WorkUndo.Over(person.WorkUndo, person.Priorities!, row);
            person.Priorities = row;
            crew.State.WorkDue = true;
        }
    }

    void UndoGrid(World world, PlayerSeat seat, ClanState clan)
    {
        foreach (var (person, _) in Mine(world, seat, clan))
        {
            if (person.WorkUndo is { } undo && person.Priorities is { } now && undo.Back(now) is { } back)
            {
                person.Priorities = back;
                clan.WorkDue = true;
            }
            person.WorkUndo = null;
        }
    }

    /// <summary>
    /// Gives those without an outfit the one that suits their skills. The trips to fetch them are the gear side's upkeep, which counts for every squad
    /// that has this on: so nobody is pulled off a player's order or out of a rest, and nobody walks outside who may not.
    /// </summary>
    /// <param name="press">The command that switched it on; null for a look by itself.</param>
    void OptimizeOutfits(World world, Crew crew, IReadOnlyList<Worker> people, ForemanCommand? press)
    {
        var clan = crew.State;
        var changed = new List<(Person Person, int Outfit, bool Given)>();
        int without = 0;
        foreach (var worker in people)
        {
            // A look by itself leaves those on an errand to it, for the next one.
            if (press is null && worker.Claimed(world)) continue;

            var person = worker.Data;
            int squads = world.Squads.Find(worker.Cold.SquadId) is { } squad ? Ticks.Of(squad, _mod) ?? Outfit.None : Outfit.None;
            var wears = person.AutoDressed ? clan.Outfits.GetValueOrDefault(person.Outfit) : null;
            int outfit;
            // Optimize only fills in: once the squad has an outfit, that is what they follow.
            if (wears is not null && squads != Outfit.None) outfit = Outfit.AsSquad;
            else if (wears is not null || person.Outfit == Outfit.AsSquad && squads == Outfit.None)
            {
                var kind = AutoOutfits.KindFor(BaseReader.Skills(worker.Cold), wears?.Kind ?? AutoKind.None);
                if (AutoFor(clan, kind) is not { } own) { without++; continue; }
                outfit = own;
            }
            else continue;

            bool given = outfit != Outfit.AsSquad;
            if (outfit != person.Outfit || given != person.AutoDressed) changed.Add((person, outfit, given));
        }
        if (without > 0 && press is not null) world.Post(press, $"A clan has at most {Outfit.Most} outfits, so {without} got none. Delete one.");

        foreach (var (person, outfit, given) in changed)
        {
            person.GearUndo = GearUndo.Over(person.GearUndo, person, outfit, given);
            (person.Outfit, person.AutoDressed) = (outfit, given);
        }
        // Trips under way hold pieces back: on the press drop them, so the whole team is shared out at once.
        if (press is not null && changed.Count > 0)
            foreach (var worker in people) Drop(world, worker);
        if (press is not null || changed.Count > 0) clan.GearDue = true;
    }

    /// <summary>The clan's automatic outfit of that kind, made if there is none yet; null when the clan is full.</summary>
    static int? AutoFor(ClanState clan, AutoKind kind)
    {
        if (clan.Outfits.Values.FirstOrDefault(o => o.Kind == kind) is { } had) return had.Id;
        if (clan.Outfits.Count >= Outfit.Most) return null;

        int id = clan.NextOutfit++;
        clan.Outfits[id] = AutoOutfits.Make(id, kind);
        return id;
    }

    void UndoOutfits(World world, PlayerSeat seat, ClanState clan)
    {
        var workers = _roster.Crews.FirstOrDefault(c => c.Faction == seat.Faction)?.Workers ?? [];
        foreach (var (person, id) in Mine(world, seat, clan))
        {
            if (person.GearUndo is { } undo && undo.Left(person))
            {
                // An outfit deleted since is not there to go back to.
                bool gone = undo.Before > Outfit.None && !clan.Outfits.ContainsKey(undo.Before);
                (person.Outfit, person.AutoDressed) = gone ? (Outfit.AsSquad, false) : (undo.Before, undo.BeforeAuto);
                if (workers.FirstOrDefault(w => w.Id == id) is { } worker) Drop(world, worker);
                clan.GearDue = true;
            }
            person.GearUndo = null;
        }
    }

    /// <summary>Takes back the trip they are on, if any.</summary>
    void Drop(World world, Worker worker)
    {
        _gear.Abandon(world, worker);
        _clean.Abandon(world, worker);
        worker.EndClaim();
    }

    /// <summary>Everyone Foreman knows in the ticked squads the seat controls, not those left out; those who are away too.</summary>
    List<(Person Person, CharacterId Id)> Mine(World world, PlayerSeat seat, ClanState clan) =>
        [.. Controlled(world, seat).SelectMany(s => Records(world, clan, s)).Where(p => !p.Person.Excluded)];

    #endregion

    /// <summary>The squad, if it is the seat's clan's and the seat controls it.</summary>
    static Squad? SquadOf(World world, PlayerSeat seat, int id) =>
        world.Squads.Find(id) is { } squad && squad.Faction == seat.Faction.Index && seat.Faction.Roles.MayControl(id, seat.MemberKey) ? squad : null;

    /// <summary>Those of <paramref name="ids"/> the seat may change: of its clan, in a ticked squad it controls. The sender hears of the others.</summary>
    List<(CharacterId Id, Person Person)> People(World world, ForemanCommand command, PlayerSeat seat, ClanState clan, IReadOnlyList<CharacterId> ids)
    {
        var people = new List<(CharacterId, Person)>();
        bool refused = false;
        foreach (var id in ids)
        {
            // Not only who is here: someone who is offline can be set too, if they ever had an id.
            if ((uint)id.Slot >= (uint)world.Characters.HighWater || world.Characters.IdOf(id.Slot) != id || world.Characters.Cold(id.Slot) is not { IsPlayer: true } cold) continue;

            if (SquadOf(world, seat, cold.SquadId) is not { } squad) refused = true;
            else if (Ticks.Of(squad, _mod) is not null && !cold.LastingId.IsNone) people.Add((id, clan.Of(cold.LastingId.Value)));
        }
        if (refused) world.Post(command, "You do not control everyone in that change.");
        return people;
    }

    /// <summary>A line for the server's log: who changed a station, by the name players see, never by their identity key.</summary>
    void LogStation(World world, PlayerSeat seat, string site, StationSetting setting)
    {
        var built = world.Buildings.Find(site);
        string name = built?.CustomName is { Length: > 0 } own ? own : built?.Name is { Length: > 0 } called ? called : world.Machines.Find(site)?.Data.Name ?? "";
        string to = setting.Rule == StationRule.Off ? "closed"
            : $"{setting.Rule}{(setting.Rule is StationRule.AtLeast or StationRule.Below ? $" {setting.Threshold}" : "")}, "
                + $"workers {(setting.Workers == 0 ? "all" : setting.Workers.ToString(System.Globalization.CultureInfo.InvariantCulture))}";
        Console.WriteLine($"mod       {_mod}: {seat.Name} set station {name} ({site}) to {to}");
    }

    /// <summary>A building of the clan's, or a machine nobody owns (an ore vein).</summary>
    static bool Theirs(World world, PlayerFaction faction, string site) =>
        world.Buildings.Find(site) is { } building ? building.Owner == faction.Index : world.Machines.Find(site) is not null;

    #endregion

    #region Publishing

    public object? Publish(World world) => _unread is not null ? null : _view ??= new ForemanView([.. world.Players.Factions.Where(f => f is { Exists: true, Dissolved: false }).Select(f => ViewOf(world, f)).OfType<ClanView>()]);

    /// <summary>The medic's 1 without a first aid kit treats nobody. Only the 1: at 2 or 3 the note would hide where most of a clan works.</summary>
    static string NoKit(Person? person, CharacterCold cold) =>
        person?.Priorities is { } row && row[(int)Category.Medic] == Priority.First && !Work.BaseReader.HasKit(cold) ? "Needs a first aid kit" : "";

    ClanView? ViewOf(World world, PlayerFaction faction)
    {
        var squads = new List<SquadRow>();
        var people = new List<PersonRow>();
        var clan = _state.Clans.GetValueOrDefault(_roster.KeyOf(faction));
        var crew = _roster.Crews.FirstOrDefault(c => c.Faction == faction);
        foreach (var squad in world.Squads.All)
        {
            if (squad.Faction != faction.Index) continue;

            int? outfit = Ticks.Of(squad, _mod);
            if (outfit is null && !squad.Autonomous) continue;

            squads.Add(new(squad.Id, outfit is not null, squad.Autonomous, outfit ?? Outfit.None, Ticks.Auto(squad, _mod)));
            if (outfit is null || clan is null) continue;

            foreach (var id in squad.Members)
            {
                if (world.Characters.Cold(id.Slot) is not { } cold || SquadRegistry.IsAnimal(cold) || cold.Medical is { Dead: true }) continue;

                var person = clan.People.GetValueOrDefault(cold.LastingId.Value);
                var worker = crew?.Workers.FirstOrDefault(w => w.Id == id);
                var flags = (person is { Excluded: true } ? PersonFlags.Excluded : 0) | (cold.Departed ? PersonFlags.Away : 0)
                    | (worker?.Claimed(world) == true ? PersonFlags.Errand : 0) | (person?.Walls == WallRule.Leave ? PersonFlags.Leaves : 0);
                var post = worker is null ? ("", false, false) : _work.PostOf(world, worker);
                flags |= (post.Item2 ? PersonFlags.Alarm : 0) | (post.Item3 ? PersonFlags.NoTurret : 0);
                if (person is { Excluded: false } && !squad.Autonomous)
                {
                    if (person.Priorities is { } now && person.WorkUndo?.Back(now) is not null) flags |= PersonFlags.UndoWork;
                    if (person.GearUndo?.Left(person) == true) flags |= PersonFlags.UndoGear;
                }
                byte[] skills = cold.Stats is { } stats ? [.. PersonRow.SkillStats.Select(s => (byte)Math.Clamp(stats.Stored(s), 0, 255))] : [];
                people.Add(new(id, squad.Id, person?.Priorities ?? [], flags, person?.Outfit ?? Outfit.AsSquad, worker is null ? "" : _gear.Note(worker) is { Length: > 0 } note ? note : _clean.Note(worker) is { Length: > 0 } cleaning ? cleaning : NoKit(person, cold)) { Turret = post.Item1, Skills = skills, Kept = person?.Kept ?? 0, Idle = worker is null ? IdleWhy.None : _work.Idle(crew!, worker.Lasting) });
            }
        }
        if (clan is null && squads.Count == 0) return null;

        clan ??= new ClanState();
        return new ClanView(faction.Index, clan.Settings, squads, people, [.. clan.Outfits.Values],
            crew is null ? [] : [.. _work.Stations(crew).Select(s => s with { Setting = clan.Stations.GetValueOrDefault(s.Site, StationSetting.Default) })],
            crew is null ? [] : [.. _gear.Stores(world, crew).Select(s => s with { Used = !s.Forbidden && !clan.ClosedStores.Contains(s.Site) })],
            crew is null ? [] : _gear.Stock(crew))
        { Holdups = crew is null ? [] : _work.Holdups(crew) };
    }

    #endregion

    #region Save and hash

    /// <summary>In the order they are saved: only ever add at the end.</summary>
    IPart[] Parts => [_work, _gear, _clean];

    public void Write(Stream stream)
    {
        if (_unread is not null)
        {
            stream.Write(_unread);
            return;
        }
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        _state.Write(w);
        foreach (var part in Parts)
        {
            using var bytes = Bytes(part);
            w.Write(part.Version);
            w.Write((int)bytes.Length);
            w.Write(bytes.GetBuffer(), 0, (int)bytes.Length);
        }
    }

    public void Read(Stream stream)
    {
        using var all = new MemoryStream();
        stream.CopyTo(all);
        try
        {
            all.Position = 0;
            using var r = new BinaryReader(all, System.Text.Encoding.UTF8, leaveOpen: true);
            var state = new ForemanState();
            state.Read(r);
            foreach (var part in Parts)
            {
                // A save of before 0.2.0 ends without the clean-up side.
                if (part == _clean && all.Position == all.Length) break;

                int version = r.ReadInt32(), length = r.ReadInt32();
                byte[] data = r.ReadBytes(length);
                if (data.Length != length) throw new EndOfStreamException("Taskmaster's data is cut short.");
                using var bytes = new BinaryReader(new MemoryStream(data));
                if (length > 0) part.Read(bytes, version);
            }
            // Only now, with all of it read.
            foreach (var (key, clan) in state.Clans) _state.Clans[key] = clan;
        }
        catch (Exception e)
        {
            // Were the game to see this, it would go on with the empty state, and the next save would write that over the good data.
            _unread = all.ToArray();
            Console.Error.WriteLine($"mod       {_mod}: save data not read, Taskmaster stays idle and keeps it: {e}");
        }
    }

    public void Hash(ref StateHasher hasher)
    {
        if (_unread is not null)
        {
            using var kept = new MemoryStream(_unread.Length);
            kept.Write(_unread);
            Wire.Hash(ref hasher, kept);
            return;
        }
        _state.Hash(ref hasher);
        foreach (var part in Parts)
        {
            using var bytes = Bytes(part);
            if (bytes.Length > 0) Wire.Hash(ref hasher, bytes);
        }
    }

    static MemoryStream Bytes(IPart part)
    {
        var bytes = new MemoryStream();
        using var w = new BinaryWriter(bytes, System.Text.Encoding.UTF8, leaveOpen: true);
        part.Write(w);
        return bytes;
    }

    #endregion
}
