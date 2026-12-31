using Foreman.Core;

namespace Foreman.Work;

// Who works where, from plain values only: no world, no engine type. BaseReader fills the input, WorkPlanner writes the result. Everything is in a fixed
// order and nothing is remembered but what is passed in, so the same input always gives the same plan.

/// <summary>Free to be sent somewhere; on an errand of the gear side; or out of it (knocked out, carried, locked up, a slave, resting with jobs off).</summary>
enum PersonState : byte { Free, Claimed, Out }

/// <summary>
/// Someone to plan for. <paramref name="Grid"/> is by <see cref="Category"/>, <paramref name="Skills"/> by stat number. <paramref name="Reach"/> and
/// <paramref name="Listed"/> are by station: near enough to work it; on their job list now. <paramref name="Stores"/> and <paramref name="Autos"/> say
/// which of <see cref="PlanInput.Stores"/> and <see cref="PlanInput.Autos"/> are near enough. <paramref name="At"/> is the station they are working
/// now, which counts as theirs when nothing is remembered of them yet. <paramref name="Hauled"/>: by storage, on their job list now.
/// <paramref name="Carries"/>: by storage, carries goods for it or is on a trip for it. <paramref name="Leaves"/>: may leave the walls.
/// <paramref name="Barred"/>: jobs they were called back from, left out for a while. <paramref name="Packed"/>: by station, near enough, but out of
/// <paramref name="Reach"/> because their pack has no room for what its full output holds or its empty input takes.
/// </summary>
sealed record PlanPerson(ulong Id, byte[] Grid, PersonState State, float[] Skills, bool[] Reach, bool[] Listed, bool[] Stores, bool[] Autos, string At = "",
    bool[]? Hauled = null, bool[]? Carries = null, bool Leaves = false, Job[]? Barred = null, bool[]? Packed = null)
{
    public float Skill(int stat) => stat > 0 && stat < Skills.Length ? Skills[stat] : 0;
    public bool Bars(JobKind kind, string site = "") => Barred is not null && Array.IndexOf(Barred, new Job(kind, site)) >= 0;
}

/// <summary>
/// A station. <paramref name="Seats"/> is how many it holds, <paramref name="Cap"/> the skill a training dummy stops at (0: none). <paramref
/// name="Closed"/>: takes nobody (<see cref="Planner.Settle"/>). <paramref name="Ripe"/>: a farm with a harvest to work. <paramref name="Empty"/> and
/// <paramref name="Room"/>: some input is spent; some input takes two or more. <paramref name="Fillable"/>: a "Hauling to" job fills it without working it.
/// <paramref name="Ore"/> is what a mine digs; <paramref name="Walk"/> how far a rock lies from the outpost's work, 0 for what the clan built: a rock
/// waits until the nearer mines of the same ore are full. <paramref name="Need"/>: how short the base is of what it makes (<see cref="Planner.Need"/>).
/// <paramref name="Hands"/>: how many people its work is enough for (<see cref="Planner.HandsFor"/>), 0: as many as have a seat. A number of the player's own wins.
/// <paramref name="FullStores"/>: for each thing made there that no storage has room for, the storages that take it, the nearest to the station first.
/// </summary>
sealed record PlanStation(string Site, Category Category, int Stat, int Seats, StationSetting Setting, bool Closed, bool Food, bool Ripe, bool Empty,
    bool Room, bool Fillable, int Cap, string Ore = "", float Walk = 0, int Need = 1, int Hands = 0, string[][]? FullStores = null);

/// <summary>
/// What a machine holds for a storage, <paramref name="Distance"/> away. <paramref name="Cap"/> is what its output holds, 0 for a bench's finished
/// pieces, which are worth a trip each. <paramref name="Auto"/>: it goes on making more with nobody at it.
/// </summary>
sealed record Load(string Site, int Count, int Cap, float Distance, bool Outside = false, bool Auto = false)
{
    public bool Full => Cap > 0 && Count >= Cap;
}

/// <summary>
/// What waits to be hauled to a storage. <paramref name="Pick"/> is the machine the game would fetch from: the nearest to the storage with something it
/// takes and has room for. <paramref name="Behind"/> is a full one it would only come to after that. <paramref name="Loose"/> and <paramref
/// name="LooseOutside"/>: goods for it lie on the ground, inside the walls or beyond. <paramref name="Sends"/>: the game would send a hauler to fetch
/// something for it, whether or not that is a walk this plan would ask for.
/// </summary>
sealed record PlanStore(Load? Pick = null, Load? Behind = null, bool Loose = false, bool LooseOutside = false, bool Sends = false);

/// <summary>People by <see cref="PlanPerson.Id"/>, stations, storages and automatic machines by site. <paramref name="Fresh"/>: something was changed
/// by a player, so nobody is kept where they are unless it is a tie. <paramref name="Loads"/> is by storage; null: every one has something waiting.
/// <paramref name="Calm"/>: whoever looks for a place gets one that is open, not one that somebody has and could keep. Else a full pack or a dry farm
/// puts one person out, who puts out the next one, and all of it back a moment later. <paramref name="Feeds"/>: by automatic machine, an input has none
/// waiting and there is some to bring; there is any to bring.
/// </summary>
sealed record PlanInput(IReadOnlyList<PlanPerson> People, IReadOnlyList<PlanStation> Stations, IReadOnlyList<string> Stores, IReadOnlyList<string> Autos,
    BaseSettings Settings, bool Fresh, IReadOnlyList<PlanStore>? Loads = null, bool Calm = false,
    IReadOnlyList<(bool Empty, bool Room)>? Feeds = null);

/// <summary>
/// One entry of a job list. <see cref="Fill"/>, <see cref="Haul"/> and <see cref="Wait"/> are all "Hauling to": to a machine, to a storage, and to a
/// full storage, which never runs while it is full. It is there so that the game leaves what they make in the station instead of their pack
/// (<c>ProductionSystem.WaitsForStorage</c>, Meitou 0.60.0).
/// </summary>
enum JobKind : byte { Medic, RepairRobot, Splint, Rescue, PutInBed, Build, Operate, Train, Fill, Haul, Auto, Wait }

readonly record struct Job(JobKind Kind, string Site = "");

/// <summary>
/// Someone Optimize shares the 1s among: their row now, the columns a player emptied (a bit each), their skills by stat number and whether they carry a
/// first aid kit. <paramref name="Kept"/>: the columns that stay as they are in <paramref name="Grid"/> (a bit each).
/// </summary>
sealed record TeamMember(ulong Id, byte[] Grid, int Emptied, float[] Skills, bool Kit, int Kept = 0)
{
    public float Skill(int stat) => stat > 0 && stat < Skills.Length ? Skills[stat] : 0;
}

