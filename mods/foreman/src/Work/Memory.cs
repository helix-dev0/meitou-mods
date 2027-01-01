using Foreman.Core;

namespace Foreman.Work;

/// <summary>A job someone was called back from (<see cref="PlanPerson.Barred"/>).</summary>
readonly record struct Bar(ulong Id, JobKind Kind, string Site) : IComparable<Bar>
{
    public int CompareTo(Bar other) => Id != other.Id ? Id.CompareTo(other.Id)
        : Kind != other.Kind ? Kind.CompareTo(other.Kind) : string.CompareOrdinal(Site, other.Site);
}

/// <summary>Someone standing on the job at a site without working: where, since which game hour, and when last seen at it.</summary>
readonly record struct Still(string Site, float X, float Z, double Since, double Seen);

/// <summary>Where someone was at the last plan ("" nowhere) and how they were then.</summary>
readonly record struct Held(string Site, PersonState State);

/// <summary>
/// What the work side remembers of a clan: without it people would swap stations at every plan. Saved and hashed (<see cref="Memories"/>), so it is
/// kept in sorted maps only.
/// </summary>
sealed class ClanMemory
{
    /// <summary>By lasting id.</summary>
    public SortedDictionary<ulong, Held> People { get; } = [];
    /// <summary>Who helps with which ripe farm.</summary>
    public SortedDictionary<ulong, string> Harvest { get; } = [];
    /// <summary>Which empty machine is being filled by whom.</summary>
    public SortedDictionary<string, ulong> Fills { get; } = new(StringComparer.Ordinal);
    /// <summary>The game hour since which a station has had nothing to do (<see cref="Planner.Settle"/>).</summary>
    public SortedDictionary<string, double> Shut { get; } = new(StringComparer.Ordinal);
    /// <summary>The outpost each person belongs to, as a building of it (<see cref="Outposts.Home"/>).</summary>
    public SortedDictionary<ulong, string> Homes { get; } = [];
    /// <summary>The game hour a site was last seen inside its outpost's walls.</summary>
    public SortedDictionary<string, double> Inside { get; } = new(StringComparer.Ordinal);
    /// <summary>Storages and stations outside the walls: nobody who stays goes to them by themselves, and their "Ditch items" keeps what would.</summary>
    public SortedSet<string> Outside { get; } = new(StringComparer.Ordinal);
    /// <summary>Who carries leftovers (<see cref="PutAway"/>).</summary>
    public SortedDictionary<ulong, (double Since, int Units)> Laden { get; } = [];
    /// <summary>Stations found with nowhere to put what they make or nothing to make it from, as last found: it takes more to get out than in
    /// (<see cref="Planner.NoRoom"/>, <see cref="Planner.NoInput"/>).</summary>
    public SortedDictionary<string, StationState> Short { get; } = new(StringComparer.Ordinal);
    /// <summary>How short the base was of what each station makes (<see cref="Planner.Need"/>).</summary>
    public SortedDictionary<string, byte> Need { get; } = new(StringComparer.Ordinal);
    /// <summary>The game hour until which a job stays off someone's list.</summary>
    public SortedDictionary<Bar, double> Barred { get; } = [];
    /// <summary>Of each walled outpost people belong to, by the building they are remembered by (<see cref="Homes"/>): buildings that between them
    /// stand in all its walled ground, so a place can be told from it between two plans (<see cref="Recall"/>).</summary>
    public SortedDictionary<string, string[]> Walls { get; } = new(StringComparer.Ordinal);
    /// <summary>Who stands on a job without working (<see cref="Stall"/>).</summary>
    public SortedDictionary<ulong, Still> Still { get; } = [];

    /// <summary>Takes over what outlasts a plan from <paramref name="before"/> into the planner's new memory, which makes the rest anew.</summary>
    public void Keep(ClanMemory before)
    {
        foreach (var (site, since) in before.Shut) Shut[site] = since;
        foreach (var (site, seen) in before.Inside) Inside[site] = seen;
        foreach (var (bar, until) in before.Barred) Barred[bar] = until;
        foreach (var (id, still) in before.Still)
            if (People.ContainsKey(id)) Still[id] = still;
    }
}

/// <summary>Every clan's memory, by the faction's record id, with its save format.</summary>
static class Memories
{
    public const int Version = 3;

