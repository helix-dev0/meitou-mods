using System.Numerics;
using Foreman.Core;

namespace Foreman.Gear;

/// <summary>
/// A piece someone is going for. It is known by the storage and by what it is, not by the object: that survives a save, and a player who moves it
/// about. It is looked up again at every step.
/// </summary>
sealed record Wanted(GearSlot Slot, string Site, string Record, string Name, string Company, string Material, string Tags, int Level, float Quality, int X, int Y);

/// <summary>One person's trip to storage. Nothing is taken until they are there, and then in one go.</summary>
sealed class Errand
{
    public required string Clan { get; init; }
    /// <summary>Asked for with Equip now: goes on while the clan's upkeep is switched off.</summary>
    public bool Asked { get; init; }
    /// <summary>The game hour the walk to the next storage began.</summary>
    public double Since { get; set; }
    public bool Sent { get; set; }
    /// <summary>Where the order sends them: how our order is told from a player's.</summary>
    public Vector3 Goal { get; set; }
    public int Tries { get; set; }
    /// <summary>The game hour of the last order.</summary>
    public double Tried { get; set; }
    /// <summary>In the order they are fetched: all of one storage, then the next.</summary>
    public required List<Wanted> Pieces { get; init; }
}

/// <summary>Why someone is left in peace for a while, and the storages they could not get to.</summary>
sealed class Rest
{
    public double Until { get; set; }
    public SortedDictionary<string, double> Avoid { get; } = new(StringComparer.Ordinal);
}

/// <summary>What the gear side saves and hashes: the trips, who pressed Equip now and who is resting. All by lasting id, in order.</summary>
sealed class GearState
{
    const int MostPieces = 64;

    public SortedDictionary<ulong, Errand> Errands { get; } = [];
    public SortedSet<ulong> Asked { get; } = [];
    public SortedDictionary<ulong, Rest> Resting { get; } = [];

    public void Write(BinaryWriter w)
    {
        w.Write(Errands.Count);
        foreach (var (who, e) in Errands)
        {
            w.Write(who); w.Write(e.Clan); w.Write(e.Asked); w.Write(e.Since); w.Write(e.Sent);
            w.Write(e.Goal.X); w.Write(e.Goal.Y); w.Write(e.Goal.Z); w.Write(e.Tries); w.Write(e.Tried);
            Wire.Write(w, e.Pieces, static (w, p) =>
            {
                w.Write((byte)p.Slot); w.Write(p.Site); w.Write(p.Record); w.Write(p.Name); w.Write(p.Company); w.Write(p.Material); w.Write(p.Tags);
                w.Write(p.Level); w.Write(p.Quality); w.Write(p.X); w.Write(p.Y);
            });
        }
        w.Write(Asked.Count);
        foreach (ulong who in Asked) w.Write(who);
        w.Write(Resting.Count);
        foreach (var (who, rest) in Resting)
        {
            w.Write(who); w.Write(rest.Until); w.Write(rest.Avoid.Count);
            foreach (var (site, until) in rest.Avoid) { w.Write(site); w.Write(until); }
        }
    }

    public void Read(BinaryReader r)
    {
        Errands.Clear();
        Asked.Clear();
        Resting.Clear();
        for (int n = Wire.Count(r); n > 0; n--)
        {
            ulong who = r.ReadUInt64();
            Errands[who] = new Errand
            {
                Clan = r.ReadString(), Asked = r.ReadBoolean(), Since = r.ReadDouble(), Sent = r.ReadBoolean(),
                Goal = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), Tries = r.ReadInt32(), Tried = r.ReadDouble(),
                Pieces = [.. Wire.Read(r, static r => new Wanted((GearSlot)r.ReadByte(), r.ReadString(), r.ReadString(), r.ReadString(), r.ReadString(),
                    r.ReadString(), r.ReadString(), r.ReadInt32(), r.ReadSingle(), r.ReadInt32(), r.ReadInt32()), MostPieces)],
            };
        }
        for (int n = Wire.Count(r); n > 0; n--) Asked.Add(r.ReadUInt64());
        for (int n = Wire.Count(r); n > 0; n--)
        {
            ulong who = r.ReadUInt64();
            var rest = Resting[who] = new Rest { Until = r.ReadDouble() };
            for (int k = Wire.Count(r); k > 0; k--) { string site = r.ReadString(); rest.Avoid[site] = r.ReadDouble(); }
        }
    }
}