/// <summary>Job lists by person (none for the claimed), who is sent to each station, and what to remember.</summary>
sealed record PlanResult(SortedDictionary<ulong, List<Job>> Jobs, SortedDictionary<string, List<ulong>> Workers, ClanMemory Memory);

/// <summary>Where the game would send someone for an input a machine holds none of: nowhere, inside their outpost's walls, or past them.</summary>
public enum Fetch : byte { Nowhere, Inside, Beyond }

/// <summary>An input a machine holds none of, as it is to one person (<see cref="Planner.Stops"/>). <paramref name="Spent"/>: its last unit too.</summary>
public readonly record struct Unstocked(string Item, bool Spent, bool Carried, Fetch From);

static class Planner
{
    /// <summary>How many skill levels better someone else must be to take a station from the one who has it.</summary>
    public const float Margin = 5;
    /// <summary>Everyone's labouring runs ahead of their other skills, so between stations it counts for less, or a good farmer would go to the mine.</summary>
    const float LabourWeight = 0.25f;
    const int Labouring = 3;
    public const int MostBackups = 8, MostDummies = 4, MostFills = 2, MostHauls = 8;
    /// <summary>How long a station has to be shut before the people at it are taken off, in game hours (about 16 seconds at speed 1).</summary>
    public const double CloseDelayHours = 0.15;
    /// <summary>What a step of <see cref="PlanStation.Need"/> adds to a skill: as much as it takes to take a station from someone.</summary>
    const float NeedStep = Margin;
    /// <summary>How long a job someone was called back from stays off their list, in game hours.</summary>
    public const double BarHours = 0.5;
    /// <summary>Standing on a job without working this long (about 16 s) means it goes nowhere. Moving further than that, or a look later than this
    /// after the last, starts the watch anew.</summary>
    const double StallHours = 0.15, RestartHours = 0.02;
    const float Stir = 5;
    /// <summary>A load worth fetching is this share of the output beside the storage, rising to the other at <see cref="FarLoad"/> and beyond.</summary>
    const double NearShare = 0.2, FarShare = 0.8;
    const float FarLoad = 1500;
    /// <summary>Who leaves other work for a harvest has at least about this many hours of it.</summary>
    const double HandHours = 1;
    /// <summary>For someone with no station a load this full is worth any walk: they have the time, but nobody walks far for one unit.</summary>
    const double SpareShare = 0.4;
    /// <summary>With more than this between a machine and its storage, the one working it is there with the load before anyone sent for it.</summary>
    const float OwnCarry = 1000;
    /// <summary>Above these shares of what the storages could hold the need is 2, 1 and 0; a share has to pass one by <see cref="Slack"/> to count.</summary>
    static readonly float[] Stocked = [0.25f, 0.6f, 0.9f];
    const float Slack = 0.05f;
    /// <summary>How many units there have to be again before a station that ran out of something takes people (fewer if its input holds fewer).</summary>
    const int Restock = 3;

    #region Stock, loads and walls

    /// <summary>How many units a machine that far off has to hold for a trip.</summary>
    public static int LoadFor(int cap, float distance) =>
        (int)Math.Ceiling(cap * (NearShare + (FarShare - NearShare) * Math.Min(distance / FarLoad, 1)) - 1e-6);

    /// <summary>How many people a harvest of that many hours of work is worth calling: one for each begun hour.</summary>
    public static int HandsFor(double hours) => Math.Max(1, (int)Math.Ceiling(hours / HandHours - 1e-6));

    /// <summary><see cref="LoadFor"/> for someone with nothing else to do.</summary>
    public static int SpareLoadFor(int cap, float distance) => Math.Min(LoadFor(cap, distance), (int)Math.Ceiling(cap * SpareShare - 1e-6));

    /// <summary>
    /// How short the base is of something, 0 to 3, from how full of it the storages could be (<paramref name="fill"/>). <paramref name="was"/> (-1: not
    /// known) stays until the share is clearly past a border.
    /// </summary>
    public static int Need(float fill, int was)
    {
        int Plain(float at) => 3 - Stocked.Count(b => at >= b);
        return was < 0 ? Plain(fill) : Math.Clamp(was, Plain(fill + Slack), Plain(fill - Slack));
    }

    /// <summary>Whether what an automatic machine holds is worth walking there for; a full one always is.</summary>
    public static bool WorthTaking(int count, int cap, float distance) => count > 0 && count >= LoadFor(cap, distance);

    /// <summary>Whether an input is worth bringing something: not for the one unit drawn right after a fill, unless it has run out.</summary>
    public static bool WorthFilling(int count, int room) => room > 1 || room > 0 && count == 0;

    /// <summary>The watch on someone who stands on a job without working (<see cref="Still"/>): where they were a look ago, this one added.</summary>
    public static Still Watch(Still? was, string site, float x, float z, double now) =>
        was is { } w && w.Site == site && now - w.Seen <= RestartHours && (x - w.X) * (x - w.X) + (z - w.Z) * (z - w.Z) <= Stir * Stir
            ? w with { Seen = now }
            : new Still(site, x, z, now, now);

    /// <summary>Whether that has gone on so long that the job is stuck.</summary>
    public static bool Stalled(Still still) => still.Seen - still.Since > StallHours;

    /// <summary>
    /// Whether what a station makes has nowhere to go (<see cref="NoRoom"/>), from what there is of it: <paramref name="stored"/> in the storages and
    /// <paramref name="room"/> left in them, <paramref name="accepted"/> when any takes it at all, the room in the <paramref name="inputs"/> of other
    /// machines, how much is <paramref name="lying"/> in storages and outputs, how much is <paramref name="carried"/> in packs, and whether anyone free
    /// has <paramref name="packRoom"/> for one more. <paramref name="waits"/>: a <see cref="JobKind.Wait"/> job can be given for a storage that takes
    /// it, so it stays in the station while there is no room, and what is in packs says nothing of it.
    /// </summary>
    public static bool Clogged(bool was, int count, int cap, bool accepted, int stored, int room, int inputs, int lying, int carried, bool packRoom,
        bool waits = true)
    {
        // What is in the packs goes into the inputs first.
        int fill = Math.Max(0, inputs - carried);
        // With no storage for it the operator packs a full output and works on, so it stops only when the packs are full as well.
        if (!accepted) return count >= cap && fill == 0 && !packRoom;
        if (waits) return NoRoom(was, count, cap, room + inputs, stored + room + inputs);
        // No such job (another mod runs every storage that takes it): the operator packs it, so what is carried counts against the storages, or
        // every pack fills. Not while there is too little lying to fetch: closed then, whoever uses it would stand as well, with it all in the packs.
        int packs = lying >= Restock ? carried : 0;
        return NoRoom(was, count + packs, cap, room + fill, stored + room + fill);
    }

