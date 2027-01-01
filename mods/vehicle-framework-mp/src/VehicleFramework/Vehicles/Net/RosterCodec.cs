namespace VehicleFramework.Vehicles;

/// <summary>
/// The roster, the snapshot extra of what changes rarely about each vehicle: <see cref="VehicleViews"/> as a joined player's game gets it, its
/// poses and wheels coming apart from it (<see cref="VehicleMotions"/>), and its figures from <see cref="VehicleGauges"/>. A definition holds
/// code and cannot be sent: the reader fits its own of the same id with the components named (<see cref="VehicleFits"/>). What none of the three
/// sends keeps its default.
/// </summary>
sealed class RosterCodec(IReadOnlyDictionary<string, VehicleDefinition> definitions, IReadOnlyDictionary<string, ComponentDefinition> components)
    : Meitou.Simulation.Network.ISnapshotExtraCodec<VehicleViews>
{
    const byte Format = 2;

    /// <summary>
    /// A tank's switches, and a weapon's, as bits.
    /// </summary>
    const int Use = 1, Gives = 2, Takes = 4, Armed = 1, AtWill = 2;

    [Flags]
    enum State : ushort
    {
        Held = 1,
        Broken = 2,
        Destroyed = 4,
        Burning = 8,
        Down = 16,
        Recoverable = 32,
        Ordered = 64,
        Steered = 128,
        LightsOff = 256,
        LampsDead = 512,
        Dry = 1024,
        Refuelable = 2048,
    }

    /// <summary>
    /// The most fitted definitions kept: past it they are dropped and made anew.
    /// </summary>
    const int MostFits = 256;

    /// <summary>
    /// The definitions as given to the views, one for each id and what is fitted: the display may keep what it worked out of one.
    /// </summary>
    readonly Dictionary<string, VehicleDefinition> _fitted = new(StringComparer.Ordinal);
    /// <summary>
    /// What has been logged: an id this game has no definition of, or what is wrong with a fit.
    /// </summary>
    readonly HashSet<string> _logged = new(StringComparer.Ordinal);

    public void Write(BinaryWriter writer, VehicleViews views)
    {
        writer.Write(Format);
        int count = Math.Min(views.All.Count, Wire.MostVehicles);
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < count; i++) Write(writer, views.All[i]);
    }

    static void Write(BinaryWriter writer, VehicleSnapshot v)
    {
        writer.Write7BitEncodedInt(v.Id.Value);
        writer.Write(v.Definition.Id);
        writer.Write7BitEncodedInt(Math.Max(0, v.Owner + 1));
        writer.Write((ushort)((v.Held ? State.Held : 0) | (v.Broken ? State.Broken : 0) | (v.Destroyed ? State.Destroyed : 0)
            | (v.Burning ? State.Burning : 0) | (v.Down ? State.Down : 0) | (v.Recoverable ? State.Recoverable : 0)
            | (v.Ordered ? State.Ordered : 0) | (v.Steered ? State.Steered : 0) | (v.LightsOff ? State.LightsOff : 0)
            | (v.LampsDead ? State.LampsDead : 0) | (v.Dry ? State.Dry : 0) | (v.Refuelable ? State.Refuelable : 0)));
        writer.Write7BitEncodedInt(v.Items);

        int seats = Math.Min(v.Riders.Length, Wire.MostSeats);
        writer.Write7BitEncodedInt(seats);
        for (int s = 0; s < seats; s++)
        {
            var rider = v.Riders[s];
            writer.Write(!rider.IsNone);
            if (rider.IsNone) continue;

            writer.Write(rider.Slot);
            writer.Write(rider.Generation);
            writer.Write(s < v.Passive.Length && v.Passive[s]);
        }

        int stores = Math.Min(v.Stores.Length, Wire.MostStores);
        writer.Write7BitEncodedInt(stores);
        for (int i = 0; i < stores; i++)
        {
            var store = v.Stores[i];
            writer.Write(store.Key);
            writer.Write7BitEncodedInt(store.Width);
            writer.Write7BitEncodedInt(store.Height);
            writer.Write7BitEncodedInt(store.Taken);
            writer.Write(Wire.Finite(store.Weight));
        }

        writer.Write(v.BrokeTick);
        writer.Write(v.BlastTick);
        writer.Write(v.WreckedTick);
        if (v.BlastTick >= 0) Wire.Write(writer, v.BlastPoint);

        var fitted = v.Definition.Installed.Where(f => Wire.Crosses(f.Key) && Wire.Crosses(f.Value.Id))
            .OrderBy(f => f.Key, StringComparer.Ordinal).Take(Wire.MostSlots).ToArray();
        writer.Write7BitEncodedInt(fitted.Length);
        foreach (var (slot, component) in fitted)
        {
            writer.Write(slot);
            writer.Write(component.Id);
        }

        writer.Write((byte)v.SpeedLimit);
        writer.Write((byte)v.CombatStance);
        Write(writer, v.Taps);
        // The chassis' built-in tanks' switches are read off their views: the snapshot has them nowhere else.
        Write(writer, [.. v.Tanks.Where(t => t.Slot <= FuelTank.BuiltInSlot(0)).OrderByDescending(t => t.Slot).Select(t => t.Tap)]);

        int stations = Math.Min(v.Stations.Length, Wire.MostStations);
        writer.Write7BitEncodedInt(stations);
        for (int i = 0; i < stations; i++)
        {
            var weapons = v.Stations[i].Weapons;
            int count = Math.Min(weapons.Length, Wire.MostWeapons);
            writer.Write7BitEncodedInt(count);
            for (int k = 0; k < count; k++) writer.Write((byte)((weapons[k].Armed ? Armed : 0) | (weapons[k].AtWill ? AtWill : 0)));
        }

        // The extension block, its length first: what another faction can do with it, the owner's index + 1 and, only while there are any, a
        // wreck's emptied slots.
        int owner = Math.Max(0, v.TitleOwner + 1);
        var gone = v.Destroyed ? v.Gone.Where(Wire.Crosses).Take(Wire.MostSlots).ToArray() : [];
        var emptied = new MemoryStream();
        if (gone.Length > 0)
        {
            using var slots = new BinaryWriter(emptied, System.Text.Encoding.UTF8, leaveOpen: true);
            slots.Write7BitEncodedInt(gone.Length);
            foreach (string slot in gone) slots.Write(slot);
        }

        writer.Write7BitEncodedInt(1 + Size(owner) + (int)emptied.Length);
        writer.Write((byte)v.Theft);
        writer.Write7BitEncodedInt(owner);
        writer.Write(emptied.GetBuffer(), 0, (int)emptied.Length);
    }

    /// <summary>
    /// The bytes <see cref="BinaryWriter.Write7BitEncodedInt"/> takes for <paramref name="value"/>, not below 0.
    /// </summary>
    static int Size(int value)
    {
        int bytes = 1;
        for (uint left = (uint)value >> 7; left != 0; left >>= 7) bytes++;
        return bytes;
    }

    static void Write(BinaryWriter writer, IReadOnlyList<FuelTap> taps)
    {
        int count = Math.Min(taps.Count, Wire.MostTanks);
        writer.Write7BitEncodedInt(count);
        for (int i = 0; i < count; i++) writer.Write((byte)((taps[i].Use ? Use : 0) | (taps[i].Gives ? Gives : 0) | (taps[i].Takes ? Takes : 0)));
    }

    static FuelTap[] Taps(BinaryReader reader)
    {
        var taps = new FuelTap[Wire.Count(reader, Wire.MostTanks)];
        for (int i = 0; i < taps.Length; i++)
        {
            int bits = reader.ReadByte();
            if (bits > (Use | Gives | Takes)) throw new InvalidDataException($"A tank's switches of {bits}.");

            taps[i] = new FuelTap((bits & Use) != 0, (bits & Gives) != 0, (bits & Takes) != 0);
        }

        return taps;
    }

    public VehicleViews Read(BinaryReader reader)
    {
        byte format = reader.ReadByte();
        if (format != Format) throw new InvalidDataException($"A roster of format {format}, not {Format}.");

        int count = Wire.Count(reader, Wire.MostVehicles);
        var all = new List<VehicleSnapshot>(count);
        for (int i = 0; i < count; i++)
            if (Vehicle(reader) is { } v) all.Add(v);

        Wire.End(reader);
        return new VehicleViews(all) { Role = VehicleRole.Remote };
    }

    /// <summary>
    /// The next vehicle of the roster; null for one of an unknown definition, read all the same.
    /// </summary>
    VehicleSnapshot? Vehicle(BinaryReader reader)
    {
        var id = Wire.Id(reader);
        string name = Wire.Text(reader);
        int owner = Wire.Count(reader) - 1;
        var state = (State)reader.ReadUInt16();
        int items = Wire.Count(reader);

        var riders = new CharacterId[Wire.Count(reader, Wire.MostSeats)];
        var passive = new bool[riders.Length];
        for (int s = 0; s < riders.Length; s++)
        {
            riders[s] = CharacterId.None;
            if (!reader.ReadBoolean()) continue;

            riders[s] = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
            passive[s] = reader.ReadBoolean();
        }

        var stores = new StoreView[Wire.Count(reader, Wire.MostStores)];
        for (int i = 0; i < stores.Length; i++)
        {
            string key = Wire.Text(reader);
            stores[i] = new StoreView(key, key == VehicleAmmo.Key(id), Wire.Count(reader), Wire.Count(reader), Wire.Count(reader), Wire.Float(reader));
        }

        long broke = reader.ReadInt64(), blast = reader.ReadInt64(), wrecked = reader.ReadInt64();
        var point = blast >= 0 ? Wire.Vector(reader) : default;

        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = Wire.Count(reader, Wire.MostSlots); i > 0; i--)
        {
            string slot = Wire.Key(reader);
            named[slot] = Wire.Key(reader);
        }

        var limit = (SpeedLimit)reader.ReadByte();
        var stance = (CombatStance)reader.ReadByte();
        if (!Enum.IsDefined(limit) || !Enum.IsDefined(stance)) throw new InvalidDataException($"No speed limit {(int)limit} or stance {(int)stance}.");

        var taps = Taps(reader);
        var builtIn = Taps(reader);
        var switches = new byte[Wire.Count(reader, Wire.MostStations)][];
        for (int i = 0; i < switches.Length; i++)
        {
            switches[i] = new byte[Wire.Count(reader, Wire.MostWeapons)];
            for (int k = 0; k < switches[i].Length; k++)
            {
                switches[i][k] = reader.ReadByte();
                if (switches[i][k] > (Armed | AtWill)) throw new InvalidDataException($"A weapon's switches of {switches[i][k]}.");
            }
        }

        // Only what the block's length holds: a shorter one leaves the rest as it comes, a longer one is passed over.
        int extension = Wire.Count(reader, Wire.Left(reader));
        long after = reader.BaseStream.Position + extension;
        var theft = extension > 0 ? (VehicleTheft)reader.ReadByte() : VehicleTheft.None;
        int title = reader.BaseStream.Position < after ? Wire.Count(reader) - 1 : -1;
        var gone = new string[state.HasFlag(State.Destroyed) && reader.BaseStream.Position < after ? Wire.Count(reader, Wire.MostSlots) : 0];
        for (int i = 0; i < gone.Length; i++) gone[i] = Wire.Key(reader);
        reader.BaseStream.Position = after;

        if (Definition(name, named) is not { } definition) return null;

        // As many seats as this game's definition has, whatever came: the display goes through them by it.
        int seats = definition.Seats.Count;
        if (riders.Length != seats)
        {
            int had = riders.Length;
            Array.Resize(ref riders, seats);
            Array.Resize(ref passive, seats);
            for (int s = had; s < seats; s++) riders[s] = CharacterId.None;
        }

        var fuelTaps = definition.FuelSlots.Select((slot, i) => i < taps.Length ? taps[i] : slot.Default).ToArray();
        var builtInTaps = definition.BuiltInTanks.Select((_, i) => i < builtIn.Length ? builtIn[i] : FuelTanks.BuiltInDefault).ToArray();

        return new VehicleSnapshot(id, definition, default, System.Numerics.Quaternion.Identity, [], riders)
        {
            Owner = owner,
            TitleOwner = title,
            Theft = theft,
            Gone = gone,
            Passive = passive,
            Held = state.HasFlag(State.Held),
            Broken = state.HasFlag(State.Broken),
            Destroyed = state.HasFlag(State.Destroyed),
            Burning = state.HasFlag(State.Burning),
            Down = state.HasFlag(State.Down),
            Recoverable = state.HasFlag(State.Recoverable),
            Ordered = state.HasFlag(State.Ordered),
            Steered = state.HasFlag(State.Steered),
            LightsOff = state.HasFlag(State.LightsOff),
            LampsDead = state.HasFlag(State.LampsDead),
            Dry = state.HasFlag(State.Dry),
            Refuelable = state.HasFlag(State.Refuelable),
            SpeedLimit = limit,
            CombatStance = stance,
            Taps = fuelTaps,
            // Their litres come with the gauges.
            Tanks = [.. FuelTanks.Of(definition, fuelTaps, builtInTaps).Select(t => new TankView(t.Slot, t.Pool == FuelPool.Cargo, t.Capacity, 0, t.Tap))],
            Stations = [.. definition.Stations.Select((station, i) => Station(station, i < switches.Length ? switches[i] : []))],
            Items = items,
            Stores = stores,
            BrokeTick = broke,
            BlastTick = blast,
            WreckedTick = wrecked,
            BlastPoint = point,
        };
    }

    /// <summary>
    /// A station with its weapons' switches (<paramref name="switches"/>; one missing is armed and at will), as many as the definition's has.
    /// What it aims at and how it stands come with the gauges and the motions.
    /// </summary>
    static StationView Station(WeaponStation station, byte[] switches)
    {
        int count = station.Weapons.Count;
        return new StationView([], false, false, false, false, [.. Enumerable.Repeat(-1L, count)])
        {
            Shots = new int[count],
            Looks = new WeaponLook[count],
            Weapons = [.. Enumerable.Range(0, count).Select(k =>
            {
                int bits = k < switches.Length ? switches[k] : Armed | AtWill;
                bool armed = (bits & Armed) != 0;
                return new WeaponView(armed, (bits & AtWill) != 0, armed ? WeaponStatus.NoOperator : WeaponStatus.Disarmed, -1, -1);
            })],
        };
    }

    /// <summary>
    /// The definition of <paramref name="id"/> with the components <paramref name="named"/>, the same object for the same fit.
    /// </summary>
    VehicleDefinition? Definition(string id, Dictionary<string, string> named)
    {
        if (!definitions.TryGetValue(id, out var registered))
        {
            Log(id, $"the server has a vehicle '{id}' this game has no definition of: not shown");
            return null;
        }

        string key = string.Join('\0', named.OrderBy(n => n.Key, StringComparer.Ordinal).Select(n => n.Key + '\0' + n.Value).Prepend(id));
        if (_fitted.TryGetValue(key, out var known)) return known;

        var made = VehicleFits.Of(registered, VehicleFits.Known(definitions.Values, components.Values), named, out var problem);
        if (problem is not null) Log($"{id}: {problem}", $"the server's '{id}' as this game can make it: {problem}");
        if (_fitted.Count >= MostFits) _fitted.Clear();
        return _fitted[key] = made;
    }

    void Log(string key, string line)
    {
        if (_logged.Add(key)) Console.Error.WriteLine("vehicles  " + line);
    }
}
