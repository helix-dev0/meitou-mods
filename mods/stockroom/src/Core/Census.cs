using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;
using Meitou.Simulation.Production;

namespace Stockroom.Core;

/// <summary>A machine of a clan (by its place in the census's list) at an outpost, -1 outside of any.</summary>
readonly record struct Thing(int Clan, int Town, Machine Machine);

/// <summary>
/// One recount of the world. Who and where is listed at once; the counting is spread over the ticks that follow. It writes nothing.
/// </summary>
sealed class Census
{
    /// <summary>An ore rock belongs to the outpost with a building this near.</summary>
    const float RockReach = 2000;
    const int Probe = 100_000, Outside = -1;

    sealed class Post
    {
        public string Name = "";
        public Vector2 Centre;
        public float Radius;
        public readonly List<Vector2> Buildings = [];
        public readonly List<Store> Stores = [];
        public readonly List<Maker> Makers = [];
        public readonly List<Person> People = [];
    }

    readonly List<(int Faction, SortedDictionary<int, Post> Posts)> _clans = [];
    readonly List<Thing> _things = [];
    readonly List<(int Clan, CharacterId Id)> _people = [];
    readonly Dictionary<(string Building, string Item), int> _capacity;
    int _next;

    public IReadOnlyList<Thing> Things => _things;
    public int FactionOf(int clan) => _clans[clan].Faction;
    int Total => _things.Count + _people.Count;

    /// <param name="capacity">What a storage of one item holds, by building and item: only the game's data, so kept from census to census.</param>
    public Census(World world, ProductionSystem production, Dictionary<(string, string), int> capacity)
    {
        _capacity = capacity;
        var clanOf = new Dictionary<int, int>();
        foreach (var faction in world.Players.Factions.OrderBy(f => f.Index))
        {
            clanOf[faction.Index] = _clans.Count;
            var posts = new SortedDictionary<int, Post>();
            foreach (var town in world.Buildings.Towns)
                if (town.Owner == faction.Index) posts[town.Number] = PostOf(town);
            _clans.Add((faction.Index, posts));
        }

        List<Machine> rocks = [];
        foreach (var m in world.Machines.All)
        {
            if (ProductionSystem.IsNatural(m.Site))
            {
                // A rock that is also a building is worked as that building.
                if (production.CanonicalSiteId(world, m.Site) == m.Site) rocks.Add(m);
                continue;
            }
            if (world.Buildings.Find(m.Site) is not { Complete: true, Destroyed: false } site || !clanOf.TryGetValue(site.Owner, out int clan)) continue;
            var town = TownLookup.MemberTown(world, site);
            if (town is not null)
            {
                if (!_clans[clan].Posts.TryGetValue(town.Number, out var post)) _clans[clan].Posts[town.Number] = post = PostOf(town);
                post.Buildings.Add(Flat(site.Position));
            }
            _things.Add(new(clan, town?.Number ?? Outside, m));
        }

        foreach (var rock in rocks)
        {
            var at = Flat(rock.Position);
            (int Clan, int Town) best = (-1, 0);
            float nearest = RockReach * RockReach;
            for (int clan = 0; clan < _clans.Count; clan++)
                foreach (var (number, post) in _clans[clan].Posts)
                    foreach (var building in post.Buildings)
                        if (Vector2.DistanceSquared(at, building) is var d && d < nearest) (nearest, best) = (d, (clan, number));
            if (best.Clan >= 0) _things.Add(new(best.Clan, best.Town, rock));
        }

        var table = world.Characters;
        for (int slot = 0; slot < table.HighWater; slot++)
            if (table.Next[slot].Alive && table.Cold(slot) is { Departed: false } cold && clanOf.TryGetValue(cold.Faction, out int clan)
                && cold.Medical is not { Dead: true })
                _people.Add((clan, table.IdOf(slot)));

        static Post PostOf(PlayerTown town) => new() { Name = town.Name, Centre = Flat(town.Position), Radius = town.Radius };
    }

    /// <summary>Counts the next <paramref name="most"/> entries.</summary>
    public void Step(World world, ProductionSystem production, SortedDictionary<string, Tally> tallies, int most)
    {
        for (; most > 0 && _next < Total; _next++, most--)
            if (_next < _things.Count) Count(world, production, tallies, _things[_next]);
            else Count(world, _people[_next - _things.Count]);
    }

