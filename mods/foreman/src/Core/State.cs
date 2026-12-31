using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Save;
using Meitou.Simulation;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace Foreman.Core;

/// <summary>One job as it was before Foreman; <paramref name="Follows"/> finds the character of a bodyguard job again after a load.</summary>
sealed record SavedJob(PermaJob Job, LastingId Follows);

/// <summary>What a person gets back when they stop being managed.</summary>
sealed class Original
{
    public required IReadOnlyList<SavedJob> Jobs { get; init; }
    /// <summary>Foreman has given them a list since.</summary>
    public bool Written { get; set; }
    /// <summary>Foreman turned their jobs switch on; <see cref="SwitchBefore"/> is how it was (<see cref="Roster.Switches"/>).</summary>
    public bool SwitchedOn { get; set; }
    public CharacterOrders SwitchBefore { get; set; }
}

/// <summary>What the last Optimize changed in someone's row of the grid.</summary>
sealed record WorkUndo(byte[] Before, byte[] After)
{
    /// <summary><paramref name="now"/> with every cell that is still as Optimize left it put back; null when none of its changes is left.</summary>
    public byte[]? Back(byte[] now)
    {
        byte[]? back = null;
        for (int c = 0; c < now.Length; c++)
            if (Before[c] != After[c] && now[c] == After[c]) (back ??= [.. now])[c] = Before[c];
        return back;
    }

    /// <summary>
    /// The record once Optimize has gone from <paramref name="now"/> to <paramref name="next"/>. A cell nobody has changed since Optimize left it keeps
    /// the number from before that, so many looks still go back to before the first.
    /// </summary>
    public static WorkUndo Over(WorkUndo? had, byte[] now, byte[] next)
    {
        byte[] before = [.. now];
        for (int c = 0; had is not null && c < now.Length; c++)
            if (now[c] == had.After[c]) before[c] = had.Before[c];
        return new(before, next);
    }
}

/// <summary>The outfit Optimize changed for someone, and whether it was its own choice (<see cref="Person.AutoDressed"/>), before and after.</summary>
sealed record GearUndo(int Before, bool BeforeAuto, int After, bool AfterAuto)
{
    public bool Left(Person person) => person.Outfit == After && person.AutoDressed == AfterAuto;

    /// <summary>As <see cref="WorkUndo.Over"/>, for a change from what they have now; null when that is what they had to begin with.</summary>
    public static GearUndo? Over(GearUndo? had, Person person, int outfit, bool auto)
    {
        var (before, beforeAuto) = had?.Left(person) == true ? (had.Before, had.BeforeAuto) : (person.Outfit, person.AutoDressed);
        return before == outfit && beforeAuto == auto ? null : new(before, beforeAuto, outfit, auto);
    }
}

/// <summary>What a clan has set for one of its people, by lasting id. Kept while their squad is unticked, so ticking it again brings the grid back.</summary>
sealed class Person
{
    /// <summary>By <see cref="Category"/>; null until the first fill (<see cref="IWork.FirstFill"/>).</summary>
    public byte[]? Priorities { get; set; }
    /// <summary>The columns a player emptied, a bit per <see cref="Category"/>. An empty cell without its bit is one the first fill left empty, which
    /// Optimize may fill.</summary>
    public int Emptied { get; set; }
    /// <summary>The columns a player set by hand while Optimize kept the grid up, a bit per <see cref="Category"/>: it leaves them alone until it is
    /// switched on anew.</summary>
    public int Kept { get; set; }
    public WallRule Walls { get; set; } = WallRule.Stay;
    /// <summary>The turret that is theirs, by building id, "" for none; only for someone with a number in the Guard column.</summary>
    public string Turret { get; set; } = "";
    /// <summary>The turret whose job Straw Boss has put on top of their list: they are at it all day, or the alarm called them; "" otherwise. A turret
    /// job on any other is one a player gave.</summary>
    public string Posted { get; set; } = "";
    public bool Excluded { get; set; }
    /// <summary>An outfit's id, <see cref="Outfit.None"/> or <see cref="Outfit.AsSquad"/>.</summary>
    public int Outfit { get; set; } = Core.Outfit.AsSquad;
    /// <summary><see cref="Outfit"/> is one Optimize gave them, not a player: the next press looks at them again.</summary>
    public bool AutoDressed { get; set; }
    /// <summary>One step of Undo for each tab; null when there is nothing to put back.</summary>
    public WorkUndo? WorkUndo { get; set; }
    public GearUndo? GearUndo { get; set; }
    /// <summary>Set while Foreman has their job list, null while it is their own.</summary>
    public Original? Original { get; set; }
    /// <summary>The game hour until which the gear side has them; see <see cref="Worker.Claim"/>.</summary>
    public double ClaimedUntil { get; set; }
}

