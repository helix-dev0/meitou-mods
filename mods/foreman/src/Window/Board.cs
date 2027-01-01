using Foreman.Core;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Movement;

namespace Foreman.Window;

/// <summary>
/// What was last asked of the server about one thing, for a moment: a second click before the answer is here builds on the first and does not undo
/// it. Only commands are made from it; what shows is always what the server sent.
/// </summary>
struct Asked<T>
{
    const long Milliseconds = 1500;
    T _value;
    long _until;

    public readonly T From(T sent) => Environment.TickCount64 < _until ? _value : sent;
    public void Ask(T value) => (_value, _until) = (value, Environment.TickCount64 + Milliseconds);
}

/// <summary>A person's row as last sent, with every text it shows made once per change.</summary>
sealed class Face(CharacterId id)
{
    public readonly CharacterId Id = id;
    public readonly CharacterId[] Just = [id];
    public readonly string Key = $"{id.Slot}.{id.Generation}";

    public string Name = "Someone away";
    public byte[] Priorities = [];
    byte[] _skills = [];
    public PersonFlags Flags;
    public int Outfit, Squad;
    /// <summary>The columns set by hand that Optimize leaves alone; none while it is off for their squad.</summary>
    public int Kept;
    public string Note = "", Station = "", Activity = "";
    IdleWhy _idle;
    CharacterTask _task;
    string? _activityFrom;
    bool _made;

    /// <summary>Widget ids and tooltips of the grid's cells, by column.</summary>
    public readonly string[] Cells = [.. Enumerable.Range(0, Priority.Columns).Select(c => $"c{c}.{id.Slot}.{id.Generation}")];
    public readonly string[] Tips = new string[Priority.Columns];
    public readonly string TickId = $"in{id.Slot}.{id.Generation}", LessId = $"wl{id.Slot}.{id.Generation}", MoreId = $"wm{id.Slot}.{id.Generation}",
        EquipId = $"eq{id.Slot}.{id.Generation}", WallsId = $"out{id.Slot}.{id.Generation}";

    public readonly Asked<byte>[] Wanted = new Asked<byte>[Priority.Columns];
    public Asked<int> WantedOutfit;
    public Asked<bool> WantedLeaves;

    public string Doing = "", DoingTip = "";
    /// <summary>What <see cref="Doing"/> says is something that holds them up.</summary>
    public bool Held;
    public Fitted FitName, FitDoing, FitNote;
    /// <summary><see cref="PersonRow.Turret"/>.</summary>
    string _turret = "";

    public bool Excluded => (Flags & PersonFlags.Excluded) != 0;
    public bool Away => (Flags & PersonFlags.Away) != 0;
    public bool Leaves => (Flags & PersonFlags.Leaves) != 0;

    public void Update(PersonRow row, CharacterSnapshot? who, string station, AutoParts auto)
    {
        string name = who?.Name ?? Name;
        int kept = auto.HasFlag(AutoParts.Work) ? row.Kept : 0;
        bool cells = !_made || name != Name || kept != Kept || (Flags & PersonFlags.Excluded) != (row.Flags & PersonFlags.Excluded)
            || !Priorities.AsSpan().SequenceEqual(row.Priorities) || !_skills.AsSpan().SequenceEqual(row.Skills);
        var task = who?.Task ?? CharacterTask.Idle;
        bool doing = !_made || Flags != row.Flags || Note != row.Gear || _turret != row.Turret || Station != station || task != _task || _idle != row.Idle
            || !string.Equals(who?.Activity, _activityFrom);

        (Name, Priorities, _skills, Flags, Outfit, Squad, Note, Station) = (name, row.Priorities, row.Skills, row.Flags, row.Outfit, row.Squad, row.Gear, station);
        Kept = kept;
        (_task, _made, _idle, _turret) = (task, true, row.Idle, row.Turret);
        if (cells)
            for (int c = 0; c < Priority.Columns; c++) Tips[c] = CellTip((Category)c);
        if (!doing) return;

        _activityFrom = who?.Activity;
        Activity = who is null ? "" : who.Activity is { } said ? Meitou.Localisation.Loc.Tr(said) : Words.Task(task);
        string without = Words.Idle(_idle);
        bool noTurret = (Flags & PersonFlags.NoTurret) != 0;
        Doing = Excluded ? "Left out: own jobs" : Away ? "Away (player offline)" : _turret.Length > 0 ? _turret : noTurret ? Words.NoTurret
            : Note.Length > 0 ? Note : Station.Length > 0 ? Station : without.Length > 0 ? without : Activity;
        Held = !Excluded && !Away && _turret.Length == 0 && (noTurret || (Note.Length > 0 ? Words.HoldsUp(Note) : Station.Length == 0 && without.Length > 0));
        string sent = _turret.Length > 0 ? _turret : Station;
        DoingTip = (sent.Length > 0 ? $"Sent to: {sent}\n" : "") + (Activity.Length > 0 ? $"Now: {Activity}" : "No news of them")
            + ((Flags & PersonFlags.Alarm) != 0 ? "\nEnemies near the outpost" : "") + (noTurret ? $"\n{Words.NoTurret}" : "")
            + (Note.Length > 0 ? $"\nGear: {Note}" : "") + (without.Length > 0 ? $"\n{without}" : "");
    }

