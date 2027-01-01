using System.Buffers.Binary;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Production;

namespace Stockroom.Core;

/// <summary>
/// The server's side: every tick it adds up what each clan's machines made and used and how long they could run, and about every
/// two seconds it recounts what is where and publishes that. It changes nothing in the world.
/// </summary>
sealed class StockroomSystem(Action<string>? log = null) : ISnapshotSource, IItemUseObserver, IItemCreatedObserver, IStateHashed, Meitou.Modding.IModSaveData
{
    /// <summary>A recount: listed at the first tick of this many, counted over the rest.</summary>
    const int CycleTicks = 60;

    readonly SortedDictionary<string, Tally> _tallies = new(StringComparer.Ordinal);
    /// <summary>The sites of the last list, whose machines are watched each tick. <c>Rock</c>: the clan an ore rock is listed for, -1 for a
    /// building.</summary>
    readonly List<(string Site, Tally Tally, int Rock)> _watched = [];
    readonly Dictionary<(string, string), int> _capacity = [];
    Census? _census;
    bool _listed;
    StockroomView? _view;
    byte[] _bytes = [];

    public object? Publish(World world) => _view;

    public void SlowWorld(World world)
    {
        if (world.SystemOf<ProductionSystem>() is not { } production) return;

        if (!_listed || world.Tick % CycleTicks == 0) List(world, production);
        Watch(world, production);

        if (_census is not { } census) return;

        int ticksLeft = CycleTicks - 1 - (int)(world.Tick % CycleTicks);
        census.Step(world, production, _tallies, ticksLeft <= 0 ? int.MaxValue : (census.Left + ticksLeft - 1) / ticksLeft);
        if (ticksLeft > 0 || !census.Done) return;

        _census = null;
        var view = census.View();
        var bytes = ViewCodec.Encode(view);
        if (_view is not null && bytes.AsSpan().SequenceEqual(_bytes)) return;

        (_view, _bytes) = (view, bytes);
        ViewCodec.Keep(view, bytes);
    }

    void List(World world, ProductionSystem production)
    {
        _listed = true;
        _census = new Census(world, production, _capacity);

        foreach (var site in _tallies.Keys.Where(site => world.Machines.Find(site) is null).ToList()) _tallies.Remove(site);

        _watched.Clear();
        foreach (var thing in _census.Things)
        {
            var m = thing.Machine;
            if (!Census.Produces(m)) continue;
            if (!_tallies.TryGetValue(m.Site, out var tally))
            {
                _tallies[m.Site] = tally = new Tally();
                Begin(tally, m);
            }
            _watched.Add((m.Site, tally, ProductionSystem.IsNatural(m.Site) ? _census.FactionOf(thing.Clan) : -1));
        }
    }

    static string KindOf(Machine m) => m.Data.Id + "|" + m.Output?.Recipe.Item;

    /// <summary>Starts a machine's averages from how it stands now.</summary>
    static void Begin(Tally t, Machine m)
    {
        t.Reset(KindOf(m));
        t.Progress = (m.Farm is null ? m.Output?.Progress : m.Output?.Count) ?? 0;
        t.Rolls = m.Farm?.Rolls ?? 0;
        t.Burning = m.Burning;
        t.Metal = m.Metal;
        if (m.Farm is { } farm) t.Crop = Crop.Of(farm);
    }

    void Watch(World world, ProductionSystem production)
    {
        float hours = world.TickSeconds / Formulas.HourSeconds;
        foreach (var (site, tally, rock) in _watched)
        {
            if (world.Machines.Find(site) is not { } m) continue;
            if (tally.Kind != KindOf(m))
            {
                Begin(tally, m);
                continue;
            }
            Made(world, m, tally);
            // A rock is no building, so the game's freeze of offline clans does not reach it: its hours stop with its clan's all the same.
            if (production.Live(world, m) && (rock < 0 || !world.Offline.Frozen(rock))) tally.Run(hours);
        }
    }

    /// <summary>What the machine made since the last tick, measured so that what was carried off meanwhile does not hide it. A bench's crafts are
    /// told by <see cref="Created"/>.</summary>
    static void Made(World world, Machine m, Tally t)
    {
        if (m.Craft is { } bench)
        {
            float job = bench.NextCraft?.Progress ?? 0;
            if (job != t.Job) (t.Job, t.Worked) = (job, world.Tick);
            return;
        }
        if (m.Output is not { } output) return;

        if (m.Farm is { } farm)
        {
            if (farm.HarvestProgress != t.Job) (t.Job, t.Worked) = (farm.HarvestProgress, world.Tick);
            var crop = t.Crop ??= Crop.Of(farm);
            crop.Made += Harvested(world, m, farm, output.Count - (int)t.Progress, t);
            t.Progress = output.Count;
            crop.Look(farm);
            t.Rolls = farm.Rolls;
        }
        else if (m.Data.IsFurnace)
        {
            // A load is out at once: the metal the grid held when it last burned, once its items are reported smelted.
            if (t.Burning && !m.Burning && t.Smelted == world.Tick) t.Add(t.Made, output.Recipe.Item, (int)t.Metal);
            t.Burning = m.Burning;
            t.Metal = m.Metal;
        }
        else
        {
            // Units leave the output whole, so the progress toward the next tells what was made: it falls only by the units completed.
            float rise = output.Progress - t.Progress;
            if (rise < -0.001f) rise += 1;
            if (rise > 0)
            {
                t.Add(t.Made, output.Recipe.Item, rise);
                t.Worked = world.Tick;
            }
            t.Progress = output.Progress;
        }
    }

