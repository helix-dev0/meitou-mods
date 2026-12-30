using System.Globalization;
using System.Numerics;
using System.Reflection;
using Meitou.Data;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Aggro;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Crime;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Perception;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace BountyBoard;

/// <summary>
/// The simulation's side: each clan's board, filled by reading posters and by its members seeing someone who carries a bounty, edited by commands,
/// with what the clan has found out: where it last saw each target, their bounty then, and their death or capture once it saw that or did it
/// itself. Saved in the mod's sidecar file and part of the state hash.
/// </summary>
sealed class BountySystem : ISnapshotSource, IPausedCommandHandler, IStateHashed, IModSaveData
{
    /// <summary>How often the clans look for their targets, in ticks (about a second).</summary>
    const int LookEvery = 30;
    /// <summary>
    /// Ordinary people (no unique record) listed per clan at most, the highest rewards, and the game hours one lasts after the clan last saw them.
    /// </summary>
    const int OrdinaryCap = 20;
    const double OrdinaryHours = 24;
    /// <summary>
    /// 3 (0.3.0) adds sighted lines (name, record, bounty as last seen) and removed lines; 2 (0.2.0) added what the clan knows of each target's
    /// state. 1 and 2 are read too.
    /// </summary>
    const byte SaveVersion = 3;

    sealed class Entry
    {
        /// <summary>The unique's (or poster target's) record id; "@" and the lasting id for an ordinary person.</summary>
        public required string Key;
        /// <summary>The poster read for it; "" for a line made by sight.</summary>
        public string Poster = "";
        public bool Pin = true, Seen;
        public float X, Z;
        public double Hours;
        public BountyStatus Known;
        /// <summary>An ordinary person's name and record; a named one's come from the game data.</summary>
        public string Name = "", Record = "";
        /// <summary>The bounty as last seen on them: the largest amount and the paying factions' record ids, a line each; 0 and "" before.</summary>
        public int Reward;
        public string Payers = "";

        public bool IsOrdinary => Key.StartsWith('@');
    }

    /// <summary>By the clan's faction record id; a board's entries in the order they were added.</summary>
    readonly SortedDictionary<string, List<Entry>> _boards = new(StringComparer.Ordinal);
    /// <summary>The keys each clan took off its board: sight does not put them back (a poster read again does).</summary>
    readonly SortedDictionary<string, SortedSet<string>> _removed = new(StringComparer.Ordinal);
    /// <summary>The characters with a bounty this look has already judged, by slot.</summary>
    readonly HashSet<int> _judged = [];

    BountyView? _view;

    /// <summary>
    /// The faction the engine charged with a unique's capture or death. Internal in Meitou (sim/Factions/UniqueCharacters.cs:50), so read by
    /// reflection: the public <c>Player</c> flag says only that some player did it, not which clan. Null when a later release renames it; then only
    /// sight tells a clan.
    /// </summary>
    public static readonly PropertyInfo? Responsible =
        typeof(UniqueEntry).GetProperty("ResponsibleFaction", BindingFlags.Instance | BindingFlags.NonPublic);

    #region Reading a poster

    /// <summary>Puts the poster's targets on the board of the reader's clan and tells the clan; false when the reader has no clan.</summary>
    public bool Read(World world, CharacterCold reader, string poster)
    {
        var faction = world.Players.Of(reader.Faction) ?? (reader.IsPlayer ? world.Players.Factions[0] : null);
        if (faction is null || Data(world) is not { } data || ClanOf(data, faction) is not { } clan) return false;

        if (!_boards.TryGetValue(clan, out var board)) _boards[clan] = board = [];
        List<string> added = [], known = [];
        foreach (var named in Posters.All[poster])
        {
            _removed.GetValueOrDefault(clan)?.Remove(named.Key);
            if (board.Find(e => e.Key == named.Key) is { } there)
            {
                if (there.Poster.Length == 0) there.Poster = poster;   // seen before the poster was read: the same line
                known.Add(there.Seen ? Targets.NameOf(data.Db, there.Key) : named.Name);
            }
            else
            {
                board.Add(new Entry { Key = named.Key, Poster = poster });
                added.Add(named.Name);
            }
        }

        if (added.Count > 0) world.Post(faction, $"Added to the bounty board: {string.Join(" and ", added)}.");
        if (known.Count > 0) world.Post(faction, $"Already on the bounty board: {string.Join(" and ", known)}.");
        _view = null;
        return true;
    }

