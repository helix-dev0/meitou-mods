using System.Numerics;
using System.Text;

namespace VehicleFramework.Vehicles;

/// <summary>
/// What the snapshot extras' codecs share. A reader throws on anything out of bounds and never allocates from a count it has not checked;
/// a writer never writes a number that is not finite.
/// </summary>
static class Wire
{
    internal const int MostVehicles = 4096, MostSeats = 64, MostWheels = 64, MostStores = 16;
    internal const int MostSlots = 64, MostStations = 32, MostWeapons = 32, MostAngles = 8, MostTanks = 32;
    /// <summary>
    /// The longest slot's or component's id that crosses (bytes of UTF-8).
    /// </summary>
    internal const int MostKey = 128;

    internal static float Finite(float value) => float.IsFinite(value) ? value : 0;

    internal static void Write(BinaryWriter writer, Vector3 v)
    {
        writer.Write(Finite(v.X));
        writer.Write(Finite(v.Y));
        writer.Write(Finite(v.Z));
    }

    internal static Vector3 Vector(BinaryReader reader) => new(Float(reader), Float(reader), Float(reader));

    internal static float Float(BinaryReader reader)
    {
        float value = reader.ReadSingle();
        return float.IsFinite(value) ? value : throw new InvalidDataException("A number that is not finite.");
    }

    /// <summary>
    /// A count, or any number that cannot be negative, of at most <paramref name="most"/>.
    /// </summary>
    internal static int Count(BinaryReader reader, int most = int.MaxValue)
    {
        int count = reader.Read7BitEncodedInt();
        return count >= 0 && count <= most ? count : throw new InvalidDataException($"A count of {count}, more than {most} or negative.");
    }

    internal static VehicleId Id(BinaryReader reader)
    {
        int id = reader.Read7BitEncodedInt();
        return id > 0 ? new VehicleId(id) : throw new InvalidDataException($"No vehicle has the number {id}.");
    }

    /// <summary>
    /// How many bytes are left to read: what a length may be at most.
    /// </summary>
    internal static int Left(BinaryReader reader) => (int)Math.Min(reader.BaseStream.Length - reader.BaseStream.Position, int.MaxValue);

    /// <summary>
    /// A string as <see cref="BinaryWriter.Write(string)"/> writes it, its length held to what is there.
    /// </summary>
    internal static string Text(BinaryReader reader) => Encoding.UTF8.GetString(reader.ReadBytes(Count(reader, Left(reader))));

    /// <summary>
    /// Whether <paramref name="id"/> can cross as a key (<see cref="Key"/>).
    /// </summary>
    internal static bool Crosses(string id) => id.Length > 0 && Encoding.UTF8.GetByteCount(id) <= MostKey;

    /// <summary>
    /// A slot's or a component's id, 1 to <see cref="MostKey"/> bytes.
    /// </summary>
    internal static string Key(BinaryReader reader)
    {
        int length = Count(reader, Math.Min(MostKey, Left(reader)));
        return length > 0 ? Encoding.UTF8.GetString(reader.ReadBytes(length)) : throw new InvalidDataException("An id of no length.");
    }

    internal static void End(BinaryReader reader)
    {
        if (Left(reader) != 0) throw new InvalidDataException("Bytes after the end.");
    }
}
