using Meitou.Simulation.Network;

namespace BeepsGarage;

/// <summary>
/// One stolen vehicle as its owners know it: the owning clan (faction string id), the vehicle and its definition, where they last saw it and,
/// once one came in, the place of the newest rumour.
/// </summary>
public sealed record RecoveryMark(string Clan, int Vehicle, string Definition, float X, float Z, bool Rumoured, float RumourX, float RumourZ);

/// <summary>Every clan's marks: snapshot extras go to all clients alike, so each shows only its own clan's.</summary>
public sealed record RecoveryView(IReadOnlyList<RecoveryMark> Marks);

sealed class RecoveryViewCodec : ISnapshotExtraCodec<RecoveryView>
{
    const int Most = 4096;

    public void Write(BinaryWriter writer, RecoveryView extra)
    {
        int count = Math.Min(extra.Marks.Count, Most);
        writer.Write(count);
        foreach (var mark in extra.Marks.Take(count))
        {
            writer.Write(mark.Clan);
            writer.Write(mark.Vehicle);
            writer.Write(mark.Definition);
            writer.Write(mark.X);
            writer.Write(mark.Z);
            writer.Write(mark.Rumoured);
            writer.Write(mark.RumourX);
            writer.Write(mark.RumourZ);
        }
    }

    public RecoveryView Read(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        if (count is < 0 or > Most) throw new InvalidDataException("bad recovery mark count");

        var marks = new RecoveryMark[count];
        for (int i = 0; i < count; i++)
            marks[i] = new(reader.ReadString(), reader.ReadInt32(), reader.ReadString(), Finite(reader), Finite(reader), reader.ReadBoolean(),
                Finite(reader), Finite(reader));
        return new(marks);
    }

    // A map marker at no number would have the whole source dropped.
    static float Finite(BinaryReader reader) => reader.ReadSingle() is var v && float.IsFinite(v) ? v : 0;
}