    string CellTip(Category column)
    {
        var text = new System.Text.StringBuilder($"{Name}, {Words.Column(column)}: {Words.Priority(column, Priorities.Length > 0 ? Priorities[(int)column] : (byte)0)}");
        foreach (var stat in Words.Skills(column))
        {
            int at = Array.IndexOf(PersonRow.SkillStats, stat);
            if (at >= 0 && at < _skills.Length) text.Append('\n').Append(Words.Skill(stat)).Append(": ").Append(_skills[at]);
        }
        if ((Kept & 1 << (int)column) != 0) text.Append("\nSet by hand: Optimize leaves it.");
        if (Excluded) text.Append("\nLeft out of Taskmaster. Tick them to change this.");
        else if (Priorities.Length == 0) text.Append("\nNot filled in yet.");
        else
        {
            byte now = Priorities[(int)column];
            text.Append("\nLeft click: ").Append(Words.Priority(column, Priority.Step(now, false))).Append("\nRight click: ").Append(Words.Priority(column, Priority.Step(now, true)));
        }
        return text.ToString();
    }
}

/// <summary>A squad's header line.</summary>
sealed class Block(int id)
{
    public readonly int Id = id;
    public readonly string TickId = $"sq{id}", LessId = $"sl{id}", MoreId = $"sm{id}", EquipId = $"se{id}", AllId = $"sa{id}", FoldId = $"sf{id}";

    public string Name = "", Count = "";
    public bool Managed, Autonomous;
    /// <summary>What Optimize keeps up for the squad.</summary>
    public AutoParts Auto;
    public int Outfit, Members = -1;
    public Asked<int> WantedOutfit;
    public Fitted FitName;

    /// <summary>Folded or unfolded by the viewer on the Work tab, for as long as the game runs; null: by whether it is ticked. Never sent.</summary>
    public bool? Opened;
    public bool Open => Opened ?? Listed;
    /// <summary>Its people have rows of their own.</summary>
    public bool Listed => Managed && !Autonomous;
    public IReadOnlyList<CharacterId> All = [];

    /// <summary>Those an Equip now for the squad is for.</summary>
    public readonly List<CharacterId> Ready = [];

    public void Update(SquadView squad, SquadRow? row)
    {
        (Name, All) = (squad.Name, squad.Members);
        // Ticked or let go: it opens or folds by itself again.
        if (Managed != (row?.Managed == true)) Opened = null;
        (Managed, Autonomous, Outfit) = (row?.Managed == true, row?.Autonomous == true, row?.Outfit ?? Core.Outfit.None);
        Auto = row?.Auto ?? AutoParts.None;
        if (Members == squad.Members.Count) return;

        Members = squad.Members.Count;
        Count = Members == 1 ? "1 person" : $"{Members} people";
    }
}

enum LineKind : byte { Squad, Person, Note }

readonly record struct Line(LineKind Kind, Block? Squad, Face? Face, string Text);

/// <summary>The squads and people as the views list them, made again when a new snapshot is there and never per frame.</summary>
sealed class Board(ClientModel model)
{
    readonly Dictionary<CharacterId, Face> _faces = [];
    readonly Dictionary<int, Block> _blocks = [];
    readonly Dictionary<CharacterId, string> _stations = [];
    readonly Dictionary<int, string> _others = [];
    readonly Dictionary<CharacterId, string> _names = [];
    WorldSnapshot? _for;
    ClanView? _clan;

