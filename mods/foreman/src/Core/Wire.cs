using Meitou.Simulation;

namespace Foreman.Core;

/// <summary>How the parts that several messages and the save share are written and read. A reader throws on anything out of range.</summary>
static class Wire
{
    const int MostRows = 20000;

    public static int Count(BinaryReader r, int most = MostRows) => r.ReadInt32() is var n && n >= 0 && n <= most ? n : throw Bad("count");

    public static InvalidDataException Bad(string what) => new($"bad {what} in Straw Boss's data");

    public static void Write<T>(BinaryWriter w, IReadOnlyList<T> rows, Action<BinaryWriter, T> write)
    {
        w.Write(rows.Count);
        foreach (var row in rows) write(w, row);
    }

    public static T[] Read<T>(BinaryReader r, Func<BinaryReader, T> read, int most = MostRows)
    {
        var rows = new T[Count(r, most)];
        for (int k = 0; k < rows.Length; k++) rows[k] = read(r);
        return rows;
    }

    public static void Write(BinaryWriter w, CharacterId id) { w.Write(id.Slot); w.Write(id.Generation); }
    public static CharacterId ReadId(BinaryReader r) => new(r.ReadInt32(), r.ReadInt32());

    /// <summary>A row of the grid. A column added since the save was made is off.</summary>
    public static void Write(BinaryWriter w, byte[] grid) { w.Write((byte)grid.Length); w.Write(grid); }
    public static byte[] ReadGrid(BinaryReader r)
    {
        var read = r.ReadBytes(r.ReadByte());
        if (read.Any(v => !Priority.Valid(v))) throw Bad("priority");

        var grid = new byte[Priority.Columns];
        read.AsSpan(0, Math.Min(read.Length, grid.Length)).CopyTo(grid);
        return grid;
    }

    public static void Write(BinaryWriter w, StationSetting s) { w.Write((byte)s.Rule); w.Write(s.Threshold); w.Write(s.Workers); }
    public static StationSetting ReadStation(BinaryReader r) =>
        new StationSetting((StationRule)r.ReadByte(), r.ReadInt32(), r.ReadInt32()) is { Valid: true } s ? s : throw Bad("station setting");

    public static void Write(BinaryWriter w, Outfit o)
    {
        w.Write(o.Id);
        w.Write(o.Name);
        w.Write((byte)o.Kind);
        Write(w, o.Slots, static (w, s) => { w.Write((byte)s.Mode); w.Write((byte)s.Focus); w.Write(s.Item); });
    }

    public static Outfit ReadOutfit(BinaryReader r)
    {
        int id = r.ReadInt32();
        string name = r.ReadString();
        var kind = (AutoKind)r.ReadByte();
        var read = Read(r, static r => new SlotRule((SlotMode)r.ReadByte(), (Focus)r.ReadByte(), r.ReadString()), 64);
        var slots = Enumerable.Range(0, Outfit.SlotCount).Select(k => k < read.Length ? read[k] : SlotRule.Leave).ToArray();
        return new Outfit(id, name, slots) { Kind = kind } is { Valid: true } o ? o : throw Bad("outfit");
    }

    public static void Hash(ref StateHasher h, MemoryStream bytes)
    {
        var data = bytes.GetBuffer().AsSpan(0, (int)bytes.Length);
        h.Add(data.Length);
        for (; data.Length >= 8; data = data[8..]) h.Add(System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(data));
        foreach (byte b in data) h.Add((int)b);
    }
}
