using System.IO.Compression;
using System.Numerics;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace Atlas;

/// <summary>The explored map of one faction: one bit for each square of <see cref="Cell"/> units of the world.</summary>
static class FogGrid
{
    public const int Side = 512, Bytes = Side * Side / 8;
    const float World = 294912;
    public const float Cell = World / Side;

    public static int CellOf(float x, float z) =>
        Math.Clamp((int)((z + World / 2) / Cell), 0, Side - 1) * Side + Math.Clamp((int)((x + World / 2) / Cell), 0, Side - 1);

    public static bool Has(byte[] cells, int cell) => (cells[cell >> 3] & 1 << (cell & 7)) != 0;

    public static byte[] Pack(byte[] cells)
    {
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.Fastest, leaveOpen: true)) deflate.Write(cells);
        return packed.ToArray();
    }

    /// <summary>What <see cref="Pack"/> packed; throws for anything else.</summary>
    public static byte[] Unpack(byte[] packed)
    {
        var cells = new byte[Bytes];
        using var deflate = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress);
        deflate.ReadExactly(cells);
        return deflate.ReadByte() < 0 ? cells : throw new InvalidDataException("an explored map of another size");
    }
}

/// <summary>What every faction has explored, as it goes to the players: by faction id, the packed grid. Never changed once made.</summary>
sealed record FogView(IReadOnlyList<(string Faction, byte[] Packed)> Factions);

/// <summary>Takes the explored maps from a server to its players (docs/modding.md "Networked snapshot extras").</summary>
sealed class FogCodec : ISnapshotExtraCodec<FogView>
{
    public void Write(BinaryWriter writer, FogView extra)
    {
        writer.Write(extra.Factions.Count);
        foreach (var (faction, packed) in extra.Factions)
        {
            writer.Write(faction);
            writer.Write(packed.Length);
            writer.Write(packed);
        }
    }

    public FogView Read(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        var factions = new List<(string, byte[])>();
        for (int i = 0; i < count; i++)
        {
            string faction = reader.ReadString();
            int length = reader.ReadInt32();
            if (length is < 0 or > 2 * FogGrid.Bytes) throw new InvalidDataException("not an explored map");
            factions.Add((faction, reader.ReadBytes(length)));
        }

        return new FogView(factions);
    }
}

/// <summary>
/// Remembers where each human faction's characters have been: one map a faction, shared by its players, kept in the save. A faction seen for the
/// first time starts with the towns it has explored and its own outposts. Runs where the world runs (a server, or a game of one's own); changes
/// nothing in the world.
/// </summary>
sealed class FogSystem(PopulationData data) : IWorldReady, IModSaveData, IStateHashed, ISnapshotSource
{
    /// <summary>Units (10 to a metre): how far round a character the map is explored, and round an explored town's middle.</summary>
    const float Sight = 2500, TownSight = 4500;
    const int LookEvery = 30, PublishEvery = 60;
    const byte Format = 1;

    sealed class Explored
    {
        public byte[] Cells = new byte[FogGrid.Bytes];
        /// <summary>The cells someone has already looked round from, in this session.</summary>
        public readonly HashSet<int> Stood = [];
        /// <summary>The sum of the explored cells' mixed numbers, for the state hash.</summary>
        public ulong Digest;
        public byte[]? Packed;
    }

    // Sorted, so that every machine goes through them in one order.
    readonly SortedDictionary<string, Explored> _factions = new(StringComparer.Ordinal);
    FogView? _view;
    bool _changed = true;
    long _publishedAt;

    #region The world

    public void Ready(World world, bool fromSave) => Look(world);

    public void SlowWorld(World world)
    {
        if (world.Tick % LookEvery == 0) Look(world);
    }

    void Look(World world)
    {
        foreach (var faction in world.Players.Factions)
        {
            if (!faction.Exists || faction.InCreation || faction.Dissolved || IdOf(faction) is not { } id || _factions.ContainsKey(id)) continue;

            _factions[id] = new Explored();
            _changed = true;
            Start(world, faction, _factions[id]);
        }

        var table = world.Characters;
        foreach (int slot in table.Slots(ColdColumn.Player))
        {
            ref readonly var character = ref table.Previous[slot];
            if (!character.Alive || table.Cold(slot) is not { IsPlayer: true } cold) continue;
            if (world.Players.OfCharacter(cold) is not { } faction || IdOf(faction) is not { } id || !_factions.TryGetValue(id, out var explored)) continue;

            int cell = FogGrid.CellOf(character.Position.X, character.Position.Z);
            if (explored.Stood.Add(cell)) Reveal(explored, character.Position, Sight);
        }
    }