sealed class ClanState
{
    public BaseSettings Settings { get; set; } = BaseSettings.All;
    public SortedDictionary<ulong, Person> People { get; } = [];
    /// <summary>By building id; a station not here has <see cref="StationSetting.Default"/>.</summary>
    public SortedDictionary<string, StationSetting> Stations { get; } = new(StringComparer.Ordinal);
    /// <summary>The storages gear is not taken from, by building id.</summary>
    public SortedSet<string> ClosedStores { get; } = new(StringComparer.Ordinal);
    public SortedDictionary<int, Outfit> Outfits { get; } = [];
    public int NextOutfit { get; set; } = 1;
    /// <summary>The game hour of Optimize's next look by itself (<see cref="ForemanSystem.AutoHours"/>), for the squads that have it on.</summary>
    public double NextLook { get; set; }
    /// <summary>Something the work plan or the outfits depend on has changed; the planners clear their own.</summary>
    public bool WorkDue { get; set; }
    public bool GearDue { get; set; }

    public Person Of(ulong id)
    {
        if (!People.TryGetValue(id, out var person)) People[id] = person = new Person();
        return person;
    }
}

/// <summary>All clans' settings, by the faction's record id (its number may change with the load order), with their save format and hash.</summary>
sealed class ForemanState
{
    const int Version = 4;

    public SortedDictionary<string, ClanState> Clans { get; } = new(StringComparer.Ordinal);

    public ClanState Of(string clan)
    {
        if (!Clans.TryGetValue(clan, out var state)) Clans[clan] = state = new ClanState();
        return state;
    }

    #region Save

    public void Write(BinaryWriter w)
    {
        w.Write(Version);
        w.Write(Clans.Count);
        foreach (var (key, clan) in Clans)
        {
            w.Write(key);
            w.Write((byte)clan.Settings);
            w.Write(clan.WorkDue);
            w.Write(clan.GearDue);
            w.Write(clan.NextOutfit);
            w.Write(clan.NextLook);
            w.Write(clan.Outfits.Count);
            foreach (var outfit in clan.Outfits.Values) Wire.Write(w, outfit);
            w.Write(clan.Stations.Count);
            foreach (var (site, setting) in clan.Stations) { w.Write(site); Wire.Write(w, setting); }
            w.Write(clan.ClosedStores.Count);
            foreach (string site in clan.ClosedStores) w.Write(site);
            w.Write(clan.People.Count);
            foreach (var (id, person) in clan.People) { w.Write(id); Write(w, person); }
        }
    }

