namespace CaravanRadio;

/// <summary>
/// A whole song and the biomes it fits. The bank has one event per biome, <c>Event__Biome</c>, which only a player who looks at that biome hears.
/// <see cref="Needs"/> names the mod whose recording it is, when that is another mod.
/// </summary>
public sealed record Song(string Id, string Title, string Event, double Seconds, string[] Biomes, string? Needs = null);

/// <summary>
/// One piece of Kenshi's biome music; a mix plays one of each layer (bed, middle, top) together. Time is day, night or any. Its event also is
/// <c>Event__Biome</c>.
/// </summary>
public sealed record MixPiece(string Biome, string Layer, string Time, string Event, double Seconds);

/// <summary>
/// What one biome hears: events posted together, and how long they last.
/// </summary>
public sealed record Part(string Biome, string Title, IReadOnlyList<string> Events, double Seconds);

/// <summary>
/// What the radio plays next: a part for each biome, all started together. It lasts as long as the longest.
/// </summary>
public sealed record Track(IReadOnlyList<Part> Parts)
{
    public double Seconds { get; } = Parts.Max(p => p.Seconds);
}

/// <summary>
/// What plays when: a track, a quiet time counted from its end, the next track. Knows nothing of the game; times are seconds on the caller's clock.
/// </summary>
public sealed class Schedule(IReadOnlyList<Song> songs, IReadOnlyList<MixPiece> pieces, RadioSettings settings, Random random)
{
    /// <summary>
    /// How long the bank's stop event fades (tools/radio_bank.py): the quiet time after a skip starts when it ends.
    /// </summary>
    public const double FadeSeconds = 2;

    /// <summary>
    /// The chance that a mix has its middle layer, and its top layer. The game leaves layers out too; the bed is always there, so a mix is never silent.
    /// </summary>
    const double LayerChance = 2.0 / 3;

    /// <summary>
    /// From how many of the songs closest in length to the first biome's the others pick: the shortest part decides how much longer it is quiet there.
    /// </summary>
    const int Closest = 3;

    /// <summary>
    /// The game's names for a region's music (docs/audio.md "Music"), as in its data field: 0 Dunes to 3 Tarsands.
    /// </summary>
    public static readonly string[] Biomes = ["Dunes", "Savannah", "Swamplands", "Tarsands"];

    /// <summary>
    /// What a biome has played.
    /// </summary>
    sealed class Memory
    {
        public readonly HashSet<string> Played = [];
        public string? LastSong, LastBed;
    }

    readonly Dictionary<string, Memory> _memory = Biomes.ToDictionary(b => b, _ => new Memory());
    Track? _playing;
    double _started;

    /// <summary>
    /// When the next track is due.
    /// </summary>
    public double Next { get; private set; } = double.PositiveInfinity;

    /// <summary>
    /// Starts with a quiet time.
    /// </summary>
    public void Start(double now) => Next = now + Quiet();

    /// <summary>
    /// The next track is not due before <paramref name="time"/>.
    /// </summary>
    public void NotBefore(double time) => Next = Math.Max(Next, time);

    /// <summary>
    /// The track to start now; null while one plays or it is quiet.
    /// </summary>
    public Track? Due(double now, bool day)
    {
        if (now < Next) return null;

        bool song = random.NextDouble() * 100 < settings.SongShare;
        var parts = new List<Part>();
        foreach (string biome in Biomes.OrderBy(_ => random.Next()))
        {
            double? like = parts.Count > 0 ? parts[0].Seconds : null;
            if ((song ? PickSong(biome, like) ?? PickMix(biome, day) : PickMix(biome, day) ?? PickSong(biome, like)) is { } part) parts.Add(part);
        }

        _playing = parts.Count > 0 ? new Track(parts) : null;
        _started = now;
        Next = now + (_playing?.Seconds ?? 0) + Quiet();
        return _playing;
    }

    /// <summary>
    /// Ends the playing track in every biome and starts a quiet time. Returns the title <paramref name="biome"/> heard, "the music" when its part was
    /// over or the biome is not known (a player who crossed a border may still hear another part), or null when nothing plays anywhere.
    /// </summary>
    public string? Skip(double now, string? biome)
    {
        if (_playing is not { } track || now >= _started + track.Seconds) return null;

        _playing = null;
        Next = now + FadeSeconds + Quiet();
        return track.Parts.FirstOrDefault(p => p.Biome == biome && now < _started + p.Seconds)?.Title ?? "the music";
    }

    double Quiet()
    {
        double min = settings.QuietMin * 60, max = Math.Max(min, settings.QuietMax * 60);
        return min + random.NextDouble() * (max - min);
    }

    /// <summary>
    /// A song for the biome that it has not played yet, about as long as <paramref name="like"/> if given; when all have been, every song but the
    /// last one is open again.
    /// </summary>
    Part? PickSong(string biome, double? like)
    {
        var open = songs.Where(s => s.Biomes.Contains(biome) && s.Seconds <= settings.LongestSong * 60).ToList();
        if (open.Count == 0) return null;

        var memory = _memory[biome];
        var fresh = open.Where(s => !memory.Played.Contains(s.Id)).ToList();
        if (fresh.Count == 0)
        {
            memory.Played.Clear();
            fresh = open.Count > 1 ? [.. open.Where(s => s.Id != memory.LastSong)] : open;
        }

        var song = Pick(like is { } seconds ? [.. fresh.OrderBy(s => Math.Abs(s.Seconds - seconds)).Take(Closest)] : fresh);
        memory.Played.Add(song.Id);
        memory.LastSong = song.Id;
        return new Part(biome, song.Title, [$"{song.Event}__{biome}"], song.Seconds);
    }

    /// <summary>
    /// The biome's bed for this time of day, never the last one again, with up to two layers over it.
    /// </summary>
    Part? PickMix(string biome, bool day)
    {
        var now = pieces.Where(p => p.Biome == biome && (p.Time == "any" || p.Time == (day ? "day" : "night"))).ToList();
        var beds = now.Where(p => p.Layer == "bed").ToList();
        if (beds.Count == 0) return null;

        var memory = _memory[biome];
        var mix = new List<MixPiece> { Pick(beds.Count > 1 ? [.. beds.Where(b => b.Event != memory.LastBed)] : beds) };
        memory.LastBed = mix[0].Event;
        foreach (string layer in (string[])["middle", "top"])
        {
            var over = now.Where(p => p.Layer == layer).ToList();
            if (over.Count > 0 && random.NextDouble() < LayerChance) mix.Add(Pick(over));
        }

        return new Part(biome, $"{biome} mix", [.. mix.Select(p => $"{p.Event}__{biome}")], mix.Max(p => p.Seconds));
    }

    T Pick<T>(IReadOnlyList<T> from) => from[random.Next(from.Count)];
}