    /// <summary>
    /// The units of the plants harvested since the last tick. Each roll is against the skill of whoever picked the plant (ProductionSystem.HarvestStep),
    /// which nothing tells afterwards. So it is what the output rose by, when farmers as skilled as these can have picked just that. Otherwise something
    /// was taken in the same tick, and the rolls are made again at their average skill: exact when they are equally skilled.
    /// </summary>
    static int Harvested(World world, Machine m, FarmState farm, int rise, Tally t)
    {
        float each = m.Data.Farm!.OutputPerPlant;
        int rolls = each > 0 ? (int)MathF.Ceiling(each) + (each - (int)each > 0 ? 1 : 0) : 0;
        int now = farm.Rolls;
        if (rolls == 0 || now <= t.Rolls || (now - t.Rolls) % rolls != 0) return 0;

        if (rise >= 0)
        {
            if (m.Output is { Full: true }) return rise;    // it takes no more than fits
            var (least, most) = FarmingAt(world, m);
            if (rise >= Rolled(world, m, farm, t.Rolls, least) && rise <= Rolled(world, m, farm, t.Rolls, most)) return rise;
        }
        return Rolled(world, m, farm, t.Rolls, m.Operators > 0 ? 100 * m.FarmerSkillTotal / m.Operators : 0);
    }

    /// <summary>The lowest and highest farming skill among those working here; any skill when they cannot all be found.</summary>
    static (float Least, float Most) FarmingAt(World world, Machine m)
    {
        var table = world.Characters;
        float least = float.MaxValue, most = 0;
        int found = 0;
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { Departed: false } cold || cold.OperateSite != m.Site) continue;
            float skill = ProductionSystem.Effective(cold, StatsEnumerated.Farming);
            (least, most) = (MathF.Min(least, skill), MathF.Max(most, skill));
            found++;
        }
        return found > 0 && found >= m.Operators ? (least, most) : (0, 100);
    }

    /// <summary>What the farm's rolls since <paramref name="from"/> give at a farming skill: the game's own (ProductionSystem.PlantYield, which counts
    /// the farm's rolls, set back and forward here).</summary>
    static int Rolled(World world, Machine m, FarmState farm, int from, float farming)
    {
        int now = farm.Rolls, made = 0;
        farm.Rolls = from;
        try
        {
            while (farm.Rolls < now) made += ProductionSystem.PlantYield(world, m, farming);
        }
        finally
        {
            farm.Rolls = now;   // whatever happens, the farm is as the game left it
        }
        return made;
    }

    public void ItemUsedUp(World world, in ItemUsed use)
    {
        if (use.Kind != ItemUseKind.MachineInput || use.Site is not { } site || !_tallies.TryGetValue(site, out var tally)) return;

        // A farm coming back into a loaded area is charged the water of the hours it was away at once; those hours are not measured.
        if (use.Amount > 1 && world.Machines.Find(site) is { Farm: not null }) return;

        tally.Add(tally.Used, use.Record, use.Amount);
        tally.Smelted = world.Tick;
    }

    public void Created(World world, in ItemCreated item)
    {
        if (item.Kind != ItemCreatedKind.Crafted || !world.Characters.TryResolveNext(item.Character, out int slot)
            || world.Characters.Cold(slot)?.OperateSite is not { } site || !_tallies.TryGetValue(site, out var tally)) return;

        tally.Add(tally.Made, item.Item.Record, item.Item.Quantity);
    }

    byte[] Saved()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) Tally.Write(w, _tallies);
        return stream.ToArray();
    }

    public void Write(Stream stream) => stream.Write(Saved());

    public void Read(Stream stream)
    {
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (!Tally.Read(r, _tallies)) log?.Invoke("the saved averages could not be read (another version, or damaged): they start again");
        _listed = false;
    }

    public void Hash(ref StateHasher hasher)
    {
        ReadOnlySpan<byte> data = Saved();
        hasher.Add(data.Length);
        for (; data.Length >= 8; data = data[8..]) hasher.Add(BinaryPrimitives.ReadUInt64LittleEndian(data));
        foreach (byte b in data) hasher.Add((int)b);
    }
}