    public void Read(BinaryReader r)
    {
        int version = r.ReadInt32();
        // 2 is 0.1.0 to 0.2.0, 3 is 0.3.x.
        if (version is not (2 or 3 or Version)) throw new InvalidDataException($"Straw Boss's save data has version {version}, this build reads {Version}.");

        Clans.Clear();
        for (int c = Wire.Count(r); c > 0; c--)
        {
            var clan = Of(r.ReadString());
            clan.Settings = (BaseSettings)r.ReadByte();
            clan.WorkDue = r.ReadBoolean();
            clan.GearDue = r.ReadBoolean();
            clan.NextOutfit = r.ReadInt32();
            if (version >= 3) clan.NextLook = r.ReadDouble();
            for (int n = Wire.Count(r); n > 0; n--) { var outfit = Wire.ReadOutfit(r); clan.Outfits[outfit.Id] = outfit; }
            for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); clan.Stations[site] = Wire.ReadStation(r); }
            for (int n = Wire.Count(r); n > 0; n--) clan.ClosedStores.Add(r.ReadString());
            for (int n = Wire.Count(r); n > 0; n--) { ulong id = r.ReadUInt64(); clan.People[id] = ReadPerson(r, version); }
        }
    }

    static void Write(BinaryWriter w, Person p)
    {
        w.Write(p.Priorities is not null);
        if (p.Priorities is { } grid) Wire.Write(w, grid);
        w.Write(p.Emptied);
        w.Write(p.Kept);
        w.Write((byte)p.Walls);
        w.Write(p.Excluded);
        w.Write(p.Outfit);
        w.Write(p.AutoDressed);
        w.Write(p.WorkUndo is not null);
        if (p.WorkUndo is { } numbers) { Wire.Write(w, numbers.Before); Wire.Write(w, numbers.After); }
        w.Write(p.GearUndo is not null);
        if (p.GearUndo is { } dress) { w.Write(dress.Before); w.Write(dress.BeforeAuto); w.Write(dress.After); w.Write(dress.AfterAuto); }
        w.Write(p.ClaimedUntil);
        w.Write(p.Turret);
        w.Write(p.Posted);
        w.Write(p.Original is not null);
        if (p.Original is not { } original) return;

        w.Write(original.Written);
        w.Write(original.SwitchedOn);
        w.Write((int)original.SwitchBefore);
        w.Write(original.Jobs.Count);
        foreach (var (job, follows) in original.Jobs)
        {
            w.Write((int)job.Type);
            w.Write(job.Site is not null);
            if (job.Site is { } site) w.Write(site);
            w.Write(job.Saved.Type); w.Write(job.Saved.C); w.Write(job.Saved.Cs); w.Write(job.Saved.I); w.Write(job.Saved.S);
            w.Write((sbyte)(job.HaulReach is { } reach ? (int)reach : -1));
            w.Write(follows.Value);
        }
    }

    static Person ReadPerson(BinaryReader r, int version)
    {
        var p = new Person
        {
            Priorities = r.ReadBoolean() ? Wire.ReadGrid(r) : null, Emptied = r.ReadInt32(),
            Kept = version < 3 ? 0 : r.ReadInt32(), Walls = version < 3 ? WallRule.Unset : (WallRule)r.ReadByte(), Excluded = r.ReadBoolean(), Outfit = r.ReadInt32(),
            AutoDressed = r.ReadBoolean(), WorkUndo = r.ReadBoolean() ? new(Wire.ReadGrid(r), Wire.ReadGrid(r)) : null,
            GearUndo = r.ReadBoolean() ? new(r.ReadInt32(), r.ReadBoolean(), r.ReadInt32(), r.ReadBoolean()) : null, ClaimedUntil = r.ReadDouble(),
            Turret = version < 4 ? "" : r.ReadString(), Posted = version < 4 ? "" : r.ReadString(),
        };
        if (!r.ReadBoolean()) return p;

        bool written = r.ReadBoolean(), switched = r.ReadBoolean();
        var before = (CharacterOrders)r.ReadInt32() & Roster.Switches;
        var jobs = new SavedJob[Wire.Count(r)];
        for (int k = 0; k < jobs.Length; k++)
        {
            var type = (TaskType)r.ReadInt32();
            string? site = r.ReadBoolean() ? r.ReadString() : null;
            var hand = new Hand(r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
            int reach = r.ReadSByte();
            jobs[k] = new(new PermaJob(type, site, hand) { HaulReach = reach < 0 ? null : (HaulReach)reach }, new LastingId(r.ReadUInt64()));
        }
        p.Original = new Original { Jobs = jobs, Written = written, SwitchedOn = switched, SwitchBefore = before };
        return p;
    }

    #endregion

    /// <summary>The state's hash is that of its save bytes, so nothing saved can be left out of it.</summary>
    public void Hash(ref StateHasher h)
    {
        if (Clans.Count == 0) return;

        using var bytes = new MemoryStream();
        using (var w = new BinaryWriter(bytes)) { Write(w); w.Flush(); Wire.Hash(ref h, bytes); }
    }
}