    public static void Write(BinaryWriter w, SortedDictionary<string, ClanMemory> clans)
    {
        w.Write(clans.Count);
        foreach (var (key, memory) in clans)
        {
            w.Write(key);
            w.Write(memory.People.Count);
            foreach (var (id, held) in memory.People) { w.Write(id); w.Write(held.Site); w.Write((byte)held.State); }
            w.Write(memory.Harvest.Count);
            foreach (var (id, site) in memory.Harvest) { w.Write(id); w.Write(site); }
            w.Write(memory.Fills.Count);
            foreach (var (site, id) in memory.Fills) { w.Write(site); w.Write(id); }
            w.Write(memory.Shut.Count);
            foreach (var (site, since) in memory.Shut) { w.Write(site); w.Write(since); }
            w.Write(memory.Homes.Count);
            foreach (var (id, site) in memory.Homes) { w.Write(id); w.Write(site); }
            w.Write(memory.Inside.Count);
            foreach (var (site, seen) in memory.Inside) { w.Write(site); w.Write(seen); }
            w.Write(memory.Outside.Count);
            foreach (string site in memory.Outside) w.Write(site);
            w.Write(memory.Laden.Count);
            foreach (var (id, load) in memory.Laden) { w.Write(id); w.Write(load.Since); w.Write(load.Units); }
            w.Write(memory.Short.Count);
            foreach (var (site, why) in memory.Short) { w.Write(site); w.Write((byte)why); }
            w.Write(memory.Need.Count);
            foreach (var (site, need) in memory.Need) { w.Write(site); w.Write(need); }
            w.Write(memory.Barred.Count);
            foreach (var (bar, until) in memory.Barred) { w.Write(bar.Id); w.Write((byte)bar.Kind); w.Write(bar.Site); w.Write(until); }
            w.Write(memory.Walls.Count);
            foreach (var (home, sites) in memory.Walls)
            {
                w.Write(home);
                w.Write(sites.Length);
                foreach (string site in sites) w.Write(site);
            }
            w.Write(memory.Still.Count);
            foreach (var (id, still) in memory.Still) { w.Write(id); w.Write(still.Site); w.Write(still.X); w.Write(still.Z); w.Write(still.Since); w.Write(still.Seen); }
        }
    }

    public static void Read(BinaryReader r, int version, SortedDictionary<string, ClanMemory> clans)
    {
        if (version is < 1 or > Version) throw new InvalidDataException($"Taskmaster's work data has version {version}, this build reads {Version}.");

        clans.Clear();
        for (int c = Wire.Count(r); c > 0; c--)
        {
            var memory = clans[r.ReadString()] = new ClanMemory();
            for (int n = Wire.Count(r); n > 0; n--) { ulong id = r.ReadUInt64(); memory.People[id] = new Held(r.ReadString(), (PersonState)r.ReadByte()); }
            for (int n = Wire.Count(r); n > 0; n--) { ulong id = r.ReadUInt64(); memory.Harvest[id] = r.ReadString(); }
            for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); memory.Fills[site] = r.ReadUInt64(); }
            for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); memory.Shut[site] = r.ReadDouble(); }
            // 0.1.0 knew neither outposts nor walls.
            if (version < 2) continue;

            for (int n = Wire.Count(r); n > 0; n--) { ulong id = r.ReadUInt64(); memory.Homes[id] = r.ReadString(); }
            for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); memory.Inside[site] = r.ReadDouble(); }
            for (int n = Wire.Count(r); n > 0; n--) memory.Outside.Add(r.ReadString());
            for (int n = Wire.Count(r); n > 0; n--) { ulong id = r.ReadUInt64(); memory.Laden[id] = (r.ReadDouble(), r.ReadInt32()); }
            // Nor did 0.2.0 watch stock or call anyone back.
            if (version < 3) continue;

            for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); memory.Short[site] = (StationState)r.ReadByte(); }
            for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); memory.Need[site] = r.ReadByte(); }
            for (int n = Wire.Count(r); n > 0; n--) { var bar = new Bar(r.ReadUInt64(), (JobKind)r.ReadByte(), r.ReadString()); memory.Barred[bar] = r.ReadDouble(); }
            for (int n = Wire.Count(r); n > 0; n--)
            {
                string home = r.ReadString();
                var sites = new string[Wire.Count(r)];
                for (int k = 0; k < sites.Length; k++) sites[k] = r.ReadString();
                memory.Walls[home] = sites;
            }
            for (int n = Wire.Count(r); n > 0; n--)
            {
                ulong id = r.ReadUInt64();
                memory.Still[id] = new Still(r.ReadString(), r.ReadSingle(), r.ReadSingle(), r.ReadDouble(), r.ReadDouble());
            }
        }
    }
}
