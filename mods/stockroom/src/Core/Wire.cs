using System.Numerics;
using System.Runtime.CompilerServices;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Stockroom.Core;

/// <summary>
/// The view's way to the players: a table of the strings (record ids, sites, names), then the clans, which point into it. Every count and length is
/// checked, and anything out of range throws.
/// </summary>
sealed class ViewCodec : ISnapshotExtraCodec<StockroomView>
{
    const int Version = 2;
    const int MostStrings = 200_000, MostClans = 1000, MostOutposts = 10_000, MostRows = 20_000, MostItems = 5000, MostLength = 1000;

    /// <summary>The bytes of a view already made: the game asks for them again at every publish.</summary>
    static readonly ConditionalWeakTable<StockroomView, byte[]> Made = [];

    public static void Keep(StockroomView view, byte[] bytes) => Made.AddOrUpdate(view, bytes);

    public void Write(BinaryWriter writer, StockroomView view) => writer.Write(Made.GetValue(view, Encode));

    public static byte[] Encode(StockroomView view)
    {
        var strings = new List<string>();
        var places = new Dictionary<string, int>(StringComparer.Ordinal);
        using var body = new MemoryStream();
        using (var w = new BinaryWriter(body, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            void Ref(string s)
            {
                if (!places.TryGetValue(s, out int at))
                {
                    places[s] = at = strings.Count;
                    strings.Add(s);
                }
                Number(at);
            }
            void Number(long n) => w.Write7BitEncodedInt64(n);
            void Signed(long n) => Number(n << 1 ^ n >> 63);
            void Position(Vector3 p)
            {
                Signed((long)MathF.Round(p.X));
                Signed((long)MathF.Round(p.Y));
                Signed((long)MathF.Round(p.Z));
            }
            // Rates and hours, in tenths.
            void Rate(float f) => Number((long)MathF.Round(MathF.Max(0, f) * 10));
            void Items(IReadOnlyList<Held> items)
            {
                Number(items.Count);
                foreach (var held in items)
                {
                    Ref(held.Item);
                    Number(held.Count);
                }
            }

            Number(view.Clans.Count);
            foreach (var clan in view.Clans)
            {
                Signed(clan.Faction);
                Number(clan.Outposts.Count);
                foreach (var outpost in clan.Outposts)
                {
                    Signed(outpost.Town);
                    Ref(outpost.Name);
                    Number(outpost.Stores.Count);
                    foreach (var s in outpost.Stores)
                    {
                        Ref(s.Site);
                        Ref(s.Building);
                        Position(s.Position);
                        Ref(s.Own);
                        Number(s.Capacity);
                        w.Write((byte)MathF.Round(Math.Clamp(s.Fill, 0, 1) * 100));
                        Items(s.Items);
                    }
                    Number(outpost.Makers.Count);
                    foreach (var m in outpost.Makers)
                    {
                        Ref(m.Site);
                        Ref(m.Building);
                        Position(m.Position);
                        Ref(m.Makes);
                        Number(m.Inputs.Count);
                        foreach (var input in m.Inputs)
                        {
                            Ref(input.Item);
                            w.Write(input.PerUnit);
                            Rate(input.UsedPerDay);
                        }
                        Items(m.Items);
                        Number(m.Workers);
                        Number(m.Spots);
                        Rate(m.PerDay);
                        Rate(m.MostPerDay);
                        Rate(m.Hours);
                        w.Write(m.Working);
                        w.Write(m.ByCrop);
                        w.Write((byte)m.Holdup);
                        Ref(m.Lacks);
                        Number(m.Finished.Count);
                        foreach (var (item, perDay) in m.Finished)
                        {
                            Ref(item);
                            Rate(perDay);
                        }
                    }
                    Number(outpost.People.Count);
                    foreach (var p in outpost.People)
                    {
                        Number(p.Id.Slot);
                        Signed(p.Id.Generation);
                        Ref(p.Name);
                        Position(p.Position);
                        Items(p.Items);
                    }
                }
            }
        }

        using var all = new MemoryStream();
        using (var w = new BinaryWriter(all, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write((byte)Version);
            w.Write7BitEncodedInt(strings.Count);
            foreach (var s in strings) w.Write(s.Length <= MostLength ? s : s[..MostLength]);
            w.Write(body.GetBuffer(), 0, (int)body.Length);
        }
        return all.ToArray();
    }

    public StockroomView Read(BinaryReader r)
    {
        if (r.ReadByte() != Version) throw Bad("version");

        var strings = new string[Count(MostStrings)];
        for (int k = 0; k < strings.Length; k++)
        {
            strings[k] = r.ReadString();
            if (strings[k].Length > MostLength) throw Bad("string");
        }

        return new(Rows(MostClans, Clan));

        long Number(long most = int.MaxValue) => r.Read7BitEncodedInt64() is var n && n >= 0 && n <= most ? n : throw Bad("number");
        long Signed()
        {
            ulong n = (ulong)r.Read7BitEncodedInt64();
            return (long)(n >> 1) ^ -(long)(n & 1);
        }
        // Nothing is made for a count the bytes left cannot hold.
        int Count(long most)
        {
            int n = (int)Number(most);
            return n <= r.BaseStream.Length - r.BaseStream.Position ? n : throw Bad("count");
        }
        T[] Rows<T>(int most, Func<T> row)
        {
            var rows = new T[Count(most)];
            for (int k = 0; k < rows.Length; k++) rows[k] = row();
            return rows;
        }
        int Int() => Signed() is var n && n is >= int.MinValue and <= int.MaxValue ? (int)n : throw Bad("number");
        string Ref() => strings.Length > 0 ? strings[Number(strings.Length - 1)] : throw Bad("string");
        Vector3 Position() => new(Int(), Int(), Int());
        float Rate() => Number() / 10f;
        Held Item() => new(Ref(), (int)Number());
        Held[] Items() => Rows(MostItems, Item);
        float Real() => r.ReadSingle() is var f && float.IsFinite(f) && f >= 0 ? f : throw Bad("number");

        ClanStock Clan() => new(Int(), Rows(MostOutposts, Post));
        Outpost Post() => new(Int(), Ref(), Rows(MostRows, Storage), Rows(MostRows, Machine), Rows(MostRows, Who));
        Store Storage()
        {
            string site = Ref(), building = Ref();
            var at = Position();
            string own = Ref();
            int capacity = (int)Number();
            byte fill = r.ReadByte();
            if (fill > 100) throw Bad("fill");
            return new(site, building, at, own, capacity, fill / 100f, Items());
        }
        Maker Machine()
        {
            string site = Ref(), building = Ref();
            var at = Position();
            string makes = Ref();
            var inputs = Rows(MostItems, () => new Intake(Ref(), Real(), Rate()));
            var items = Items();
            int workers = (int)Number(), spots = (int)Number();
            float perDay = Rate(), most = Rate(), hours = Rate();
            bool working = r.ReadBoolean(), byCrop = r.ReadBoolean();
            var holdup = (Holdup)r.ReadByte();
            if (holdup > Holdup.Nobody) throw Bad("holdup");
            string lacks = Ref();
            var finished = Rows(MostItems, () => (Ref(), Rate()));
            return new(site, building, at, makes, inputs, items, workers, spots, perDay, most, hours, working, holdup, lacks) { Finished = finished, ByCrop = byCrop };
        }
        Person Who()
        {
            var id = new CharacterId((int)Number(), Int());
            return new(id, Ref(), Position(), Items());
        }
    }

    static InvalidDataException Bad(string what) => new($"bad {what} in Stockroom's data");
}
