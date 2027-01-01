using System.Numerics;
using Meitou.Data.World;

namespace VehicleFramework.Vehicles;

/// <summary>
/// The motions on the wire (<see cref="VehicleMotions"/>), rounded coarsely, so that a parked vehicle's bytes stay the same: about 55 bytes for
/// a motor vehicle on four wheels. A wheel's tyre forces are not sent.
/// </summary>
sealed class MotionsCodec : Meitou.Simulation.Network.ISnapshotExtraCodec<VehicleMotions>
{
    /// <summary>
    /// The steps of each rounded figure: a quaternion's part, a speed (per unit a second), a steering turn (per radian), a wheel's turn (per
    /// whole turn) and its drop (per unit).
    /// </summary>
    const float TurnSteps = short.MaxValue, SpeedSteps = 10, SteerSteps = 10000, SpinSteps = 65536, DropSteps = 100;

    /// <summary>
    /// A rotation whose squared length is under this is none.
    /// </summary>
    const float NoRotation = 1e-6f;

    const int Grounded = 1, Spinning = 2, GroundShift = 2;

    /// <summary>
    /// What follows the wheels.
    /// </summary>
    const int Engine = 1, Horn = 2, Stations = 4, Course = 8;

    /// <summary>
    /// The engine's age is sent to a tenth of a second up to this (seconds): past it nothing of a start is left to hear, and the bytes of a
    /// parked vehicle stay the same. A throttle and a course's power go to a hundredth.
    /// </summary>
    internal const float MostAge = 2;
    const float AgeSteps = 10, ShareSteps = 100;

