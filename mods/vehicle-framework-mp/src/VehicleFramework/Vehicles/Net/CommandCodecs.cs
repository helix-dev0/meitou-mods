using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace VehicleFramework.Vehicles;

/// <summary>
/// The commands of the framework's that cross from a joined player's game, as bytes (docs/modding.md "Networked commands"). A joined player
/// sends any bytes it likes, so a reader throws on anything out of bounds. Only what is written here crosses: who gave a command is its
/// connection's seat, its tick travels beside it, and <see cref="RecoverVehicle.At"/> is never read.
/// </summary>
sealed class CommandCodec<T>(Action<BinaryWriter, T> write, Func<BinaryReader, long, T> read) : ICommandCodec<T> where T : SimCommand
{
    public void Write(BinaryWriter writer, T command) => write(writer, command);

    public T Read(BinaryReader reader, long tick)
    {
        var command = read(reader, tick);
        Wire.End(reader);
        return command;
    }
}

static class CommandCodecs
{
    internal const int MostCharacters = 64, MostCrews = 64;

    internal static readonly CommandCodec<BoardOrder> Board = new(
        (writer, o) =>
        {
            Write(writer, o.Characters);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write(o.SeatIndex);
        },
        (reader, tick) => new BoardOrder(Characters(reader), Wire.Id(reader)) { SeatIndex = Seat(reader), Tick = tick });

    internal static readonly CommandCodec<SeatBodyOrder> Put = new(
        (writer, o) =>
        {
            Write(writer, o.Characters);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write(o.SeatIndex);
        },
        (reader, tick) => new SeatBodyOrder(Characters(reader), Wire.Id(reader), Seat(reader)) { Tick = tick });

    internal static readonly CommandCodec<LeaveVehicleOrder> Leave = new(
        (writer, o) => Write(writer, o.Characters),
        (reader, tick) => new LeaveVehicleOrder(Characters(reader)) { Tick = tick });

    internal static readonly CommandCodec<RepairVehicleOrder> Repair = new(
        (writer, o) =>
        {
            Write(writer, o.Characters);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
        },
        (reader, tick) => new RepairVehicleOrder(Characters(reader), Wire.Id(reader)) { Tick = tick });

    internal static readonly CommandCodec<RecoverVehicle> Recover = new(
        (writer, o) => writer.Write7BitEncodedInt(o.Vehicle.Value),
        (reader, tick) => new RecoverVehicle(Wire.Id(reader)) { Tick = tick });

    internal static readonly CommandCodec<PickUpVehicleOrder> PickUp = new(
        (writer, o) =>
        {
            Write(writer, o.Character);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
        },
        (reader, tick) => new PickUpVehicleOrder(Character(reader), Wire.Id(reader)) { Tick = tick });

    internal static readonly CommandCodec<BreakInOrder> BreakIn = new(
        (writer, o) =>
        {
            Write(writer, o.Characters);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
        },
        (reader, tick) => new BreakInOrder(Characters(reader), Wire.Id(reader)) { Tick = tick });

    internal static readonly CommandCodec<RefuelVehicleOrder> Refuel = new(
        (writer, o) =>
        {
            Write(writer, o.Characters);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
        },
        (reader, tick) => new RefuelVehicleOrder(Characters(reader), Wire.Id(reader)) { Tick = tick });

    internal static readonly CommandCodec<RefuelJobOrder> RefuelJob = new(
        (writer, o) => Write(writer, o.Characters),
        (reader, tick) => new RefuelJobOrder(Characters(reader)) { Tick = tick });

    internal static readonly CommandCodec<EngineerJobOrder> EngineerJob = new(
        (writer, o) => Write(writer, o.Characters),
        (reader, tick) => new EngineerJobOrder(Characters(reader)) { Tick = tick });

    internal static readonly CommandCodec<SeatJobOrder> SeatJob = new(
        (writer, o) =>
        {
            Write(writer, o.Characters);
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write(o.SeatIndex);
        },
        (reader, tick) => new SeatJobOrder(Characters(reader), Wire.Id(reader), Seat(reader)) { Tick = tick });