    /// <summary>
    /// Whether a full output has no room to go to. Once so, it stays so until half an output fits again (in it and the storages together), so a unit or
    /// two taken do not send anyone to and fro.
    /// </summary>
    /// <param name="room">What the storages still take of it, of <paramref name="capacity"/> in all.</param>
    public static bool NoRoom(bool was, int count, int cap, int room, int capacity) =>
        count >= cap && room == 0 || was && room + Math.Max(0, cap - count) < (Math.Min(cap, capacity) + 1) / 2;

    /// <summary>
    /// Whether something a machine takes is gone. Once so, it takes a few units, or a machine full of it, before it counts as there again.
    /// </summary>
    /// <param name="capacity">What the machine's input holds.</param>
    /// <param name="full">A machine that makes it is full, so there will be no more until some is taken.</param>
    public static bool NoInput(bool was, int stock, int capacity, bool full) => stock == 0 || was && !full && stock < Math.Min(Restock, capacity);

    /// <summary>
    /// The input that keeps someone from working a machine; null when none does. Of what the machine holds none of, in the game's order, an operator
    /// sets off for the first they have a place to fetch from, with its last unit still being worked too. Who stays inside is called back from a place
    /// beyond the walls and the next would be sent, so that keeps them off as much as a spent input with no place at all. What they carry needs no
    /// trip.
    /// </summary>
    public static string? Stops(IReadOnlyList<Unstocked> inputs, bool leaves)
    {
        bool first = !inputs.Any(i => i.Carried);
        foreach (var input in inputs)
        {
            if (input.Carried) continue;
            if (input.From == Fetch.Nowhere)
            {
                if (input.Spent) return input.Item;
                continue;
            }
            if ((first || input.Spent) && !leaves && input.From == Fetch.Beyond) return input.Item;
            first = false;
        }
        return null;
    }

    /// <summary>
    /// For a save of before 0.3.0: with the old clan-wide switch on everyone may leave the walls, else only those whose own station (<paramref
    /// name="post"/>) lies outside now.
    /// </summary>
    public static WallRule Settled(bool oldSwitch, string post, ICollection<string> outside) =>
        oldSwitch || outside.Contains(post) ? WallRule.Leave : WallRule.Stay;

    #endregion

    #region Kinds of station

    static readonly int[] SmithingStats = [7, 8, 38];

    /// <summary>
    /// The column of a station, from its record: <paramref name="function"/> and <paramref name="stat"/> are the building functionality's,
    /// <paramref name="food"/> whether what it makes is eaten as it is.
    /// </summary>
    public static Category CategoryOf(bool training, bool research, bool farm, bool crafting, int function, int stat, bool food)
    {
        if (training) return Category.Train;
        if (research) return Category.Research;
        if (farm) return Category.Farm;
        if (function is 1 or 26 or 27) return Category.Mine;      // mine, rain collector, natural mine
        if (stat == 13) return Category.Cook;                     // Cooking: stoves and stills
        if (stat == 12) return Category.Farm;                     // Farming: the grain silo
        if (food) return Category.Cook;
        if (SmithingStats.Contains(stat)) return Category.Smith;
        if (crafting) return Category.Craft;
        if (function is 4 or 14) return Category.Refine;          // refinery, item furnace
        return stat == 4 ? Category.Research : Category.Craft;
    }