    public bool Done => _next >= Total;
    public int Left => Total - _next;

    public StockroomView View()
    {
        var clans = new List<ClanStock>(_clans.Count);
        foreach (var (faction, posts) in _clans)
        {
            var outposts = new List<Outpost>(posts.Count);
            // By the outpost's number, the outside part last.
            foreach (var (number, post) in posts.Where(p => p.Key != Outside).Concat(posts.Where(p => p.Key == Outside)))
            {
                post.Stores.Sort((a, b) => string.CompareOrdinal(a.Site, b.Site));
                post.Makers.Sort((a, b) => string.CompareOrdinal(a.Site, b.Site));
                if (number != Outside || post.Stores.Count + post.Makers.Count + post.People.Count > 0)
                    outposts.Add(new(number, post.Name, post.Stores, post.Makers, post.People));
            }
            clans.Add(new(faction, outposts));
        }
        return new(clans);
    }

    Post At(int clan, int town)
    {
        if (!_clans[clan].Posts.TryGetValue(town, out var post)) _clans[clan].Posts[town] = post = new Post();
        return post;
    }

    void Count(World world, ProductionSystem production, SortedDictionary<string, Tally> tallies, Thing thing)
    {
        var (clan, town, m) = thing;
        // Gone or rebuilt since the list was made.
        if (!ReferenceEquals(world.Machines.Find(m.Site), m)) return;

        var data = m.Data;
        var items = new SortedDictionary<string, int>(StringComparer.Ordinal);
        if (m.Storage is { } storage) Add(items, storage.Items);

        if (data.IsStorage)
        {
            string own = data.StorageLimit.Count == 1 ? data.StorageLimit[0] : "";
            int capacity = 0;
            float fill = 0;
            if (m.Storage is { } grid)
            {
                if (own.Length > 0)
                {
                    capacity = CapacityOf(production, data.Id, own, grid);
                    if (capacity > 0) fill = (float)items.GetValueOrDefault(own) / capacity;
                }
                else fill = (float)grid.Items.Sum(i => i.Width * i.Height) / Math.Max(1, grid.Width * grid.Height);
            }
            At(clan, town).Stores.Add(new(m.Site, data.Id, m.Position, own, capacity, MathF.Round(Math.Clamp(fill, 0, 1), 2), List(items)));
            return;
        }

        foreach (var input in m.Inputs)
        {
            Put(items, input.Item, input.Count);
            foreach (var stray in input.Strays) Put(items, stray.Item, stray.Count);
        }
        if (m.Output is { } made) Put(items, made.Recipe.Item, made.Count);
        if (m.Craft is { } bench) Add(items, bench.Done);

        bool produces = Produces(m);
        if (!produces && items.Count == 0) return;

        var tally = tallies.GetValueOrDefault(m.Site);
        var job = m.Craft?.NextCraft;
        string makes = m.Craft is not null ? job?.Option.Item ?? "" : m.Output?.Recipe.Item ?? "";
        float most = produces ? Formulas.MostPerDay(world, production, m, _clans[clan].Faction) : 0;

        var inputs = new SortedDictionary<string, float>(StringComparer.Ordinal);
        foreach (var input in m.Inputs)
        {
            if (input.Idle || input.Item.Length == 0 || input.Rate <= 0) continue;
            inputs[input.Item] = data.Farm is not null ? most > 0 ? Formulas.WaterPerDay(m) / most : 0
                : m.Output is null && m.Craft is null ? 0 : input.Rate;
        }
        // Used in the hours measured but no part of what it does now: what a furnace smelted, another craft's ingredients.
        if (tally is not null)
            foreach (var item in tally.Used.Keys) inputs.TryAdd(item, 0);

        var (holdup, lacks) = Formulas.Holds(world, production, m);
        bool working = data.IsFurnace ? m.Burning
            : m.Farm is { Status: FarmStatus.Growing } farm && farm.Growth < 1 ? production.Live(world, m)
            : produces && data.Output is null && data.Craft is null ? m.PowerOn && !m.HasEmptyInputs
            : tally is not null && world.Tick - tally.Worked <= 8;

        // A farm's product is averaged over whole crops; what it uses, like everything else, over the hours of the day.
        var crop = data.Farm is null ? null : tally?.Crop;
        float perDay = data.Farm is not null ? crop?.PerDay ?? 0 : makes.Length > 0 ? tally?.PerDay(tally.Made, makes) ?? 0 : 0;
        float hours = data.Farm is null ? Measured(tally?.Hours ?? 0) : crop is { Span: > 0 } ? MathF.Max(0.1f, Measured(crop.Span)) : 0;
        // A farm's card goes by its crops, so an hour's water has to be measured here before it is sent.
        bool used = tally is not null && (data.Farm is null || tally.Hours >= 1);

        var maker = new Maker(m.Site, data.Id, m.Position, makes,
            [.. inputs.Select(i => new Intake(i.Key, i.Value, used ? Round(tally!.PerDay(tally.Used, i.Key)) : 0))], List(items),
            m.Operators, Formulas.Spots(m), Round(perDay), Round(most), hours, working, holdup, lacks) { ByCrop = data.Farm is not null };
        if (m.Craft is not null && tally is not null)
            maker = maker with { Finished = [.. tally.Made.Keys.Select(item => (item, Round(tally.PerDay(tally.Made, item))))] };
        At(clan, town).Makers.Add(maker);
    }

