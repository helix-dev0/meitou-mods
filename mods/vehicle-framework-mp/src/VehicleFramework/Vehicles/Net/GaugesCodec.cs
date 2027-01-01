namespace VehicleFramework.Vehicles;

/// <summary>
/// The gauges on the wire (<see cref="VehicleGauges"/>), each in the steps a player can read: a load to a kilogram, litres and consumption to a
/// tenth, electricity to a tenth, shares to a hundredth, the daylight to a thirty-second.
/// </summary>
sealed class GaugesCodec : Meitou.Simulation.Network.ISnapshotExtraCodec<VehicleGauges>
{
    const float DaySteps = 32, TenthSteps = 10, ShareSteps = 100;

    /// <summary>
    /// The most a figure counts, in its steps.
    /// </summary>
    const int MostFigure = 1_000_000_000;

    const int Worked = 1, Unpowered = 2, Bears = 4, Aims = 8, Ordered = 16;

    public void Write(BinaryWriter writer, VehicleGauges gauges)
    {
        writer.Write(gauges.Night);
        writer.Write((byte)MathF.Round(Math.Clamp(Wire.Finite(gauges.Daylight), 0, 1) * DaySteps));
        int count = Math.Min(gauges.All.Count, Wire.MostVehicles);
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < count; i++) Write(writer, gauges.All[i]);
    }

    static void Write(BinaryWriter writer, VehicleGauge g)
    {
        writer.Write7BitEncodedInt(g.Id.Value);
        writer.Write(Health(g.Health));
        writer.Write7BitEncodedInt(Steps(g.Load, 1));
        writer.Write7BitEncodedInt(Steps(g.Fuel, TenthSteps));
        writer.Write7BitEncodedInt(Steps(g.FuelCargo, TenthSteps));

        int tanks = Math.Min(g.Litres.Length, Wire.MostTanks);
        writer.Write7BitEncodedInt(tanks);
        for (int i = 0; i < tanks; i++) writer.Write7BitEncodedInt(Steps(g.Litres[i], TenthSteps));

        writer.Write7BitEncodedInt(Maybe(g.FuelRate, TenthSteps));
        writer.Write7BitEncodedInt(Maybe(g.FuelPer100Km, TenthSteps));
        writer.Write7BitEncodedInt(Steps(g.ElectricAsked, TenthSteps));
        writer.Write7BitEncodedInt(Steps(g.ElectricLoad, TenthSteps));
        writer.Write7BitEncodedInt(Steps(g.EngineLoad, ShareSteps));
        writer.Write7BitEncodedInt(Math.Max(0, g.AmmoItems));
        writer.Write7BitEncodedInt(Math.Max(0, g.AmmoRounds));
        writer.Write7BitEncodedInt(Maybe(g.AmmoFill ?? -1, ShareSteps));
        writer.Write7BitEncodedInt(Steps(g.Watts, 1));

        int stations = Math.Min(g.Stations.Length, Wire.MostStations);
        writer.Write7BitEncodedInt(stations);
        for (int i = 0; i < stations; i++) Write(writer, g.Stations[i]);
    }

    static void Write(BinaryWriter writer, in StationGauge s)
    {
        writer.Write((byte)((s.Worked ? Worked : 0) | (s.Unpowered ? Unpowered : 0) | (s.Bears ? Bears : 0)
            | (s.Target.IsNone ? 0 : Aims) | (s.Ordered.IsNone ? 0 : Ordered)));
        if (!s.Target.IsNone) Write(writer, s.Target);
        if (!s.Ordered.IsNone) Write(writer, s.Ordered);

        int count = Math.Min(s.Weapons.Length, Wire.MostWeapons);
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < count; i++)
        {
            writer.Write((byte)s.Weapons[i].Status);
            // -1: it needs no ammunition, or has no loader.
            writer.Write7BitEncodedInt(Math.Max(-1, s.Weapons[i].Stored) + 1);
            writer.Write7BitEncodedInt(Math.Max(-1, s.Weapons[i].Carried) + 1);
        }
    }

    static void Write(BinaryWriter writer, CharacterId character)
    {
        writer.Write(character.Slot);
        writer.Write(character.Generation);
    }

    /// <summary>
    /// 0 to 1 in 16 bits, rounded down below full: a scratched vehicle never reads as whole.
    /// </summary>
    static ushort Health(float health) => health >= 1 ? ushort.MaxValue : (ushort)Math.Clamp(Wire.Finite(health) * ushort.MaxValue, 0, ushort.MaxValue - 1);

    static int Steps(float value, float steps) => (int)Math.Clamp(Math.Round((double)Wire.Finite(value) * steps), 0, MostFigure);

    /// <summary>
    /// A figure that may be none (negative): its steps and one, 0 for none.
    /// </summary>
    static int Maybe(float value, float steps) => Wire.Finite(value) < 0 ? 0 : Steps(value, steps) + 1;

    public VehicleGauges Read(BinaryReader reader)
    {
        bool night = reader.ReadBoolean();
        int day = reader.ReadByte();
        if (day > DaySteps) throw new InvalidDataException($"A daylight of {day}.");

        var all = new VehicleGauge[Wire.Count(reader, Wire.MostVehicles)];
        for (int i = 0; i < all.Length; i++) all[i] = Gauge(reader);

        Wire.End(reader);
        return new VehicleGauges(all, night, day / DaySteps);
    }

    static VehicleGauge Gauge(BinaryReader reader)
    {
        var id = Wire.Id(reader);
        float health = reader.ReadUInt16() / (float)ushort.MaxValue;
        float load = Wire.Count(reader);
        float fuel = Wire.Count(reader) / TenthSteps, cargo = Wire.Count(reader) / TenthSteps;
        var litres = new float[Wire.Count(reader, Wire.MostTanks)];
        for (int i = 0; i < litres.Length; i++) litres[i] = Wire.Count(reader) / TenthSteps;

        float rate = None(Wire.Count(reader), TenthSteps), way = None(Wire.Count(reader), TenthSteps);
        float asked = Wire.Count(reader) / TenthSteps, supplied = Wire.Count(reader) / TenthSteps, engine = Wire.Count(reader) / ShareSteps;
        int items = Wire.Count(reader), rounds = Wire.Count(reader);
        float fill = None(Wire.Count(reader), ShareSteps);
        float watts = Wire.Count(reader);

        var stations = new StationGauge[Wire.Count(reader, Wire.MostStations)];
        for (int i = 0; i < stations.Length; i++) stations[i] = Station(reader);

        return new VehicleGauge(id, health, load)
        {
            Fuel = fuel, FuelCargo = cargo, Litres = litres, FuelRate = rate, FuelPer100Km = way, ElectricAsked = asked, ElectricLoad = supplied,
            EngineLoad = engine, AmmoItems = items, AmmoRounds = rounds, AmmoFill = fill < 0 ? null : fill, Watts = watts, Stations = stations,
        };
    }

    static float None(int code, float steps) => code == 0 ? -1 : (code - 1) / steps;

    static StationGauge Station(BinaryReader reader)
    {
        int flags = reader.ReadByte();
        if (flags > (Worked | Unpowered | Bears | Aims | Ordered)) throw new InvalidDataException($"A station of flags {flags}.");

        var target = (flags & Aims) != 0 ? Character(reader) : CharacterId.None;
        var ordered = (flags & Ordered) != 0 ? Character(reader) : CharacterId.None;
        var weapons = new WeaponGauge[Wire.Count(reader, Wire.MostWeapons)];
        for (int i = 0; i < weapons.Length; i++)
        {
            var status = (WeaponStatus)reader.ReadByte();
            if (!Enum.IsDefined(status)) throw new InvalidDataException($"No weapon is in the state {(int)status}.");

            weapons[i] = new WeaponGauge(status, Wire.Count(reader) - 1, Wire.Count(reader) - 1);
        }

        return new StationGauge((flags & Worked) != 0, (flags & Unpowered) != 0, (flags & Bears) != 0, target, ordered, weapons);
    }

    static CharacterId Character(BinaryReader reader) => new(reader.ReadInt32(), reader.ReadInt32());
}
