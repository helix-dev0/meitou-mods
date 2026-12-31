using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Locks;

namespace Foreman.Work;

/// <summary>
/// A clan's outposts, and what of them lies inside their walls. Buildings go together as the game has them ("Your Outpost", or a ruin claimed);
/// those outside every outpost, such as a house bought in a town, by how near they stand. What is walled in is what the game's gate regions say
/// (<see cref="IGateRegions"/>, docs/game/pathfinding.md "Gate codes"): ground closed off by walls, cliffs and gates, whether the gates are open or not.
/// </summary>
sealed class Outposts
{
    /// <summary>Buildings of no outpost this near each other are one; a move order this near an outpost's work sends someone there to stay.</summary>
    const float Together = 3000, Arrive = 1500;
    /// <summary>A building covers the ground it stands on, which then has no region: the ground round it is asked, and this many sides of eight decide.</summary>
    const float Ring = 45;
    const int Sides = 8, Enough = 2;
    /// <summary>For how many game hours what was inside counts as inside once the walls no longer close: a breach in a raid sends nobody out.</summary>
    const double Remembered = 24;

    static readonly Vector3[] Round = [.. Enumerable.Range(0, Sides).Select(k => new Vector3(Ring * MathF.Cos(k * MathF.Tau / Sides), 0, Ring * MathF.Sin(k * MathF.Tau / Sides)))];

    /// <summary>What <see cref="Codes"/> answered, by site: regions never change, they are replaced. Only saves time, so it is neither saved nor hashed.</summary>
    public sealed class Known
    {
        IGateRegions? _of;
        readonly Dictionary<string, (Vector3 At, int[] Codes)> _codes = new(StringComparer.Ordinal);

        public int[] Codes(IGateRegions regions, string site, Vector3 at)
        {
            if (!ReferenceEquals(_of, regions)) _codes.Clear();
            _of = regions;
            if (!_codes.TryGetValue(site, out var known) || known.At != at) _codes[site] = known = (at, [.. Outposts.Codes(regions, at)]);
            return known.Codes;
        }
    }

    readonly IGateRegions? _regions;
    readonly int _clan;
    readonly Known _known;
    readonly SortedDictionary<string, double> _inside;
    readonly double _now;
    readonly List<(string Site, Vector3 At, int Outpost)> _work = [];
    readonly Dictionary<string, int> _of = new(StringComparer.Ordinal);
    readonly List<bool> _walled = [];
    readonly HashSet<int> _built = [];
    readonly List<SortedSet<int>> _codes = [];

    /// <param name="clan">The clan's faction.</param>
    /// <param name="work">Its stations and storages, by site, with the number of the outpost they are part of (0: none).</param>
    /// <param name="inside">The game hour each site was last seen inside walls (<see cref="ClanMemory.Inside"/>); brought up to date here.</param>
    public Outposts(World world, int clan, IEnumerable<(string Site, Vector3 At, int Town)> work, SortedDictionary<string, double> inside, Known known)
    {
        (_clan, _known) = (clan, known);
        (_regions, _inside, _now) = (world.SystemOf<LockSystem>()?.Regions, inside, Math.Floor(world.GameHours));
        if (_regions is not null)
            foreach (string old in inside.Where(i => _now - i.Value > Remembered).Select(i => i.Key).ToArray()) inside.Remove(old);

        var towns = new SortedDictionary<int, int>();
        var loose = new List<(Vector3 At, int Outpost)>();
        foreach (var (site, at, town) in work.OrderBy(w => w.Site, StringComparer.Ordinal))
        {
            int outpost;
            if (town > 0)
            {
                if (!towns.TryGetValue(town, out outpost)) towns[town] = outpost = Add();
            }
            else if (loose.FindIndex(l => Flat(l.At, at) < Together) is >= 0 and var near) outpost = loose[near].Outpost;
            else loose.Add((at, outpost = Add()));
            if (town > 0) _built.Add(outpost);

            _work.Add((site, at, outpost));
            _of[site] = outpost;
            if (_regions is not null) _codes[outpost].UnionWith(known.Codes(_regions, site, at));
        }
        foreach (var (site, at, outpost) in _work) See(site, at, outpost);
        var score = new int[_walled.Count];
        foreach (var (site, _, outpost) in _work) score[outpost] += _inside.ContainsKey(site) ? 1 : -1;
        for (int o = 0; o < score.Length; o++) _walled[o] = score[o] > 0;

        int Add()
        {
            _walled.Add(false);
            _codes.Add([]);
            return _walled.Count - 1;
        }
    }

    public int Of(string site) => _of.GetValueOrDefault(site, -1);

    /// <summary>A building that stands for the outpost, the same however the outposts are numbered.</summary>
    public string Key(int outpost) => Name(outpost, "");

    /// <summary>Whether the game has its walled regions yet; not for a while after a load.</summary>
    public bool Ready => _regions is not null;

    /// <summary>Whether that spot lies outside the walls of an outpost that has them.</summary>
    public bool Beyond(Vector3 at, int outpost) => _walled[outpost] && _regions is not null && !Codes(_regions, at).Any(_codes[outpost].Contains);