    /// <summary>The squads the viewer controls, each followed by its people once ticked; then notes.</summary>
    public readonly List<Line> Lines = [];
    public bool AnyTicked { get; private set; }
    /// <summary>Something of an Optimize is still there for Undo to put back among the viewer's squads.</summary>
    public bool UndoWork { get; private set; }
    public bool UndoGear { get; private set; }
    /// <summary>Optimize is on for every ticked squad the viewer controls.</summary>
    public bool AutoWork { get; private set; }
    public bool AutoGear { get; private set; }
    /// <summary>The viewer's people who stand without work, in squads Optimize is on for.</summary>
    public int Idle { get; private set; }

    public void Read(WorldSnapshot snapshot)
    {
        model.Read(snapshot);
        if (ReferenceEquals(_for, snapshot)) return;

        _for = snapshot;
        var clan = model.Clan;
        if (!ReferenceEquals(clan, _clan))
        {
            _clan = clan;
            _stations.Clear();
            for (int i = 0; i < clan.Stations.Count; i++)
            {
                var station = clan.Stations[i];
                for (int k = 0; k < station.Workers.Count; k++) _stations.TryAdd(station.Workers[k], station.Name);
            }
        }

        Lines.Clear();
        AnyTicked = UndoWork = UndoGear = false;
        Idle = 0;
        // What every squad has; all of it until one is seen, so nothing ticked counts as nothing.
        var every = AutoParts.Work | AutoParts.Gear;
        bool seen = false;
        var squads = model.Squads;
        for (int i = 0; i < squads.Count; i++)
        {
            var squad = squads[i];
            var block = BlockOf(squad.Id);
            block.Update(squad, model.Row(squad.Id));
            block.Ready.Clear();
            Lines.Add(new(LineKind.Squad, block, null, ""));
            AnyTicked |= block.Managed;
            if (!block.Managed || block.Autonomous) continue;
            (every, seen) = (every & block.Auto, true);

            for (int k = 0; k < clan.People.Count; k++)
            {
                var row = clan.People[k];
                if (row.Squad != squad.Id) continue;

                var face = FaceOf(row.Id);
                face.Update(row, model.Character(row.Id), _stations.GetValueOrDefault(row.Id, ""), block.Auto);
                UndoWork |= (row.Flags & PersonFlags.UndoWork) != 0;
                UndoGear |= (row.Flags & PersonFlags.UndoGear) != 0;
                if (row.Idle != IdleWhy.None && block.Auto.HasFlag(AutoParts.Work)) Idle++;
                if (!face.Excluded && !face.Away) block.Ready.Add(row.Id);
                Lines.Add(new(LineKind.Person, block, face, ""));
            }
        }

        AutoWork = seen && (every & AutoParts.Work) != 0;
        AutoGear = seen && (every & AutoParts.Gear) != 0;

        // Ticked squads of the clan that are not the viewer's to change.
        for (int i = 0; i < clan.Squads.Count; i++)
        {
            var row = clan.Squads[i];
            if (row.Managed && !Controls(row.Squad)) Lines.Add(new(LineKind.Note, null, null, OtherSquad(snapshot, row.Squad)));
        }
    }

    bool Controls(int squad)
    {
        var squads = model.Squads;
        for (int i = 0; i < squads.Count; i++)
            if (squads[i].Id == squad) return true;
        return false;
    }

    string OtherSquad(WorldSnapshot snapshot, int id)
    {
        if (_others.TryGetValue(id, out var text)) return text;

        for (int i = 0; i < snapshot.PlayerSquads.Count; i++)
            if (snapshot.PlayerSquads[i].Id == id) return _others[id] = $"{snapshot.PlayerSquads[i].Name}: managed by another player, not yours to change";
        return _others[id] = "A squad of another player is managed too, not yours to change";
    }

    Block BlockOf(int id) => _blocks.TryGetValue(id, out var block) ? block : _blocks[id] = new Block(id);
    public Face FaceOf(CharacterId id) => _faces.TryGetValue(id, out var face) ? face : _faces[id] = new Face(id);

    /// <summary>Anyone's name, for those a station lists.</summary>
    public string NameOf(CharacterId id)
    {
        if (model.Character(id) is { } who) return _names[id] = who.Name;
        return _names.GetValueOrDefault(id, "someone away");
    }
}
