using Meitou.Simulation.Production;

namespace Stockroom.Core;

/// <summary>
/// A farm is measured a whole crop at a time, from one planting to the next: its harvest comes in one burst after a day or more of growing, so no
/// shorter span says what it makes. Every number here but the last two is of the crop now in the field.
/// </summary>
sealed class Crop
{
    /// <summary>FarmState.Plantings at the last look. The game does not save that counter: every farm it makes or loads starts at 1
    /// (ProductionSystem.cs:391 sows it once), and so does this after a load.</summary>
    public int Plantings = 1;
    public int Harvested;
    public float Growth, Death;
    /// <summary>FarmState.LiveHours at the last look, the farm's own clock; -1 before it has one. A float, as the game saves it.</summary>
    public float Clock = -1;
    /// <summary>Seen from its planting, and grown only in hours that were counted.</summary>
    public bool Whole;
    public float Made, Hours;
    /// <summary>The last whole crop: its harvest and the hours it could run; no hours before one is measured.</summary>
    public float LastMade, LastHours;

    /// <summary>The hours <see cref="PerDay"/> is over: the last whole crop's, or longer when the one in the field already is, so that a farm left
    /// ripe or without workers falls instead of keeping an old number. 0: no rate yet.</summary>
    public float Span => LastHours > 0 ? MathF.Max(LastHours, Hours) : 0;
    public float PerDay => Span > 0 ? LastMade / Span * 24 : 0;

    public static Crop Of(FarmState farm)
    {
        var crop = new Crop();
        crop.Note(farm);
        return crop;
    }

    /// <summary>After a tick's harvest is added: closes the crop when the farm has been sown again.</summary>
    public void Look(FarmState farm)
    {
        // The game sets a farm's clock at every step of one that runs or is frozen, so over an hour between two looks is one that was not stepped.
        // Stepped again it catches up (ProductionSystem.TimeSkip), which can leave the crop ripe, dead or started over, all in hours not counted
        // here. Growth it adds short of ripe does not last: the next step sets it back to the plants' own. A freeze adds nothing.
        bool sown = farm.Plantings > Plantings;
        bool away = Clock >= 0 && (float)farm.LiveHours - Clock > 1;
        if (away && (sown || farm.Death > Death + 0.001f || farm.Harvested < Harvested || Growth < 1 && farm.Growth >= 1)) Whole = false;

        if (sown)
        {
            if (Whole && Hours > 0) (LastMade, LastHours) = (Made, Hours);
            // A new crop counts when this is the look right after its planting: sown once, and nothing grown yet.
            Whole = farm.Plantings == Plantings + 1 && farm.Growth <= 0;
            Made = Hours = 0;
        }
        Note(farm);
    }

    void Note(FarmState farm)
    {
        (Plantings, Harvested, Growth, Death) = (farm.Plantings, farm.Harvested, farm.Growth, farm.Death);
        Clock = double.IsNaN(farm.LiveHours) ? -1 : (float)farm.LiveHours;
    }

    public void Write(BinaryWriter w)
    {
        w.Write(Harvested);
        w.Write(Growth);
        w.Write(Death);
        w.Write(Clock);
        w.Write(Whole);
        w.Write(Made);
        w.Write(Hours);
        w.Write(LastMade);
        w.Write(LastHours);
    }

    public static Crop Read(BinaryReader r)
    {
        var crop = new Crop
        {
            Harvested = r.ReadInt32(), Growth = Tally.Finite(r.ReadSingle()), Death = Tally.Finite(r.ReadSingle()),
            Clock = Tally.Finite(r.ReadSingle()), Whole = r.ReadBoolean(), Made = Tally.Finite(r.ReadSingle()), Hours = Tally.Finite(r.ReadSingle()),
            LastMade = Tally.Finite(r.ReadSingle()), LastHours = Tally.Finite(r.ReadSingle()),
        };
        if (crop.Made < 0 || crop.Hours < 0 || crop.LastMade < 0 || crop.LastHours < 0) throw new InvalidDataException("crop");
        return crop;
    }
}

/// <summary>
/// What one machine made and used in the last 24 game hours in which it could run: a bucket per running hour, the newest at <c>Head</c> and part full.
/// Saved and hashed, the baselines with it, so a loaded world counts on as the one that never stopped.
/// </summary>
sealed class Tally
{
    public const int Buckets = 24;
    const int Version = 2, MostTallies = 100_000, MostItems = 4096;

    /// <summary>The building record and what it makes: a machine that changes either starts again.</summary>
    public string Kind = "";
    public int Head, Filled;
    public float Partial;
    public readonly SortedDictionary<string, float[]> Made = new(StringComparer.Ordinal), Used = new(StringComparer.Ordinal);

    /// <summary>A farm's harvest is here and not in <see cref="Made"/>; null for the rest.</summary>
    public Crop? Crop;