    public void Write(BinaryWriter writer, VehicleMotions motions)
    {
        int count = Math.Min(motions.All.Count, Wire.MostVehicles);
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < count; i++)
        {
            var m = motions.All[i];
            writer.Write7BitEncodedInt(m.Id.Value);
            Wire.Write(writer, m.Position);
            // One that is no rotation goes as none: the reader refuses a length of zero.
            float length = m.Rotation.LengthSquared();
            var turn = float.IsFinite(length) && length > NoRotation ? Quaternion.Normalize(m.Rotation) : Quaternion.Identity;
            writer.Write(Short(turn.X, TurnSteps));
            writer.Write(Short(turn.Y, TurnSteps));
            writer.Write(Short(turn.Z, TurnSteps));
            writer.Write(Short(turn.W, TurnSteps));
            writer.Write(Short(m.Speed, SpeedSteps));

            int wheels = Math.Min(m.Wheels.Length, Wire.MostWheels);
            writer.Write((byte)wheels);
            for (int w = 0; w < wheels; w++)
            {
                var wheel = m.Wheels[w];
                writer.Write(Short(wheel.Steer, SteerSteps));
                writer.Write(unchecked((ushort)(int)MathF.Round(Wire.Finite(wheel.Spin) % MathF.Tau / MathF.Tau * SpinSteps)));
                writer.Write(Short(wheel.Drop, DropSteps));
                writer.Write((byte)((wheel.Grounded ? Grounded : 0) | (wheel.Spinning ? Spinning : 0) | (int)wheel.Ground << GroundShift));
            }

            WriteParts(writer, m);
        }
    }

    static void WriteParts(BinaryWriter writer, in VehicleMotion m)
    {
        int stations = Math.Min(m.Angles.Length, Wire.MostStations);
        writer.Write((byte)((m.EngineOn ? Engine : 0) | (m.HornTick >= 0 ? Horn : 0) | (stations > 0 ? Stations : 0) | (m.Course is null ? 0 : Course)));
        if (m.EngineOn)
        {
            writer.Write((byte)(Math.Clamp(Wire.Finite(m.EngineAge), 0, MostAge) * AgeSteps));
            writer.Write((sbyte)MathF.Round(Math.Clamp(Wire.Finite(m.Throttle), -1, 1) * ShareSteps));
        }

        if (m.HornTick >= 0) writer.Write7BitEncodedInt64(m.HornTick);
        if (stations > 0)
        {
            writer.Write7BitEncodedInt(stations);
            for (int i = 0; i < stations; i++)
            {
                int angles = Math.Min(m.Angles[i].Length, Wire.MostAngles);
                writer.Write((byte)angles);
                for (int a = 0; a < angles; a++) writer.Write(Angle(m.Angles[i][a]));
            }
        }

        if (m.Course is { } course)
        {
            writer.Write(Angle(MathF.Atan2(course.SetsOff.X, course.SetsOff.Y)));
            writer.Write(Angle(MathF.Atan2(course.EndsUp.X, course.EndsUp.Y)));
            writer.Write((byte)MathF.Round(Math.Clamp(Wire.Finite(course.Power), 0, 1) * ShareSteps));
        }
    }

    /// <summary>
    /// An angle within half a turn either way, as the steering's are rounded.
    /// </summary>
    static short Angle(float radians) => Short(MathF.IEEERemainder(Wire.Finite(radians), MathF.Tau), SteerSteps);

    static VehicleMotion ReadParts(BinaryReader reader, VehicleMotion motion)
    {
        int flags = reader.ReadByte();
        if (flags > (Engine | Horn | Stations | Course)) throw new InvalidDataException($"A motion with parts of {flags}.");

        if ((flags & Engine) != 0)
        {
            int age = reader.ReadByte(), throttle = reader.ReadSByte();
            if (age > MostAge * AgeSteps || Math.Abs(throttle) > ShareSteps) throw new InvalidDataException($"An engine {age} old at a throttle of {throttle}.");

            motion = motion with { EngineOn = true, EngineAge = age / AgeSteps, Throttle = throttle / ShareSteps };
        }

        if ((flags & Horn) != 0)
        {
            long tick = reader.Read7BitEncodedInt64();
            motion = motion with { HornTick = tick >= 0 ? tick : throw new InvalidDataException($"A horn at tick {tick}.") };
        }

        if ((flags & Stations) != 0)
        {
            var angles = new float[Wire.Count(reader, Wire.MostStations)][];
            for (int i = 0; i < angles.Length; i++)
            {
                int count = reader.ReadByte();
                if (count > Wire.MostAngles) throw new InvalidDataException($"A station of {count} angles.");

                angles[i] = new float[count];
                for (int a = 0; a < count; a++) angles[i][a] = reader.ReadInt16() / SteerSteps;
            }

            motion = motion with { Angles = angles };
        }

        if ((flags & Course) != 0)
        {
            float off = reader.ReadInt16() / SteerSteps, up = reader.ReadInt16() / SteerSteps;
            int power = reader.ReadByte();
            if (power > ShareSteps) throw new InvalidDataException($"A course driven at {power}.");

            motion = motion with
            {
                Course = new SteeredCourse(new Vector2(MathF.Sin(off), MathF.Cos(off)), new Vector2(MathF.Sin(up), MathF.Cos(up))) { Power = power / ShareSteps },
            };
        }

        return motion;
    }

    static short Short(float value, float steps) => (short)Math.Clamp(MathF.Round(Wire.Finite(value) * steps), -short.MaxValue, short.MaxValue);

    public VehicleMotions Read(BinaryReader reader)
    {
        int count = Wire.Count(reader, Wire.MostVehicles);
        var all = new VehicleMotion[count];
        for (int i = 0; i < count; i++)
        {
            var id = Wire.Id(reader);
            var position = Wire.Vector(reader);
            var turn = new Quaternion(reader.ReadInt16() / TurnSteps, reader.ReadInt16() / TurnSteps, reader.ReadInt16() / TurnSteps,
                reader.ReadInt16() / TurnSteps);
            if (!(turn.LengthSquared() > NoRotation)) throw new InvalidDataException("A rotation of no length.");

            float speed = reader.ReadInt16() / SpeedSteps;
            int wheelCount = reader.ReadByte();
            if (wheelCount > Wire.MostWheels) throw new InvalidDataException($"A vehicle of {wheelCount} wheels.");

            var wheels = new WheelView[wheelCount];
            for (int w = 0; w < wheelCount; w++)
            {
                float steer = reader.ReadInt16() / SteerSteps, spin = reader.ReadUInt16() / SpinSteps * MathF.Tau,
                    drop = reader.ReadInt16() / DropSteps;
                int flags = reader.ReadByte();
                var ground = (GroundType)(flags >> GroundShift);
                if (!Enum.IsDefined(ground)) throw new InvalidDataException($"No ground of type {(int)ground}.");

                wheels[w] = new WheelView(steer, spin, drop) { Grounded = (flags & Grounded) != 0, Spinning = (flags & Spinning) != 0, Ground = ground };
            }

            all[i] = ReadParts(reader, new VehicleMotion(id, position, Quaternion.Normalize(turn), speed, wheels));
        }

        Wire.End(reader);
        return new VehicleMotions(all);
    }
}