    internal static readonly CommandCodec<BoardCrewsOrder> Crews = new(
        (writer, o) =>
        {
            int count = Math.Min(o.Vehicles.Count, MostCrews);
            writer.Write7BitEncodedInt(count);
            for (int i = 0; i < count; i++) writer.Write7BitEncodedInt(o.Vehicles[i].Value);
        },
        (reader, tick) =>
        {
            int count = Wire.Count(reader, MostCrews);
            if (count == 0) throw new InvalidDataException("An order to no vehicle.");

            var vehicles = new VehicleId[count];
            for (int i = 0; i < count; i++) vehicles[i] = Wire.Id(reader);
            return new BoardCrewsOrder(vehicles) { Tick = tick };
        });

    internal static readonly CommandCodec<StopVehicle> Stop = new(
        (writer, o) => writer.Write7BitEncodedInt(o.Vehicle.Value),
        (reader, tick) => new StopVehicle(Wire.Id(reader)) { Tick = tick });

    internal static readonly CommandCodec<VehicleLightsOrder> Lights = new(
        (writer, o) =>
        {
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write(o.Off);
        },
        (reader, tick) => new VehicleLightsOrder(Wire.Id(reader), reader.ReadBoolean()) { Tick = tick });

    internal static readonly CommandCodec<SetFuelTap> Tap = new(
        (writer, o) =>
        {
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write(o.Slot);
            writer.Write((byte)o.Switch);
            writer.Write(o.On);
        },
        (reader, tick) => new SetFuelTap(Wire.Id(reader), Wire.Key(reader), Of((FuelSwitch)reader.ReadByte()), reader.ReadBoolean()) { Tick = tick });

    internal static readonly CommandCodec<SetWeaponSwitch> Weapon = new(
        (writer, o) =>
        {
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write(o.Station);
            writer.Write((byte)o.Weapon);
            writer.Write((byte)o.Switch);
            writer.Write(o.On);
        },
        (reader, tick) => new SetWeaponSwitch(Wire.Id(reader), Wire.Key(reader), Index(reader), Of((WeaponSwitch)reader.ReadByte()), reader.ReadBoolean())
        {
            Tick = tick,
        });

    internal static readonly CommandCodec<SetSpeedLimit> Speed = new(
        (writer, o) =>
        {
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write((byte)o.Limit);
        },
        (reader, tick) => new SetSpeedLimit(Wire.Id(reader), Of((SpeedLimit)reader.ReadByte())) { Tick = tick });

    internal static readonly CommandCodec<SetCombatStance> Stance = new(
        (writer, o) =>
        {
            writer.Write7BitEncodedInt(o.Vehicle.Value);
            writer.Write((byte)o.Stance);
        },
        (reader, tick) => new SetCombatStance(Wire.Id(reader), Of((CombatStance)reader.ReadByte())) { Tick = tick });

    /// <summary>
    /// The value read, if the enum has it.
    /// </summary>
    static T Of<T>(T value) where T : struct, Enum => Enum.IsDefined(value) ? value : throw new InvalidDataException($"No {typeof(T).Name} is {value}.");

    /// <summary>
    /// A weapon's place at its station.
    /// </summary>
    static int Index(BinaryReader reader)
    {
        int index = reader.ReadByte();
        return index < Wire.MostWeapons ? index : throw new InvalidDataException($"No station has a weapon {index}.");
    }

    static void Write(BinaryWriter writer, IReadOnlyList<CharacterId> characters)
    {
        int count = Math.Min(characters.Count, MostCharacters);
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < count; i++) Write(writer, characters[i]);
    }

    static void Write(BinaryWriter writer, CharacterId character)
    {
        writer.Write(character.Slot);
        writer.Write(character.Generation);
    }

    static CharacterId Character(BinaryReader reader) => new(reader.ReadInt32(), reader.ReadInt32());

    static CharacterId[] Characters(BinaryReader reader)
    {
        int count = Wire.Count(reader, MostCharacters);
        if (count == 0) throw new InvalidDataException("An order to nobody.");

        var characters = new CharacterId[count];
        for (int i = 0; i < count; i++) characters[i] = Character(reader);
        return characters;
    }

    /// <summary>
    /// A seat's number, -1 for any.
    /// </summary>
    static int Seat(BinaryReader reader)
    {
        int seat = reader.ReadInt32();
        return seat >= -1 && seat < Wire.MostSeats ? seat : throw new InvalidDataException($"No vehicle has a seat {seat}.");
    }
}