    // The machine as it was at the last tick: what the next tick's rise is measured from. Progress is a farm's output count.
    public float Progress, Metal;
    public bool Burning;
    /// <summary>A farm's count of yield rolls. The game does not save it either, so neither is it saved here: both start at 0.</summary>
    public int Rolls;

    // Only for the window: when it last made something, and how far the craft or the plant in hand was.
    public long Worked = long.MinValue / 2, Smelted = -1;
    public float Job;

    public float Hours => Filled + Partial;

    public void Add(SortedDictionary<string, float[]> into, string item, float amount)
    {
        if (amount <= 0) return;
        if (!into.TryGetValue(item, out var hours)) into[item] = hours = new float[Buckets];
        hours[Head] += amount;
    }

    public void Run(float hours)
    {
        if (Crop is not null) Crop.Hours += hours;
        Partial += hours;
        while (Partial >= 1)
        {
            Partial -= 1;
            Head = (Head + 1) % Buckets;
            Filled = Math.Min(Filled + 1, Buckets - 1);
            Drop(Made);
            Drop(Used);
        }
    }

    /// <summary>Empties the bucket the new hour takes over, and forgets an item with nothing left.</summary>
    void Drop(SortedDictionary<string, float[]> series)
    {
        List<string>? gone = null;
        foreach (var (item, hours) in series)
        {
            hours[Head] = 0;
            if (Array.TrueForAll(hours, h => h == 0)) (gone ??= []).Add(item);
        }
        if (gone is not null)
            foreach (var item in gone) series.Remove(item);
    }

    /// <summary>So many a game day over the hours measured; 0 before any.</summary>
    public float PerDay(SortedDictionary<string, float[]> series, string item)
    {
        if (Hours <= 0 || !series.TryGetValue(item, out var hours)) return 0;
        // Newest first, the order they are saved in: a loaded world adds them up to the same number as the one that never stopped.
        float sum = 0;
        for (int k = 0; k < Buckets; k++) sum += hours[(Head - k + Buckets) % Buckets];
        return sum / Hours * 24;
    }

    public void Reset(string kind)
    {
        Kind = kind;
        Head = Filled = 0;
        Partial = 0;
        Made.Clear();
        Used.Clear();
        Crop = null;
    }

    public static void Write(BinaryWriter w, SortedDictionary<string, Tally> tallies)
    {
        w.Write((byte)Version);
        w.Write(tallies.Count);
        foreach (var (site, t) in tallies)
        {
            w.Write(site);
            w.Write(t.Kind);
            w.Write((byte)t.Filled);
            w.Write(t.Partial);
            w.Write(t.Progress);
            w.Write(t.Metal);
            w.Write(t.Burning);
            t.Write(w, t.Made);
            t.Write(w, t.Used);
            w.Write(t.Crop is not null);
            t.Crop?.Write(w);
        }
    }

    /// <summary>The buckets in use, newest first.</summary>
    void Write(BinaryWriter w, SortedDictionary<string, float[]> series)
    {
        w.Write(series.Count);
        foreach (var (item, hours) in series)
        {
            w.Write(item);
            for (int k = 0; k <= Filled; k++) w.Write(hours[(Head - k + Buckets) % Buckets]);
        }
    }

    /// <summary>False: the data is of another version or damaged, and nothing of it is taken.</summary>
    public static bool Read(BinaryReader r, SortedDictionary<string, Tally> into)
    {
        into.Clear();
        try
        {
            if (r.ReadByte() != Version) return false;
            int count = Count(r, MostTallies);
            for (int n = 0; n < count; n++)
            {
                string site = r.ReadString();
                var t = new Tally { Kind = r.ReadString(), Filled = r.ReadByte() };
                if (t.Filled >= Buckets) throw new InvalidDataException("hours");
                t.Partial = Finite(r.ReadSingle());
                if (t.Partial is < 0 or > 1) throw new InvalidDataException("part hour");
                t.Progress = Finite(r.ReadSingle());
                t.Metal = Finite(r.ReadSingle());
                t.Burning = r.ReadBoolean();
                t.Read(r, t.Made);
                t.Read(r, t.Used);
                if (r.ReadBoolean()) t.Crop = Crop.Read(r);
                into[site] = t;
            }
            return true;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or FormatException or ArgumentException)
        {
            into.Clear();
            return false;
        }
    }

    void Read(BinaryReader r, SortedDictionary<string, float[]> series)
    {
        int count = Count(r, MostItems);
        for (int n = 0; n < count; n++)
        {
            string item = r.ReadString();
            var hours = new float[Buckets];
            // Head is 0 after a load: the newest at 0, the one before it at 23, and so on.
            for (int k = 0; k <= Filled; k++) hours[(Buckets - k) % Buckets] = Finite(r.ReadSingle());
            series[item] = hours;
        }
    }

    static int Count(BinaryReader r, int most) => r.ReadInt32() is var n && n >= 0 && n <= most ? n : throw new InvalidDataException("count");

    public static float Finite(float f) => float.IsFinite(f) ? f : throw new InvalidDataException("number");
}