    /// <summary>Buildings of a walled outpost that between them stand in all its walled ground; none of one without walls.</summary>
    public string[] Marks(int outpost)
    {
        if (!_walled[outpost] || _regions is null) return [];

        var left = new SortedSet<int>(_codes[outpost]);
        var marks = new List<string>();
        foreach (var work in _work)
            if (work.Outpost == outpost && _known.Codes(_regions, work.Site, work.At) is var codes && codes.Any(left.Contains))
            {
                marks.Add(work.Site);
                left.ExceptWith(codes);
            }
        return [.. marks];
    }

    /// <summary>
    /// Whether something at that outpost lies outside its walls. An outpost without walls has no outside. While the game has no regions yet (just
    /// loaded) what was seen before holds, and a rock never seen counts as outside.
    /// </summary>
    public bool Outside(string site, Vector3 at, int outpost, bool rock)
    {
        See(site, at, outpost);
        if (_inside.ContainsKey(site)) return false;
        return _walled[outpost] || rock && _regions is null;
    }

    /// <summary>
    /// Whether what lies there is that outpost's to clear away: inside its walls, or within <paramref name="reach"/> of one of its gates; of an outpost
    /// without walls, that near its stations and storages. Nothing of a walled one while the game has no regions yet.
    /// </summary>
    /// <param name="beyond">False: only inside the walls, of an outpost that has them.</param>
    public bool Clears(World world, Vector3 at, int outpost, float reach, bool beyond = true)
    {
        if (!_walled[outpost]) return Nearest(at, reach, outpost).Outpost >= 0;
        if (_regions is null) return false;

        var own = _codes[outpost];
        if (_regions.CodeAt(at) != 0 && Codes(_regions, at).Any(own.Contains)) return true;
        if (!beyond) return false;
        foreach (var gate in _regions.Gates)
            if (gate.Codes.Any(own.Contains) && GateAt(world, gate.Building) is { } spot && Flat(spot, at) < reach) return true;
        return false;
    }

    /// <summary>Where a gate stands. One of a claimed ruin that never fell is not in the game's list of buildings; its doors are the clan's, a city's are not.</summary>
    Vector3? GateAt(World world, string gate) =>
        world.Buildings.Find(gate) is { } site ? site.Position
        : world.Fixtures.OwnerOf(gate) == _clan && _regions?.SidesOf(gate) is { } sides ? (sides.First + sides.Second) / 2 : null;

    /// <summary>The nearest station or storage, seen from above; no outpost within <paramref name="most"/>: -1.</summary>
    /// <param name="built">Only outposts the clan built: the ore round a house bought in a town is not the clan's.</param>
    public (int Outpost, float Distance) Nearest(Vector3 at, float most, int outpost = -1, bool built = false)
    {
        var best = (Outpost: -1, Distance: most);
        foreach (var work in _work)
            if ((outpost < 0 || work.Outpost == outpost) && (!built || _built.Contains(work.Outpost)) && Flat(at, work.At) is var d && d < best.Distance) best = (work.Outpost, d);
        return best;
    }

    /// <summary>
    /// The outpost someone belongs to, as a building of it to remember it by (outposts are numbered anew with each load); null: none. Where they live
    /// stays the same wherever they walk. A player's move order into another outpost moves them there, and so does being at one too far from their own
    /// to walk back by themselves (<paramref name="far"/>).
    /// </summary>
    public string? Home(Vector3 here, Vector3? ordered, string known, IEnumerable<string> jobsBefore, string held, float far)
    {
        if (ordered is { } goal && Nearest(goal, Arrive).Outpost is >= 0 and var sent) return Name(sent, known);
        if (Of(known) is >= 0 and var home)
            return Nearest(here, far, home).Outpost < 0 && Nearest(here, Arrive).Outpost is >= 0 and var other ? Name(other, known) : known;

        // Not known yet: where most of their own jobs were, then where they work, then where they stand.
        var before = jobsBefore.Select(Of).Where(o => o >= 0).GroupBy(o => o).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault();
        if (before is not null) return Name(before.Key, known);
        if (Of(held) is >= 0 and var at) return Name(at, known);
        return Nearest(here, far).Outpost is >= 0 and var near ? Name(near, known) : null;
    }

    string Name(int outpost, string known) => Of(known) == outpost ? known : _work.First(w => w.Outpost == outpost).Site;

    void See(string site, Vector3 at, int outpost)
    {
        if (_regions is not null && _known.Codes(_regions, site, at).Any(_codes[outpost].Contains)) _inside[site] = _now;
    }

    /// <summary>The walled regions at that spot; none in the open.</summary>
    public static IEnumerable<int> Codes(IGateRegions regions, Vector3 at)
    {
        int own = regions.CodeAt(at);
        return own > 0 ? [own] : Round.Select(r => regions.CodeAt(at + r)).Where(c => c > 0).GroupBy(c => c).Where(g => g.Count() >= Enough).Select(g => g.Key);
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));
}
