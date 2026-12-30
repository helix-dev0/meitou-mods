using System.Numerics;
using Foreman.Core;
using Meitou.Simulation.Items;

namespace Foreman.Clean;

/// <summary>Taking everything off a body; bringing what they hold to a storage or the Item Furnace; carrying the bare body to the Corpse Furnace.</summary>
enum CleanStep : byte { Strip, Store, Burn }

/// <summary>Something they carry that is not theirs to keep. Known by what it is, as the gear side knows its pieces: that survives a save.</summary>
sealed record Loot(string Record, string Company, string Material, string Tags, int Level, float Quality, int Count)
{
    public static Loot Of(ItemInstance i, int count) => new(i.Record, i.CompanyId, i.MaterialId, i.Tags, i.Level, i.Quality, count);
    public bool Is(ItemInstance i) => i.Record == Record && i.CompanyId == Company && i.MaterialId == Material && i.Tags == Tags && i.Level == Level && i.Quality == Quality;
}

/// <summary>One person's round: a body, or (<see cref="Body"/> 0) only putting away what they still hold.</summary>
sealed class CleanTrip
{
    public required string Clan { get; init; }
    /// <summary>By lasting id. Nobody else goes to it meanwhile.</summary>
    public ulong Body { get; set; }
    public string Name { get; init; } = "";
    public CleanStep Step { get; set; }
    /// <summary>The storage or furnace they are going to.</summary>
    public string Site { get; set; } = "";
    /// <summary>The game hour this step began.</summary>
    public double Since { get; set; }
    public bool Sent { get; set; }
    /// <summary>Where a move order of ours sends them: how it is told from a player's.</summary>
    public Vector3 Goal { get; set; }
    public int Tries { get; set; }
    public double Tried { get; set; }
}

/// <summary>What the clean-up side saves and hashes, all by lasting id, in order.</summary>
sealed class CleanState
{
    public SortedDictionary<ulong, CleanTrip> Trips { get; } = [];
    /// <summary>What each person holds that goes to a storage or the furnace.</summary>
    public SortedDictionary<ulong, List<Loot>> Loads { get; } = [];
    /// <summary>The game hour until which someone is left alone, and until which nobody tries a body again.</summary>
    public SortedDictionary<ulong, double> Resting { get; } = [];
    public SortedDictionary<ulong, double> Avoid { get; } = [];
    /// <summary>The Item Furnaces Foreman put something in, by building id: whose, and the game hour of the last piece or lighting.</summary>
    public SortedDictionary<string, (string Clan, double Since)> Furnaces { get; } = new(StringComparer.Ordinal);

    /// <summary>Nothing at all while nobody cleans up, so such a clan's hash is what it was.</summary>
    public void Write(BinaryWriter w)
    {
        if (Trips.Count + Loads.Count + Resting.Count + Avoid.Count + Furnaces.Count == 0) return;

        w.Write(Trips.Count);
        foreach (var (who, t) in Trips)
        {
            w.Write(who); w.Write(t.Clan); w.Write(t.Body); w.Write(t.Name); w.Write((byte)t.Step); w.Write(t.Site); w.Write(t.Since); w.Write(t.Sent);
            w.Write(t.Goal.X); w.Write(t.Goal.Y); w.Write(t.Goal.Z); w.Write(t.Tries); w.Write(t.Tried);
        }
        w.Write(Loads.Count);
        foreach (var (who, load) in Loads)
        {
            w.Write(who);
            Wire.Write(w, load, static (w, l) =>
            {
                w.Write(l.Record); w.Write(l.Company); w.Write(l.Material); w.Write(l.Tags); w.Write(l.Level); w.Write(l.Quality); w.Write(l.Count);
            });
        }
        foreach (var hours in new[] { Resting, Avoid })
        {
            w.Write(hours.Count);
            foreach (var (id, until) in hours) { w.Write(id); w.Write(until); }
        }
        w.Write(Furnaces.Count);
        foreach (var (site, f) in Furnaces) { w.Write(site); w.Write(f.Clan); w.Write(f.Since); }
    }

    public void Read(BinaryReader r, int version)
    {
        Trips.Clear();
        Loads.Clear();
        Furnaces.Clear();
        for (int n = Wire.Count(r); n > 0; n--)
        {
            ulong who = r.ReadUInt64();
            Trips[who] = new CleanTrip
            {
                Clan = r.ReadString(), Body = r.ReadUInt64(), Name = r.ReadString(),
                Step = r.ReadByte() is var step && step <= (byte)CleanStep.Burn ? (CleanStep)step : throw Wire.Bad("clean-up step"),
                Site = r.ReadString(), Since = r.ReadDouble(), Sent = r.ReadBoolean(), Goal = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                Tries = r.ReadInt32(), Tried = r.ReadDouble(),
            };
        }
        for (int n = Wire.Count(r); n > 0; n--)
        {
            ulong who = r.ReadUInt64();
            Loads[who] = [.. Wire.Read(r, static r => new Loot(r.ReadString(), r.ReadString(), r.ReadString(), r.ReadString(), r.ReadInt32(), r.ReadSingle(), r.ReadInt32()))];
        }
        foreach (var hours in new[] { Resting, Avoid })
        {
            hours.Clear();
            for (int n = Wire.Count(r); n > 0; n--) { ulong id = r.ReadUInt64(); hours[id] = r.ReadDouble(); }
        }
        if (version < 2) return;

        for (int n = Wire.Count(r); n > 0; n--) { string site = r.ReadString(); Furnaces[site] = (r.ReadString(), r.ReadDouble()); }
    }
}