    #endregion

    #region Edits

    public static bool Allows(World world, BountyEditCommand command) => world.Players.SeatOf(command) is { Faction.Exists: true };

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
            if (command is BountyEditCommand edit) Apply(world, edit);
    }

    void Apply(World world, BountyEditCommand command)
    {
        if (world.Players.SeatOf(command) is not { Faction.Exists: true } seat || Data(world) is not { } data
            || ClanOf(data, seat.Faction) is not { } clan || !_boards.TryGetValue(clan, out var board)) return;

        int at = board.FindIndex(e => e.Key == command.Key);
        if (at < 0) return;

        if (command.Change == BountyChange.Remove)
        {
            board.RemoveAt(at);
            if (!_removed.TryGetValue(clan, out var removed)) _removed[clan] = removed = new(StringComparer.Ordinal);
            removed.Add(command.Key);
        }
        else board[at].Pin = command.Change == BountyChange.PinOn;
        if (board.Count == 0) _boards.Remove(clan);
        _view = null;
    }

    #endregion

    #region What the clan finds out

    public void SlowWorld(World world)
    {
        if (world.Tick % LookEvery != 0 || Data(world) is not { } data || world.SystemOf<AggroSystem>() is not { } aggro) return;

        foreach (var faction in world.Players.Factions)
        {
            if (!faction.Exists || ClanOf(data, faction) is not { } clan) continue;
            if (_boards.TryGetValue(clan, out var board))
            {
                Follow(world, data, aggro, faction, board);
                DropOrdinary(world, data, clan, board);
            }
            Notice(world, data, aggro, faction, clan);
        }
    }

    /// <summary>Brings a board's targets up to date with what the clan sees or did.</summary>
    void Follow(World world, PopulationData data, AggroSystem aggro, PlayerFaction faction, List<Entry> board)
    {
        foreach (var entry in board)
        {
            if (world.Uniques.Find(entry.Key) is not { } unique) continue;

            var truth = StatusOf(unique.State);
            if (unique.Handle is { IsNone: false } handle && world.Characters.TryResolveNext(handle, out int target)
                && world.Characters.Cold(target) is { } cold
                // A line made by sight does not follow someone who has since joined a clan.
                && (entry.Poster.Length > 0 || !IsClans(world, cold))
                && SeenByClan(world, aggro, faction, target, out var at))
            {
                (entry.Seen, entry.X, entry.Z, entry.Hours, entry.Known) = (true, at.X, at.Z, world.GameHours, truth);
                if (Bounty(data, cold) is { } bounty) (entry.Reward, entry.Payers) = bounty;
                _view = null;
            }
            // Out of sight, the clan still knows what it did itself. Only from "wanted": a prisoner of theirs who later dies elsewhere stays
            // "captured" until seen.
            else if (entry.Known == BountyStatus.Wanted && truth != BountyStatus.Wanted
                && Responsible?.GetValue(unique) is int by && by == faction.Index)
            {
                entry.Known = truth;
                _view = null;
            }
        }
    }

    /// <summary>
    /// Takes off the ordinary people the clan has not seen for a day, and those in the world now dead or without a bounty.
    /// </summary>
    void DropOrdinary(World world, PopulationData data, string clan, List<Entry> board)
    {
        var table = world.Characters;
        for (int i = board.Count - 1; i >= 0; i--)
        {
            var entry = board[i];
            if (!entry.IsOrdinary) continue;

            bool gone = world.GameHours - entry.Hours > OrdinaryHours;
            if (!gone && table.TryResolveNext(world.LastingIds.Find(IdOf(entry.Key)), out int slot) && table.Cold(slot) is { } cold)
                gone = cold.Medical is { Dead: true } || Bounty(data, cold) is null;
            if (!gone) continue;

            board.RemoveAt(i);
            _view = null;
        }
        if (board.Count == 0) _boards.Remove(clan);
    }

    /// <summary>
    /// Lists whoever a member of the clan sees who carries a bounty. Walks only what the members sense, never the world.
    /// </summary>
    void Notice(World world, PopulationData data, AggroSystem aggro, PlayerFaction faction, string clan)
    {
        var table = world.Characters;
        List<string>? added = null;
        _judged.Clear();
        foreach (var squad in world.Squads.All)
        {
            if (squad.Faction != faction.Index) continue;
            foreach (var member in squad.Members)
            {
                if (Looking(table, aggro, member, out _) is not { } senses) continue;

                var sensed = senses.Entries;
                for (int i = 0; i < sensed.Count; i++)
                {
                    var entry = sensed[i];
                    if (!entry.Seen || world.Tick - entry.Tick > LookEvery
                        || !table.TryResolveNext(new CharacterId(entry.Target, entry.Generation), out int target)
                        || table.Cold(target) is not { Bounties.Count: > 0 } cold || !_judged.Add(target)) continue;

                    if (Sighted(world, data, faction, clan, target, cold, entry.Place) is { } name) (added ??= []).Add(name);
                }
            }
        }
        if (added is not null) world.Post(faction, $"Added to the bounty board: {string.Join(" and ", added)}.");
    }

    /// <summary>
    /// One character with a ledger, seen by the clan at <paramref name="at"/>: a unique not yet listed goes on for good, an ordinary person for a
    /// day, while among the clan's highest rewards. Players, the clans' own and prisoners of others are never listed. The name of a newly listed
    /// unique, else null.
    /// </summary>
    string? Sighted(World world, PopulationData data, PlayerFaction faction, string clan, int target, CharacterCold cold, Vector3 at)
    {
        if (IsClans(world, cold) || Bounty(data, cold) is not { } bounty) return null;
        if (cold.IsImprisoned
            && !(cold.InWhat is { } cage && world.Fixtures.Find(cage) is { } fixture && fixture.Owner == faction.Index)) return null;

        var id = world.Characters.IdOf(target);
        _boards.TryGetValue(clan, out var board);
        if (world.Uniques.RecordOf(id) is { } record)
        {
            // A line already there is Follow's.
            if (board?.Exists(e => e.Key == record) == true || _removed.GetValueOrDefault(clan)?.Contains(record) == true) return null;

            if (board is null) _boards[clan] = board = [];
            board.Add(new Entry
            {
                Key = record, Seen = true, X = at.X, Z = at.Z, Hours = world.GameHours, Known = StatusOf(world.Uniques.StateOf(record)),
                Reward = bounty.Reward, Payers = bounty.Payers,
            });
            _view = null;
            return Targets.NameOf(data.Db, record);
        }

        if (cold.Medical is { Dead: true }) return null;

        Entry? entry = null;
        if (!cold.LastingId.IsNone)
        {
            string key = KeyOf(cold.LastingId);
            if (_removed.GetValueOrDefault(clan)?.Contains(key) == true) return null;
            entry = board?.Find(e => e.Key == key);
        }
        if (entry is null)
        {
            // Room first: someone under a full list's lowest reward is neither listed nor given an id.
            Entry? lowest = null;
            int ordinary = 0;
            foreach (var e in board ?? [])
            {
                if (!e.IsOrdinary) continue;
                ordinary++;
                if (lowest is null || (e.Reward, e.Hours).CompareTo((lowest.Reward, lowest.Hours)) < 0) lowest = e;
            }
            if (ordinary >= OrdinaryCap && bounty.Reward <= lowest!.Reward) return null;

            var lasting = world.LastingIds.GetOrGive(id);
            if (lasting.IsNone) return null;

            if (board is null) _boards[clan] = board = [];
            if (ordinary >= OrdinaryCap) board.Remove(lowest!);
            board.Add(entry = new Entry { Key = KeyOf(lasting), Pin = false });
        }
        (entry.Seen, entry.X, entry.Z, entry.Hours, entry.Reward, entry.Payers) = (true, at.X, at.Z, world.GameHours, bounty.Reward, bounty.Payers);
        (entry.Name, entry.Record) = (cold.Name, cold.RecordId);
        _view = null;
        return null;
    }

    /// <summary>A player's character, or anyone in a clan.</summary>
    static bool IsClans(World world, CharacterCold c) => c.IsPlayer || world.Players.Of(c.Faction) is not null;

    /// <summary>
    /// The bounty the game shows on a character: the amounts above 0 that a faction has booked, as the largest of them and the factions' record
    /// ids; null for none.
    /// </summary>
    static (int Reward, string Payers)? Bounty(PopulationData data, CharacterCold c)
    {
        if (c.Bounties is not { } ledger) return null;

        int reward = 0;
        List<string>? payers = null;
        foreach (var e in ledger.Entries)
        {
            if (e.Amount <= 0 || e.Faction == BountyLedger.NoFaction || data.Relations.FactionOf(e.Faction)?.Id is not { } faction) continue;
            reward = Math.Max(reward, e.Amount);
            (payers ??= []).Add(faction);
        }
        return payers is null ? null : (reward, string.Join('\n', payers));
    }

    static string KeyOf(LastingId id) => "@" + id.Value.ToString("x16", CultureInfo.InvariantCulture);

    static LastingId IdOf(string key) => new(ulong.Parse(key.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    /// <summary>A clan member's senses while it can see: a player character, in the world and conscious; else null.</summary>
    static SenseBlock? Looking(CharacterTable table, AggroSystem aggro, CharacterId member, out int slot) =>
        table.TryResolveNext(member, out slot) && table.Cold(slot) is { IsPlayer: true } cold && cold.Medical is not { Incapacitated: true }
            ? aggro.SensesOf(slot)
            : null;

    /// <summary>
    /// Whether a conscious member of the clan sees the target now, and where: by its senses, else the game's own sight test. A sense entry counts
    /// only while fresh, and gives the place it was sensed at: a member whose look is late still holds "seen" from before, and the target's place
    /// now would follow them out of sight.
    /// </summary>
    static bool SeenByClan(World world, AggroSystem aggro, PlayerFaction faction, int target, out Vector3 at)
    {
        var table = world.Characters;
        var id = table.IdOf(target);
        at = default;
        foreach (var squad in world.Squads.All)
        {
            if (squad.Faction != faction.Index) continue;
            foreach (var member in squad.Members)
            {
                if (Looking(table, aggro, member, out int looker) is not { } senses || looker == target) continue;

                if (senses.TryGet(id, out var entry))
                {
                    if (!entry.Seen || world.Tick - entry.Tick > LookEvery) continue;
                    at = entry.Place;
                }
                else
                {
                    if (!CharacterFacts.Perceives(world, looker, target, now: true)) continue;
                    at = table.Next[target].Position;
                }
                return true;
            }
        }
        return false;
    }

    #endregion

    #region Publish, save, hash

    public object? Publish(World world) => _view ??= new([.. _boards.Select(b => new ClanBoard(b.Key, [.. Ordered(b.Value).Select(e =>
        new BountyLine(e.Key, e.Poster, e.Pin, e.Known, e.Seen, e.X, e.Z, e.Hours, e.Name, e.Record, e.Reward, e.Payers))]))]);

    /// <summary>Uniques and poster targets in the order added, then ordinary people by reward, highest first.</summary>
    static IEnumerable<Entry> Ordered(List<Entry> board) => board.Where(e => !e.IsOrdinary).Concat(board.Where(e => e.IsOrdinary)
        .OrderByDescending(e => e.Reward).ThenBy(e => e.Name, StringComparer.Ordinal).ThenBy(e => e.Key, StringComparer.Ordinal));

    static BountyStatus StatusOf(UniqueState state) => state switch
    {
        UniqueState.Dead => BountyStatus.Dead,
        UniqueState.Imprisoned => BountyStatus.Captured,
        _ => BountyStatus.Wanted,
    };

    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(SaveVersion);
        writer.Write(_boards.Count);
        foreach (var (clan, board) in _boards)
        {
            writer.Write(clan);
            writer.Write(board.Count);
            foreach (var e in board)
            {
                writer.Write(e.Key);
                writer.Write(e.Poster);
                writer.Write(e.Pin);
                writer.Write(e.Seen);
                writer.Write(e.X);
                writer.Write(e.Z);
                writer.Write(e.Hours);
                writer.Write((byte)e.Known);
                writer.Write(e.Name);
                writer.Write(e.Record);
                writer.Write(e.Reward);
                writer.Write(e.Payers);
            }
        }
        writer.Write(_removed.Count);
        foreach (var (clan, keys) in _removed)
        {
            writer.Write(clan);
            writer.Write(keys.Count);
            foreach (string key in keys) writer.Write(key);
        }
    }

    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        byte version = reader.ReadByte();
        if (version > SaveVersion) throw new InvalidDataException("bounty board saved by a newer version");

        _boards.Clear();
        _removed.Clear();
        for (int boards = reader.ReadInt32(); boards > 0; boards--)
        {
            var board = _boards[reader.ReadString()] = [];
            for (int lines = reader.ReadInt32(); lines > 0; lines--)
            {
                var entry = new Entry
                {
                    Key = reader.ReadString(), Poster = reader.ReadString(), Pin = reader.ReadBoolean(), Seen = reader.ReadBoolean(),
                    X = reader.ReadSingle(), Z = reader.ReadSingle(), Hours = reader.ReadDouble(),
                    // A 0.1.0 entry knows where it was seen, not what became of them: the next look finds that out again.
                    Known = version >= 2 ? (BountyStatus)reader.ReadByte() : BountyStatus.Wanted,
                };
                if (version >= 3)
                    (entry.Name, entry.Record, entry.Reward, entry.Payers) =
                        (reader.ReadString(), reader.ReadString(), reader.ReadInt32(), reader.ReadString());
                board.Add(entry);
            }
        }
        if (version >= 3)
            for (int clans = reader.ReadInt32(); clans > 0; clans--)
            {
                var keys = _removed[reader.ReadString()] = new(StringComparer.Ordinal);
                for (int count = reader.ReadInt32(); count > 0; count--) keys.Add(reader.ReadString());
            }
        _view = null;
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_boards.Count);
        foreach (var (clan, board) in _boards)
        {
            hasher.Add(Rng.StableHash(clan));
            hasher.Add(board.Count);
            foreach (var e in board)
            {
                hasher.Add(Rng.StableHash(e.Key));
                hasher.Add(Rng.StableHash(e.Poster));
                hasher.Add(e.Pin);
                hasher.Add(e.Seen);
                hasher.Add(e.X);
                hasher.Add(e.Z);
                hasher.Add(e.Hours);
                hasher.Add((int)e.Known);
                hasher.Add(Rng.StableHash(e.Name));
                hasher.Add(Rng.StableHash(e.Record));
                hasher.Add(e.Reward);
                hasher.Add(Rng.StableHash(e.Payers));
            }
        }
        hasher.Add(_removed.Count);
        foreach (var (clan, keys) in _removed)
        {
            hasher.Add(Rng.StableHash(clan));
            hasher.Add(keys.Count);
            foreach (string key in keys) hasher.Add(Rng.StableHash(key));
        }
    }

    #endregion

    static PopulationData? Data(World world) => world.SystemOf<PopulationSystem>()?.Data;

    /// <summary>The faction record id of a clan, as the viewer's seat names it.</summary>
    static string? ClanOf(PopulationData data, PlayerFaction faction) => data.Relations.FactionOf(faction.Index)?.Id;
}