    /// <summary>The faction's id in the data, or a clan's own: what its players' games know it by too (SeatView.FactionId).</summary>
    string? IdOf(PlayerFaction faction) => data.Relations.FactionOf(faction.Index)?.Id is { Length: > 0 } id ? id : null;

    /// <summary>What a faction knew before it had a map: the towns and camps it has explored, and the outposts it owns.</summary>
    void Start(World world, PlayerFaction faction, Explored explored)
    {
        for (int i = 0; i < faction.Towns.Length && i < data.Sites.Count; i++)
            if ((faction.Towns[i] & TownKnowledge.Explored) != 0) Reveal(explored, data.Sites[i].Position, TownSight);
        foreach (var camp in faction.Camps)
            if ((camp.Known & TownKnowledge.Explored) != 0 && camp.Position is { } at) Reveal(explored, at, Sight);
        foreach (var town in world.Buildings.Towns)
            if (town.Owner == faction.Index) Reveal(explored, town.Position, MathF.Max(Sight, town.Radius));
    }

    /// <summary>Explores the cells whose middle is within <paramref name="radius"/> of the middle of the cell <paramref name="at"/> is in.</summary>
    void Reveal(Explored explored, Vector3 at, float radius)
    {
        int middle = FogGrid.CellOf(at.X, at.Z), cx = middle % FogGrid.Side, cz = middle / FogGrid.Side, reach = (int)(radius / FogGrid.Cell);
        float most = radius / FogGrid.Cell * (radius / FogGrid.Cell);
        for (int z = Math.Max(0, cz - reach); z <= Math.Min(FogGrid.Side - 1, cz + reach); z++)
        {
            for (int x = Math.Max(0, cx - reach); x <= Math.Min(FogGrid.Side - 1, cx + reach); x++)
            {
                int cell = z * FogGrid.Side + x;
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) > most || FogGrid.Has(explored.Cells, cell)) continue;

                explored.Cells[cell >> 3] |= (byte)(1 << (cell & 7));
                explored.Digest += Rng.Mix((ulong)cell + 1);
                explored.Packed = null;
                _changed = true;
            }
        }
    }

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_factions.Count);
        foreach (var explored in _factions.Values) hasher.Add(explored.Digest);
    }

    #endregion

    /// <summary>The same view until something new is explored, and then a new one every two seconds at most: a server sends it only when it changed.</summary>
    public object? Publish(World world)
    {
        if (_view is null || _changed && world.Tick - _publishedAt >= PublishEvery)
        {
            _view = new FogView([.. _factions.Select(f => (f.Key, f.Value.Packed ??= FogGrid.Pack(f.Value.Cells)))]);
            (_changed, _publishedAt) = (false, world.Tick);
        }

        return _view;
    }

    #region The save

    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Format);
        writer.Write(_factions.Count);
        foreach (var (id, explored) in _factions)
        {
            var packed = explored.Packed ?? FogGrid.Pack(explored.Cells);
            writer.Write(id);
            writer.Write(packed.Length);
            writer.Write(packed);
        }
    }

    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (reader.ReadByte() != Format) throw new InvalidDataException("explored maps of a newer Atlas");

        var read = new SortedDictionary<string, Explored>(StringComparer.Ordinal);
        for (int count = reader.ReadInt32(); count > 0; count--)
        {
            string id = reader.ReadString();
            var packed = reader.ReadBytes(reader.ReadInt32());
            var explored = new Explored { Cells = FogGrid.Unpack(packed), Packed = packed };
            for (int cell = 0; cell < FogGrid.Side * FogGrid.Side; cell++)
                if (FogGrid.Has(explored.Cells, cell)) explored.Digest += Rng.Mix((ulong)cell + 1);
            read[id] = explored;
        }

        _factions.Clear();
        foreach (var (id, explored) in read) _factions[id] = explored;
        (_view, _changed) = (null, true);
    }

    #endregion
}