    /// <summary>
    /// The items that are food or go into food: what is eaten, then everything a recipe for one of those takes, and so on. The same set whatever the
    /// order of <paramref name="recipes"/>.
    /// </summary>
    public static SortedSet<string> FoodChain(IEnumerable<string> eaten, IReadOnlyList<(string Made, IReadOnlyList<string> From)> recipes)
    {
        var food = new SortedSet<string>(eaten, StringComparer.Ordinal);
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var (made, from) in recipes)
                if (food.Contains(made))
                    foreach (string item in from) grew |= food.Add(item);
        }
        return food;
    }

    #endregion

    /// <summary>
    /// Whether a station takes people, from why it would not now (<paramref name="now"/>): it opens at once, and closes on those at it only when it
    /// has been shut for <see cref="CloseDelayHours"/>, so nobody is sent to and fro by a machine that flickers. With nobody at it, it is shut at once.
    /// </summary>
    public static StationState Settle(SortedDictionary<string, double> shutSince, string site, StationState now, bool staffed, double hours)
    {
        if (now == StationState.Open)
        {
            shutSince.Remove(site);
            return StationState.Open;
        }
        if (!shutSince.TryGetValue(site, out double since)) shutSince[site] = since = staffed ? hours : double.NegativeInfinity;
        return hours - since >= CloseDelayHours ? now : StationState.Open;
    }

    public static PlanResult Plan(PlanInput input, ClanMemory memory)
    {
        var (people, stations) = (input.People, input.Stations);
        int n = people.Count, m = stations.Count;
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int s = 0; s < m; s++) index[stations[s].Site] = s;

        // The order stations are offered in and listed in: the grid's columns, food first, then by site.
        int[] order = [.. Enumerable.Range(0, m).OrderBy(s => stations[s].Category).ThenBy(s => stations[s].Food ? 0 : 1).ThenBy(s => stations[s].Site, StringComparer.Ordinal)];
        var rank = new int[m];
        for (int k = 0; k < m; k++) rank[order[k]] = k;

        var want = new int[m];
        for (int s = 0; s < m; s++)
        {
            var at = stations[s];
            int most = at.Setting.Workers > 0 ? at.Setting.Workers : at.Hands > 0 ? at.Hands : at.Seats;
            want[s] = at.Closed || at.Setting.Rule == StationRule.Off ? 0 : Math.Min(most, at.Seats);
        }

        byte LevelOf(int p, int s) => people[p].Grid[(int)stations[s].Category];

        bool Fits(int p, int s)
        {
            var (who, at) = (people[p], stations[s]);
            if (LevelOf(p, s) == Priority.Off || !who.Reach[s] || who.Bars(at.Category == Category.Train ? JobKind.Train : JobKind.Operate, at.Site)) return false;

            float skill = who.Skill(at.Stat);
            if (at.Cap > 0 && skill >= at.Cap) return false;
            return at.Setting.Rule switch
            {
                StationRule.Off => false,
                StationRule.AtLeast => skill >= at.Setting.Threshold,
                StationRule.Below => skill < at.Setting.Threshold,
                _ => true,
            };
        }

        // For each rock, the mines of the same ore to fill before it.
        var nearer = new int[m][];
        for (int s = 0; s < m; s++)
        {
            var at = stations[s];
            nearer[s] = at.Walk <= 0 || at.Ore.Length == 0 ? [] : [.. Enumerable.Range(0, m).Where(t => t != s && want[t] > 0 && stations[t].Ore == at.Ore
                && (stations[t].Walk < at.Walk || stations[t].Walk == at.Walk && t < s))];
        }
        bool chained = nearer.Any(t => t.Length > 0);

        var held = new Held[n];
        var had = new int[n];          // the station they are remembered at, -1 none
        var primary = new int[n];
        var occupied = new int[m];
        var saved = new int[m];        // seats held for those on an errand who are not placed yet
        var incumbents = new int[m];
        var reclaimed = new bool[m];   // someone who was out is back for it
        for (int p = 0; p < n; p++)
        {
            primary[p] = -1;
            held[p] = memory.People.TryGetValue(people[p].Id, out var known) ? known : new Held(people[p].At, PersonState.Free);
            had[p] = held[p].Site.Length > 0 && index.TryGetValue(held[p].Site, out int s) ? s : -1;
            if (had[p] < 0) continue;

            switch (people[p].State)
            {
                case PersonState.Claimed:
                    incumbents[had[p]]++;
                    saved[had[p]]++;
                    break;
                case PersonState.Free:
                    incumbents[had[p]]++;
                    if (held[p].State == PersonState.Out) reclaimed[had[p]] = true;
                    break;
                case PersonState.Out:
                    if (Fits(p, had[p]) && want[had[p]] > 0) primary[p] = had[p];
                    break;
            }
        }

        // By station, how many who have a place there are still to be placed.
        var due = new int[m];
        if (input.Calm)
            for (int p = 0; p < n; p++)
                if (had[p] >= 0 && people[p].State == PersonState.Free && Fits(p, had[p])) due[had[p]]++;

        // Whether a nearer mine of the same ore still has room for them.
        bool Waits(int p, int s) => nearer[s].Any(t => occupied[t] + saved[t] + (had[p] == t ? 0 : due[t]) < want[t] && Fits(p, t));

        // Stations of their own: a person's 1s before their 2s; with equal numbers the better fit first. Within a number: the stations that pick by
        // skill, then those that take anyone, then training; one person per station before a second anywhere.
        static int Pass(PlanStation s) => s.Category == Category.Train ? 2 : s.Setting.Rule is StationRule.Anyone or StationRule.Lowest ? 1 : 0;
        int deepest = m == 0 ? 0 : want.Max();
        var pairs = new List<(float Value, bool Returning, bool Keeps, int Others, int Rank, int P, int S)>();
        for (int level = Priority.First; level <= Priority.Last; level++)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                pairs.Clear();
                for (int p = 0; p < n; p++)
                {
                    // Someone on an errand is shared out in the same turn as when they were free, so nobody else moves, but only to the station they have.
                    bool errand = people[p].State == PersonState.Claimed;
                    if (people[p].State == PersonState.Out || primary[p] >= 0) continue;
                    for (int s = 0; s < m; s++)
                    {
                        var at = stations[s];
                        if (Pass(at) != pass || LevelOf(p, s) != level || (errand ? had[p] != s || occupied[s] >= want[s] : occupied[s] + saved[s] >= want[s] || !Fits(p, s))) continue;

                        bool keeps = had[p] == s, returning = keeps && held[p].State == PersonState.Out;
                        float bonus = keeps && !input.Fresh && (returning || !reclaimed[s]) ? Margin : 0;
                        float skill = people[p].Skill(at.Stat);
                        float value = at.Setting.Rule == StationRule.Lowest ? 100 - skill : skill;
                        if (at.Stat == Labouring) value *= LabourWeight;
                        // Keeping the place is worth the same at every station: weighted with the skill, miners would swap over a point or two.
                        value += bonus;
                        // What the base has least of comes first, ahead of small differences in skill.
                        value += NeedStep * at.Need;
                        pairs.Add((value, returning, keeps, incumbents[s] - (keeps ? 1 : 0), rank[s], p, s));
                    }
                }
                pairs.Sort(static (a, b) =>
                    b.Value != a.Value ? b.Value.CompareTo(a.Value)
                    : a.Returning != b.Returning ? b.Returning.CompareTo(a.Returning)
                    : a.Keeps != b.Keeps ? b.Keeps.CompareTo(a.Keeps)
                    : a.Others != b.Others ? a.Others.CompareTo(b.Others)
                    : a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank)
                    : a.P.CompareTo(b.P));
                // Again for those who waited for a nearer mine that has filled up since.
                for (bool again = true; again;)
                {
                    again = false;
                    for (int crew = 1; crew <= deepest; crew++)
                    {
                        foreach (var pair in pairs)
                        {
                            bool errand = people[pair.P].State == PersonState.Claimed;
                            if (primary[pair.P] >= 0 || occupied[pair.S] >= Math.Min(crew, want[pair.S]) || !errand && occupied[pair.S] + saved[pair.S] >= want[pair.S]) continue;
                            if (!errand && (Waits(pair.P, pair.S) || !pair.Keeps && occupied[pair.S] + saved[pair.S] + due[pair.S] >= want[pair.S])) continue;
                            primary[pair.P] = pair.S;
                            occupied[pair.S]++;
                            if (errand) saved[pair.S]--;
                            // Someone who had another place leaves it open.
                            else if (input.Calm && had[pair.P] >= 0 && Fits(pair.P, had[pair.P]) && due[had[pair.P]]-- > 0 && !pair.Keeps) again = true;
                            again |= chained;
                        }
                    }
                }
            }
        }

        // They keep it whatever has changed about it meanwhile.
        for (int p = 0; p < n; p++)
            if (people[p].State == PersonState.Claimed && primary[p] < 0 && had[p] >= 0)
            {
                primary[p] = had[p];
                occupied[had[p]]++;
                saved[had[p]]--;
            }

        var next = new ClanMemory();
        var helping = new int[n];
        Array.Fill(helping, -1);
        var filling = new List<int>[n];
        var feeding = new List<int>[n];
        for (int p = 0; p < n; p++) (filling[p], feeding[p]) = ([], []);
        var free = Enumerable.Range(0, n).Where(p => people[p].State == PersonState.Free).ToArray();
        // Someone on an errand is back soon: what they help with and what they fill stays theirs, so nobody else's list changes while they are away.
        var away = Enumerable.Range(0, n).Where(p => people[p].State == PersonState.Claimed).ToArray();
        int Own(int p) => primary[p] < 0 ? Priority.Last + 1 : LevelOf(p, primary[p]);

        if ((input.Settings & BaseSettings.HarvestCrews) != 0)
        {
            int[] ripe = [.. order.Where(s => stations[s].Ripe && want[s] > 0).OrderBy(s => stations[s].Food ? 0 : 1).ThenBy(s => rank[s])];
            var there = (int[])occupied.Clone();
            bool CanHelp(int p, int s) => helping[p] < 0 && primary[p] != s && Fits(p, s);

            // Those who were at it last time stay.
            foreach (int p in away)
                if (memory.Harvest.TryGetValue(people[p].Id, out string? site) && index.TryGetValue(site, out int s) && ripe.Contains(s))
                {
                    helping[p] = s;
                    there[s]++;
                }
            foreach (int p in free)
                if (memory.Harvest.TryGetValue(people[p].Id, out string? site) && index.TryGetValue(site, out int s) && ripe.Contains(s)
                    && there[s] < want[s] && CanHelp(p, s))
                {
                    helping[p] = s;
                    there[s]++;
                }
            // Then one more for each in turn: first those whose own station does not come before it, by their number and their skill.
            var queues = ripe.Select(s => new Queue<int>(free.Where(p => Fits(p, s) && primary[p] != s)
                .OrderBy(p => Own(p) < LevelOf(p, s) ? 1 : 0).ThenBy(p => LevelOf(p, s))
                .ThenByDescending(p => people[p].Skill(stations[s].Stat)).ThenBy(p => p))).ToArray();
            for (bool more = true; more;)
            {
                more = false;
                for (int k = 0; k < ripe.Length; k++)
                {
                    int s = ripe[k];
                    while (there[s] < want[s] && queues[k].TryDequeue(out int p))
                    {
                        if (!CanHelp(p, s)) continue;
                        helping[p] = s;
                        there[s]++;
                        more = true;
                        break;
                    }
                }
            }
            foreach (int p in free.Concat(away))
                if (helping[p] >= 0) next.Harvest[people[p].Id] = stations[helping[p]].Site;
        }

        if ((input.Settings & BaseSettings.TopUp) != 0)
        {
            // A machine that ran empty and has nobody is filled until it takes no more.
            int[] needy = [.. order.Where(s => stations[s] is { Fillable: true } at && want[s] > 0 && occupied[s] == 0
                && (at.Empty || at.Room && memory.Fills.ContainsKey(at.Site))).OrderBy(s => stations[s].Food ? 0 : 1).ThenBy(s => rank[s])];
            bool CanFill(int p, int s) => filling[p].Count < MostFills && LevelOf(p, s) != Priority.Off && people[p].Reach[s]
                && !people[p].Bars(JobKind.Haul, stations[s].Site);
            foreach (int s in needy)
            {
                int filler = -1;
                if (memory.Fills.TryGetValue(stations[s].Site, out ulong last))
                {
                    foreach (int p in away)
                        if (people[p].Id == last) filler = p;
                    foreach (int p in free)
                        // Not if their own station has come to run before this one and someone else's has not.
                        if (people[p].Id == last && CanFill(p, s) && (Own(p) >= LevelOf(p, s) || !free.Any(o => CanFill(o, s) && Own(o) >= LevelOf(o, s)))) filler = p;
                }
                if (filler < 0)
                {
                    bool Picky(int p) => primary[p] >= 0 && stations[primary[p]].Setting.Rule is StationRule.Best or StationRule.AtLeast;
                    float Weight(int p) => primary[p] < 0 ? 0 : people[p].Skill(stations[primary[p]].Stat) * (stations[primary[p]].Stat == Labouring ? LabourWeight : 1);
                    filler = free.Where(p => CanFill(p, s)).OrderBy(p => filling[p].Count).ThenBy(p => Own(p) < LevelOf(p, s) ? 1 : 0)
                        .ThenBy(p => people[p].Grid[(int)Category.Haul] == Priority.Off ? 1 : 0).ThenBy(p => Picky(p) ? 1 : 0).ThenBy(Weight).ThenBy(p => p)
                        .DefaultIfEmpty(-1).First();
                }
                if (filler < 0) continue;

                filling[filler].Add(s);
                next.Fills[stations[s].Site] = people[filler].Id;
            }
            // An automatic machine (a generator) has nobody of its own, and who hauls gets to it only when their own work is done: when it runs low one
            // person brings it more before that.
            for (int k = 0; k < input.Autos.Count; k++)
            {
                string site = input.Autos[k];
                bool known = memory.Fills.TryGetValue(site, out ulong last);
                if (input.Feeds?[k] is not { } feed || !(feed.Empty || feed.Room && known)) continue;

                bool CanFeed(int p) => feeding[p].Count < MostFills && people[p].Autos[k] && people[p].Grid[(int)Category.Haul] != Priority.Off && !people[p].Bars(JobKind.Haul, site);
                int feeder = known ? away.Where(p => people[p].Id == last).Concat(free.Where(p => people[p].Id == last && CanFeed(p))).DefaultIfEmpty(-1).First() : -1;
                if (feeder < 0)
                    feeder = free.Where(CanFeed).OrderBy(p => feeding[p].Count + filling[p].Count).ThenBy(p => primary[p] < 0 ? 0 : 1).ThenBy(p => LevelOfHaul(p))
                        .ThenBy(p => primary[p] < 0 ? 0 : people[p].Skill(stations[primary[p]].Stat)).ThenBy(p => p).DefaultIfEmpty(-1).First();
                if (feeder < 0) continue;

                feeding[feeder].Add(k);
                next.Fills[site] = people[feeder].Id;
            }
            byte LevelOfHaul(int p) => people[p].Grid[(int)Category.Haul];
        }

        var workers = new SortedDictionary<string, List<ulong>>(StringComparer.Ordinal);
        for (int s = 0; s < m; s++) workers[stations[s].Site] = [];
        var jobs = new SortedDictionary<ulong, List<Job>>();
        var storeAt = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int k = 0; k < input.Stores.Count; k++) storeAt[input.Stores[k]] = k;
        // Whether more will come to a machine: someone is at it, or it runs by itself.
        bool Grows(Load load) => load.Auto || index.TryGetValue(load.Site, out int s) && occupied[s] > 0;
        // Someone free who has the station carries its goods off when it is full (a full pack keeps people from being placed).
        bool Carried(Load load) => !load.Auto && index.TryGetValue(load.Site, out int s)
            && Enumerable.Range(0, n).Any(p => people[p].State == PersonState.Free && (primary[p] == s || helping[p] == s));
        // Without other work: no station, or a dummy that comes after their hauling.
        bool[] idle = [.. Enumerable.Range(0, n).Select(p => people[p].State == PersonState.Free && helping[p] < 0
            && (primary[p] < 0 || stations[primary[p]].Category == Category.Train && people[p].Grid[(int)Category.Haul] <= LevelOf(p, primary[p])))];
        // Whoever got no station has the time for smaller loads.
        var hauls = Hauls(people, input, Grows, Carried, [.. Enumerable.Range(0, n).Select(p => people[p].State == PersonState.Free && primary[p] < 0 && helping[p] < 0 && filling[p].Count == 0)], idle);
        var load = new int[m];
        for (int p = 0; p < n; p++)
        {
            var who = people[p];
            // Kept for the next plan: where they are, or, while they are busy or out, where they were.
            string site = who.State == PersonState.Free ? primary[p] < 0 ? "" : stations[primary[p]].Site : held[p].Site;
            next.People[who.Id] = new Held(site, who.State);
            if (who.State != PersonState.Out)
            {
                if (primary[p] >= 0) workers[stations[primary[p]].Site].Add(who.Id);
                if (helping[p] >= 0) workers[stations[helping[p]].Site].Add(who.Id);
                foreach (int s in filling[p])
                    if (s != helping[p]) workers[stations[s].Site].Add(who.Id);
            }
            // Built for someone on an errand too, though not written: their backups count in how the others' are spread.
            var list = List(p);
            if (who.State != PersonState.Claimed) jobs[who.Id] = list;
        }
        return new PlanResult(jobs, workers, next);

        // A person's job list: by their numbers, and within a number as the columns run.
        List<Job> List(int p)
        {
            var who = people[p];
            int own = primary[p];
            var others = new List<int>();
            var dummies = new List<int>();
            if ((input.Settings & BaseSettings.Backups) != 0)
            {
                // Stations with room left over; what they have listed already stays first, the rest is spread.
                foreach (int s in Enumerable.Range(0, m)
                    .Where(s => s != own && s != helping[p] && occupied[s] < want[s] && !filling[p].Contains(s) && Fits(p, s) && !Waits(p, s))
                    .OrderBy(s => LevelOf(p, s)).ThenBy(s => who.Listed[s] ? 0 : 1).ThenBy(s => load[s]).ThenBy(s => stations[s].Food ? 0 : 1)
                    .ThenByDescending(s => who.Skill(stations[s].Stat)).ThenBy(s => rank[s]))
                {
                    var into = stations[s].Category == Category.Train ? dummies : others;
                    if (into.Count >= (into == dummies ? MostDummies : MostBackups)) continue;
                    into.Add(s);
                    if (who.State != PersonState.Out) load[s]++;
                }
                others.Sort((a, b) => rank[a].CompareTo(rank[b]));
                dummies.Sort((a, b) => rank[a].CompareTo(rank[b]));
            }

            var list = new List<Job>();
            void Add(JobKind kind, string site = "")
            {
                var job = new Job(kind, site);
                if (!list.Contains(job) && !who.Bars(kind is JobKind.Fill or JobKind.Wait ? JobKind.Haul : kind, site)) list.Add(job);
            }
            for (int level = Priority.First; level <= Priority.Last; level++)
            {
                if (who.Grid[(int)Category.Medic] == level)
                {
                    Add(JobKind.Medic);
                    Add(JobKind.RepairRobot);
                    Add(JobKind.Splint);
                    Add(JobKind.Rescue);
                    Add(JobKind.PutInBed);
                }
                if (who.Grid[(int)Category.Build] == level) Add(JobKind.Build);
                if (helping[p] >= 0 && LevelOf(p, helping[p]) == level) Add(JobKind.Operate, stations[helping[p]].Site);
                // Filled is soon done, their own station never: behind it they would not get to the filling at all.
                foreach (int s in filling[p])
                    if (Math.Min(LevelOf(p, s), Own(p)) == level) Add(JobKind.Fill, stations[s].Site);
                foreach (int k in feeding[p])
                    if (Math.Min(who.Grid[(int)Category.Haul], Own(p)) == level) Add(JobKind.Fill, input.Autos[k]);
                if (own >= 0 && LevelOf(p, own) == level && stations[own].Category != Category.Train) Add(JobKind.Operate, stations[own].Site);
                foreach (int s in others)
                    if (LevelOf(p, s) == level) Add(JobKind.Operate, stations[s].Site);
                if (who.Grid[(int)Category.Haul] == level)
                {
                    foreach (int k in hauls[p]) Add(JobKind.Haul, input.Stores[k]);
                    for (int k = 0; k < input.Autos.Count; k++)
                        if (who.Autos[k])
                        {
                            Add(JobKind.Auto, input.Autos[k]);
                            // Bringing it more is the same job in the game.
                            if (!feeding[p].Contains(k)) Add(JobKind.Haul, input.Autos[k]);
                        }
                }
                if (own >= 0 && LevelOf(p, own) == level && stations[own].Category == Category.Train) Add(JobKind.Train, stations[own].Site);
                foreach (int s in dummies)
                    if (LevelOf(p, s) == level) Add(JobKind.Train, stations[s].Site);
            }
            // Last of all, so it takes nobody from their station: for each full storage of what a listed station makes, a "Hauling to" job. The game
            // asks only that it is on the list. Someone who does not haul gets none that could send them for something else the storage takes.
            foreach (var job in list.ToArray())
            {
                if (job.Kind != JobKind.Operate || stations[index[job.Site]].FullStores is not { } goods) continue;
                foreach (string[] takers in goods)
                    foreach (string store in takers)
                    {
                        if (!storeAt.TryGetValue(store, out int k) || !who.Stores[k] || who.Bars(JobKind.Haul, store)
                            || who.Grid[(int)Category.Haul] == Priority.Off && input.Loads?[k]?.Sends == true) continue;
                        if (!list.Contains(new(JobKind.Haul, store))) Add(JobKind.Wait, store);
                        break;
                    }
            }
            return list;
        }
    }

    /// <summary>
    /// Which storages each person hauls to: only those with something worth the walk (<see cref="LoadFor"/>; for someone with no station, <paramref
    /// name="spare"/>, <see cref="SpareLoadFor"/>), and those they carry goods for or are on a
    /// trip for, which come first in the list; then those with a full machine. At most <see cref="MostHauls"/>, more only when those with the same number
    /// for hauling are too few to go round. Each number is shared out by itself, so the few who haul first still see to every storage (the 1 Optimize
    /// gives to one person included): the storages with the fewest of them first, then those someone hauls to already. Someone on an errand keeps their
    /// share, so nobody else's list changes while they are away; someone who is out takes none from the others.
    /// A far machine that <paramref name="carried"/> says its own worker empties is nobody's walk, and of the <paramref name="idle"/> one load is
    /// one person's, the lower Haul number first: two sent for it would find it gone.
    /// </summary>
    static int[][] Hauls(IReadOnlyList<PlanPerson> people, PlanInput input, Func<Load, bool> grows, Func<Load, bool> carried, bool[] spare, bool[] idle)
    {
        int stores = input.Stores.Count;
        bool Waiting(int k, bool leaves, bool idle = false) => input.Loads?[k] is not { } at || at.Loose || leaves && at.LooseOutside
            || at.Pick is { } pick && (leaves || !pick.Outside)
                // A full machine behind one that will not fill up: that one has to be emptied first, however little it holds.
                && (pick.Count >= (idle ? SpareLoadFor(pick.Cap, pick.Distance) : LoadFor(pick.Cap, pick.Distance)) || at.Behind is { } behind && (leaves || !behind.Outside) && !grows(pick));
        bool Full(int k) => input.Loads?[k] is { Pick: { } pick } at && (pick.Full || at.Behind is not null && !grows(pick));
        int busy = Enumerable.Range(0, stores).Count(k => Waiting(k, leaves: true));

        var haulers = new int[Priority.Last + 1];
        foreach (var p in people)
            if (p.State != PersonState.Out) haulers[p.Grid[(int)Category.Haul]]++;
        var served = new int[Priority.Last + 1, stores];
        var shares = new int[people.Count][];
        var sent = new bool[stores];
        bool Theirs(int k) => input.Loads?[k] is { Loose: false, Pick: { Cap: > 0, Distance: > OwnCarry } pick } && carried(pick);
        // The order within one number stays that of the people, which is what the shares below go by.
        foreach (int p in Enumerable.Range(0, people.Count).OrderBy(p => people[p].Grid[(int)Category.Haul]).ThenBy(p => p))
        {
            var who = people[p];
            int level = who.Grid[(int)Category.Haul];
            if (level == Priority.Off)
            {
                shares[p] = [];
                continue;
            }
            bool Under(int k) => who.Carries?[k] == true;
            int[] open = [.. Enumerable.Range(0, stores).Where(k => who.Stores[k] && !who.Bars(JobKind.Haul, input.Stores[k])
                && (Under(k) || !Theirs(k) && !(idle[p] && sent[k]) && Waiting(k, who.Leaves, spare[p])))];
            int most = haulers[level] == 0 ? MostHauls : Math.Max(MostHauls, (busy + haulers[level] - 1) / haulers[level]);
            shares[p] = [.. open.OrderBy(k => Under(k) ? 0 : 1).ThenBy(k => served[level, k]).ThenBy(k => Full(k) ? 0 : 1).ThenBy(k => who.Hauled?[k] == true ? 0 : 1)
                .ThenBy(k => k).Take(Math.Max(most, open.Count(Under))).OrderBy(k => Under(k) ? 0 : 1).ThenBy(k => Full(k) ? 0 : 1).ThenBy(k => k)];
            if (who.State != PersonState.Out)
                foreach (int k in shares[p])
                {
                    served[level, k]++;
                    // Things on the ground are many walks, not one.
                    if (idle[p] && input.Loads?[k] is { Loose: false }) sent[k] = true;
                }
        }
        return shares;
    }

    #region First fill

    /// <summary>
    /// The first row of the grid: 2 where their skill is good, 3 elsewhere, Train 4, and no medic without a first aid kit. Labouring runs high in
    /// everyone, so it takes more to count as good.
    /// </summary>
    public static byte[] FirstRow(float[] skills, bool kit)
    {
        const float Good = 20, GoodLabour = 40;
        float Skill(int stat) => stat < skills.Length ? skills[stat] : 0;
        byte Row(bool good) => good ? (byte)2 : (byte)3;

        var grid = new byte[Priority.Columns];
        Array.Fill(grid, (byte)3);
        grid[(int)Category.Medic] = kit ? Row(Skill(9) >= Good) : Priority.Off;
        grid[(int)Category.Build] = Row(Skill(5) >= Good);
        grid[(int)Category.Farm] = Row(Skill(12) >= Good);
        grid[(int)Category.Cook] = Row(Skill(13) >= Good);
        grid[(int)Category.Mine] = grid[(int)Category.Refine] = Row(Skill(Labouring) >= GoodLabour);
        grid[(int)Category.Research] = Row(Skill(4) >= Good);
        grid[(int)Category.Smith] = Row(SmithingStats.Any(s => Skill(s) >= Good));
        grid[(int)Category.Craft] = Row(Skill(6) >= Good || Skill(9) >= Good);
        grid[(int)Category.Train] = Priority.Last;
        // Handling the dead is only for those a player picks.
        grid[(int)Category.CleanUp] = Priority.Off;
        // As is who mans the turrets.
        grid[(int)Category.Guard] = Priority.Off;
        return grid;
    }

    #endregion

    #region Optimize

    const int Parts = 64;
    const int Science = 4, Engineering = 5, Robotics = 6, Medic = 9, Farming = 12, Cooking = 13;

    /// <summary>
    /// The kinds of work a base has, each with the stats that say who is good at it. A column with a station has that station's stats. Two have no
    /// station: there is always someone to treat and something to build or mend. Train is never here, and neither is hauling: a 1 for it would come
    /// before their own station, whose workers carry off what they make themselves, and who has no station hauls anyway.
    /// </summary>
    public static SortedDictionary<Category, int[]> BaseWork(IEnumerable<(Category Column, int Stat)> stations)
    {
        var stats = new SortedDictionary<Category, SortedSet<int>>();
        foreach (var (column, stat) in stations)
        {
            if (column is Category.Train or Category.Medic or Category.Build or Category.Haul) continue;
            if (!stats.TryGetValue(column, out var found)) stats[column] = found = [];
            if (stat > 0) found.Add(stat);
        }
        var work = new SortedDictionary<Category, int[]> { [Category.Medic] = [Medic], [Category.Build] = [Engineering] };
        foreach (var (column, found) in stats) work[column] = found.Count > 0 ? [.. found] : Usual(column);
        return work;

        // For a station whose record names no stat.
        static int[] Usual(Category column) => column switch
        {
            Category.Farm => [Farming],
            Category.Cook => [Cooking],
            Category.Research => [Science],
            Category.Smith => SmithingStats,
            Category.Craft => [Engineering, Robotics],
            _ => [Labouring],
        };
    }

    /// <summary>
    /// The team's rows of the grid. Everyone starts from their <see cref="FirstRow"/> (2 where good, 3 elsewhere, Train 4), a column a player emptied
    /// stays empty, Clean up and Guard stay as they are. The medic's 1 goes to the highest Field medic of those with a first aid kit (of all, if nobody
    /// has one), on top of their share: the medic jobs run only while someone is hurt. Then one 1 for each other kind of work in <paramref
    /// name="work"/>: the choice with the most skill over the whole team in which nobody holds more 1s than their even share (more only when some kind
    /// would get nobody otherwise). Skills count by whole levels; between equally good choices the lower id takes the earlier columns. Nothing but the
    /// arguments decides, so the same team gets the same grid again. A kept cell stays as it is; a kept 1 is that work's 1 and counts in the share.
    /// </summary>
    /// <param name="keep">Who has a 1 now keeps it unless someone is more than <see cref="Margin"/> levels better.</param>
    public static SortedDictionary<ulong, byte[]> TeamGrid(IReadOnlyList<TeamMember> team, IReadOnlyDictionary<Category, int[]> work, bool keep = false)
    {
        var people = team.OrderBy(p => p.Id).ToArray();
        var grids = new SortedDictionary<ulong, byte[]>();
        foreach (var person in people)
        {
            var row = FirstRow(person.Skills, person.Kit || person.Grid[(int)Category.Medic] != Priority.Off);
            for (int c = 0; c < row.Length; c++)
                if ((person.Emptied & 1 << c) != 0) row[c] = Priority.Off;
            row[(int)Category.CleanUp] = person.Grid[(int)Category.CleanUp];
            row[(int)Category.Guard] = person.Grid[(int)Category.Guard];
            for (int c = 0; c < row.Length; c++)
                if (Stays(person, (Category)c)) row[c] = person.Grid[c];
            grids[person.Id] = row;
        }

        // The columns somebody can take that no kept 1 covers, and what each person brings to them.
        bool KeptOne(TeamMember p, Category c) => Stays(p, c) && p.Grid[(int)c] == Priority.First;

        if (work.ContainsKey(Category.Medic) && !people.Any(p => KeptOne(p, Category.Medic)))
        {
            var able = people.Where(p => !Stays(p, Category.Medic) && (p.Emptied & 1 << (int)Category.Medic) == 0).ToList();
            // Without a kit the job does nothing, so whoever has one comes before any skill.
            if (able.Exists(p => p.Kit)) able.RemoveAll(p => !p.Kit);
            // In parts of a level, as below: who has it keeps it unless someone is more than the margin better. Ties: the lower id.
            var medic = able.OrderByDescending(p => (int)p.Skill(Medic) * Parts + (keep && p.Grid[(int)Category.Medic] == Priority.First ? (int)Margin * Parts + 1 : 0))
                .ThenBy(p => p.Id).FirstOrDefault();
            if (medic is not null) grids[medic.Id][(int)Category.Medic] = Priority.First;
        }

        Category[] columns = [.. work.Keys.Where(c => c is not (Category.Train or Category.Medic) && !people.Any(p => KeptOne(p, c))
            && people.Any(p => !Stays(p, c) && grids[p.Id][(int)c] != Priority.Off)).Order()];
        int[] has = [.. people.Select(p => work.Keys.Count(c => c != Category.Medic && KeptOne(p, c)))];
        int n = people.Length, k = columns.Length;
        if (n == 0 || k == 0) return grids;

        var may = new int[n];
        var value = new int[n][];
        for (int p = 0; p < n; p++)
        {
            value[p] = new int[k];
            for (int i = 0; i < k; i++)
            {
                if (!Stays(people[p], columns[i]) && grids[people[p].Id][(int)columns[i]] != Priority.Off) may[p] |= 1 << i;
                float best = 0;
                foreach (int stat in work[columns[i]]) best = MathF.Max(best, people[p].Skill(stat));
                // In parts of a level, so that at the margin the one who has it keeps it, and many such 1s together never add up to a level.
                value[p][i] = (int)best * Parts + (keep && people[p].Grid[(int)columns[i]] == Priority.First ? (int)Margin * Parts + 1 : 0);
            }
        }

        // Most skill over sets of columns: rest[p][m] is the best the people from p on can give with exactly the columns of m among them.
        int full = (1 << k) - 1;
        var rest = new long[n + 1][];
        for (int p = 0; p <= n; p++) rest[p] = new long[full + 1];
        Array.Fill(rest[n], -1);
        rest[n][0] = 0;

        long Sum(int p, int take)
        {
            long sum = 0;
            for (int i = 0; i < k; i++)
                if ((take & 1 << i) != 0) sum += value[p][i];
            return sum;
        }

        int most = (k + has.Sum() + n - 1) / n;
        int Room(int p) => Math.Max(0, most - has[p]);
        for (; ; most++)
        {
            for (int p = n - 1; p >= 0; p--)
                for (int mask = 0; mask <= full; mask++)
                {
                    long best = rest[p + 1][mask];
                    int open = may[p] & mask;
                    for (int take = open; take > 0; take = (take - 1) & open)
                        if (int.PopCount(take) <= Room(p) && rest[p + 1][mask ^ take] is var after and >= 0) best = Math.Max(best, after + Sum(p, take));
                    rest[p][mask] = best;
                }
            // Every column here has someone who may, so this is reached by the time one person may hold them all.
            if (rest[0][full] >= 0 || most >= k + has.Max()) break;
        }
        if (rest[0][full] < 0) return grids;

        // Of the equally good choices, each in the order of the ids takes the one with the earlier columns.
        for (int p = 0, mask = full; p < n; p++)
        {
            int open = may[p] & mask, chosen = -1;
            for (int take = open; ; take = (take - 1) & open)
            {
                if (int.PopCount(take) <= Room(p) && rest[p + 1][mask ^ take] is var after and >= 0 && after + Sum(p, take) == rest[p][mask]
                    && (chosen < 0 || Earlier(take, chosen))) chosen = take;
                if (take == 0) break;
            }
            for (int i = 0; i < k; i++)
                if ((chosen & 1 << i) != 0) grids[people[p].Id][(int)columns[i]] = Priority.First;
            mask ^= chosen;
        }
        return grids;

        static bool Stays(TeamMember p, Category c) => (p.Kept & 1 << (int)c) != 0;
        // Whether a has the lowest column the two sets differ in.
        static bool Earlier(int a, int b) => (a & (a ^ b) & -(a ^ b)) != 0;
    }

    #endregion
}
