using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;
using Meitou.Simulation.Trading;

namespace BeepsGarage;

/// <summary>The parts thieves have sold, waiting to turn up in a shop: item record ids, in the order they came.</summary>
sealed class SoldPool
{
    readonly List<string> _parts = [];

    public IReadOnlyList<string> Parts => _parts;

    /// <summary>A key part is never sold.</summary>
    public bool Add(string record)
    {
        if (KeyParts.Is(record)) return false;

        _parts.Add(record);
        return true;
    }

    /// <summary>One in four rolls takes one of the parts out, picked by the same roll; else null.</summary>
    public string? Draw(ulong roll)
    {
        if (_parts.Count == 0 || roll % 4 != 0) return null;

        int k = (int)((roll >> 2) % (ulong)_parts.Count);
        string record = _parts[k];
        _parts.RemoveAt(k);
        return record;
    }

    public void Clear() => _parts.Clear();
}

/// <summary>
/// The stripped parts of stolen vehicles come back into the world: at most one to a fill of a shop that sells construction goods (the
/// mechanical and tool shops), one fill in four.
/// </summary>
sealed class SoldPartSystem(ModContext context) : IStockFillFilter, IModSaveData, IStateHashed
{
    const byte Format = 1;

    public SoldPool Pool { get; } = new();

    public void Filter(World world, in StockFill fill, List<ItemInstance> units)
    {
        // A home's containers are no shop.
        if (fill.Home || Pool.Parts.Count == 0 || world.SystemOf<PopulationSystem>() is not { } population) return;
        if (population.Data.Db.Find(fill.Template) is not { } template
            || !template.GetReferences("vendors").Any(v => v.TargetStringId == BeepsGarageData.Shop)) return;

        ulong entity = Rng.StableHash(fill.Template) ^ (ulong)(uint)fill.Town << 32 ^ (uint)fill.Squad;
        if (Pool.Draw(Rng.Hash(world.Seed, entity, context.RngPurpose, (ulong)fill.Tick)) is not { } record) return;

        if (population.Data.Items.Create(record, 1) is { } item) units.Add(item);
        else context.Log($"{record} is not in the game data: the sold part is gone.");
    }

    public void Write(Stream stream)
    {
        if (Pool.Parts.Count == 0) return;

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Format);
        writer.Write(Pool.Parts.Count);
        foreach (var record in Pool.Parts) writer.Write(record);
    }

    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        Pool.Clear();
        try
        {
            if (reader.ReadByte() != Format) return;

            for (int n = reader.ReadInt32(); n > 0; n--) Pool.Add(reader.ReadString());
        }
        catch (EndOfStreamException) { }
    }

    public void Hash(ref StateHasher hasher)
    {
        if (Pool.Parts.Count == 0) return;

        hasher.Add(Pool.Parts.Count);
        foreach (var record in Pool.Parts) hasher.Add(Rng.StableHash(record));
    }
}