    /// <summary>A person carrying something, at the nearest outpost whose range they are in.</summary>
    void Count(World world, (int Clan, CharacterId Id) person)
    {
        if (!world.Characters.TryResolveNext(person.Id, out int slot) || world.Characters.Cold(slot) is not { Inventory: { } pack } cold) return;

        var items = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in pack.Items)
            if (item.Section == "main")
            {
                Put(items, item.Record, item.Quantity);
                if (item.Contents is { } inside) Add(items, inside.Items);
            }
        if (pack.Backpack?.Contents is { } bag) Add(items, bag.Items);
        if (items.Count == 0) return;

        var position = world.Characters.Next[slot].Position;
        var here = Flat(position);
        int town = Outside;
        float best = float.MaxValue;
        foreach (var (number, post) in _clans[person.Clan].Posts)
            if (number != Outside && Vector2.DistanceSquared(here, post.Centre) is var d && d < best && d <= post.Radius * post.Radius)
                (best, town) = (d, number);
        At(person.Clan, town).People.Add(new(person.Id, cold.Name, position, List(items)));
    }

    /// <summary>A machine that makes or uses something, which the averages are kept for.</summary>
    public static bool Produces(Machine m) => !m.Data.IsStorage && (m.Output is not null || m.Craft is not null || m.Farm is not null || m.Inputs.Length > 0);

    int CapacityOf(ProductionSystem production, string building, string item, Inventory grid)
    {
        if (_capacity.TryGetValue((building, item), out int known)) return known;

        var empty = new Inventory(grid.Width, grid.Height)
        {
            StackBonusMinimum = grid.StackBonusMinimum, StackBonusMult = grid.StackBonusMult, Limited = grid.Limited,
        };
        int holds = 0;
        if (production.Items.Create(item, Probe) is { } load)
        {
            int asked = load.Quantity;
            holds = empty.Add(load) ? asked : asked - load.Quantity;
        }
        return _capacity[(building, item)] = holds;
    }

    static void Put(SortedDictionary<string, int> into, string item, int count)
    {
        if (count > 0 && item.Length > 0) into[item] = into.GetValueOrDefault(item) + count;
    }

    static void Add(SortedDictionary<string, int> into, IEnumerable<ItemInstance> items)
    {
        foreach (var item in items)
        {
            Put(into, item.Record, item.Quantity);
            if (item.Contents is { } inside) Add(into, inside.Items);
        }
    }

    static Held[] List(SortedDictionary<string, int> items) => [.. items.Select(i => new Held(i.Key, i.Value))];

    static float Round(float f) => MathF.Round(f * 10) / 10;

    /// <summary>Whole hours once there is one, so that a card does not change every few seconds; tenths, rounded down, before.</summary>
    static float Measured(float hours) => hours < 1 ? MathF.Floor(hours * 10) / 10 : MathF.Round(hours);

    static Vector2 Flat(Vector3 at) => new(at.X, at.Z);
}
