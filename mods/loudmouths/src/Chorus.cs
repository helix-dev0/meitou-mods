using System.Numerics;
using Meitou.Modding;
using Meitou.Simulation;

namespace Loudmouths;

/// <summary>
/// Once a frame: starts a voice for each new speech bubble and keeps the playing ones at their speakers. Only listens to what is on screen, so it
/// changes nothing in the world.
/// </summary>
public sealed class Chorus(ModStreams streams, Settings settings, Lazy<Task<VoicePack>> pack, Action<string> error, Action<string>? trace = null)
{
    /// <summary>
    /// Where a voice falls silent, in units from the ears, and how it gets there. Loudest with the camera right in the fight (8 units; as
    /// close as it goes) and 3 dB less at an ordinary close view (30). From there to 251 it falls as the game's own voice bank does (VO_Bank, 2791811A),
    /// which its cries of pain follow; beyond, where that curve stays level, on down as the noise of a fight does.
    /// </summary>
    public const float Reach = 400;
    static readonly (float At, float Gain)[] Fade = [(0, 1), (8, 1), (30, 0.7f), (150, 0.245f), (251, 0.09f), (350, 0.032f), (400, 0)];

    /// <summary>
    /// How loud a voice is at 100 %: the recordings are 12 dB louder than a fight, this leaves the words just clear of the blows.
    /// </summary>
    const float Level = 0.45f;

    /// <summary>
    /// Voices at once; the fastest game speed they play at; how long a voice is cut off, in seconds.
    /// </summary>
    const int Most = 4;
    const double Fastest = 2.01;
    const float CutOff = 0.12f;
    /// <summary>
    /// Real seconds between two looks at whether a speaker is indoors.
    /// </summary>
    const double LookIndoors = 0.2;

    sealed class Voice
    {
        public required CharacterId Who;
        public required ModStream Playing;
        public required VoiceStream Stream;
        public required Vector3 At;
        public required bool WasDown;
        public float Distance;
    }

    sealed record Ready(CharacterId Who, string Text, float[] Samples);

    Dictionary<CharacterId, string> _shown = [], _before = [];
    readonly List<Voice> _voices = [];
    readonly Dictionary<CharacterId, Task<Ready?>> _loading = [];
    int _world = -1;
    double _look;
    bool _failed;

    public void Frame(ModFrame frame)
    {
        if (_failed) return;

        try
        {
            Update(frame);
        }
        catch (Exception e)
        {
            _failed = true;
            foreach (var v in _voices) streams.Stop(v.Playing, CutOff);
            _voices.Clear();
            error($"voices are off until the next start: {e}");
        }
    }

    void Update(ModFrame frame)
    {
        // A pack that can't be read ends here, in the log (Frame).
        if (pack is { IsValueCreated: true, Value.IsFaulted: true }) pack.Value.GetAwaiter().GetResult();
        var world = frame.Snapshot;
        bool fresh = frame.WorldNumber != _world;
        if (fresh)
        {
            _world = frame.WorldNumber;
            foreach (var v in _voices) streams.Stop(v.Playing, 0);
            _voices.Clear();
            _loading.Clear();
            _before.Clear();
        }

        bool on = settings.Enabled && settings.Volume > 0 && frame.Speed <= Fastest;
        (_shown, _before) = (_before, _shown);
        _shown.Clear();
        foreach (var bubble in world.Speech)
        {
            _shown[bubble.Speaker] = bubble.Text;

            // Not the bubbles already up when a save opens, nor the same one again.
            if (!on || fresh || _before.TryGetValue(bubble.Speaker, out string? last) && last == bubble.Text) continue;

            Load(world, bubble.Speaker, bubble.Text);
        }

        if (_loading.Count > 0) StartLoaded(world, frame, on);
        if (_voices.Count > 0) Keep(world, frame, on);
    }

    /// <summary>
    /// A new bubble: its clip is found and unpacked off this thread, if its speaker is near, no player's character and has a voice.
    /// </summary>
    void Load(WorldSnapshot world, CharacterId who, string text)
    {
        if (Find(world, who) is not { Appearance: { } look } c || c.IsPlayer || OfPlayers(world, c.Faction)) return;
        float away = streams.HeardDistanceSquared(c.Position);

        // (A game without sound hears everything infinitely far away; a test run of one still says which clip it would play.)
        if (away >= Reach * Reach && !(trace is not null && float.IsInfinity(away))) return;

        string[] voices = Casting.Voices(look);
        if (voices.Length == 0) return;

        _loading[who] = Task.Run(async () =>
        {
            var p = await pack.Value.ConfigureAwait(false);
            if (Casting.Pick(voices, who, p.Find(text), text) is not { } clip)
            {
                trace?.Invoke($"no recording: {look.Race.Name} {(look.Female ? "woman" : "man")} | {text}");
                return null;
            }

            trace?.Invoke($"{who} {look.Race.Name} | {text} | says: {clip.Text}");
            return (Ready?)new Ready(who, text, p.Decode(clip));
        });
    }

    void StartLoaded(WorldSnapshot world, ModFrame frame, bool on)
    {
        foreach (var (who, task) in _loading.ToArray())
        {
            if (!task.IsCompleted) continue;

            _loading.Remove(who);
            if (task.Result is not { } ready || !on || !_shown.TryGetValue(who, out string? now) || now != ready.Text) continue;
            if (Find(world, who) is not { } c) continue;

            // A new line cuts off the speaker's old one.
            if (_voices.Find(v => v.Who == who) is { } old) End(old);
            float distance = MathF.Sqrt(streams.HeardDistanceSquared(c.Position));
            if (_voices.Count >= Most)
            {
                var farthest = _voices.MaxBy(v => v.Distance)!;
                if (farthest.Distance <= distance) continue;

                End(farthest);
            }

            var stream = new VoiceStream(ready.Samples, Casting.Pitch(who));
            Shape(frame, stream, c.Position, distance, true);
            if (streams.Play(stream, VoicePack.Rate, c.Position, 0, Reach) is { } playing)
                _voices.Add(new Voice { Who = who, Playing = playing, Stream = stream, At = c.Position, WasDown = c.Down, Distance = distance });
        }
    }

    void Keep(WorldSnapshot world, ModFrame frame, bool on)
    {
        _look -= frame.Seconds;
        bool look = _look <= 0;
        if (look) _look = LookIndoors;
        for (int i = _voices.Count - 1; i >= 0; i--)
        {
            var v = _voices[i];
            var c = Find(world, v.Who);
            if (!on || !v.Playing.Alive || v.Stream.Finished || c is null || c.Down && !v.WasDown)
            {
                End(v);
                continue;
            }

            if (c.Position != v.At) streams.Move(v.Playing, v.At = c.Position);
            v.Distance = MathF.Sqrt(streams.HeardDistanceSquared(v.At));
            Shape(frame, v.Stream, v.At, v.Distance, look);
        }
    }

    void Shape(ModFrame frame, VoiceStream stream, Vector3 at, float distance, bool look)
    {
        // The engine fades a stream in a straight line to its reach: this makes that the game's curve.
        float line = 1 - distance / Reach;
        stream.Gain = line > 0.01f ? At(distance) / line * Level * settings.Volume / 100f : 0;
        stream.Speed = (float)frame.Speed;
        if (!look) return;

        bool speaker = frame.IsInteriorAt(at), ears = frame.IsInteriorAt(frame.CameraTarget);
        stream.Room = speaker ? 0.55f : 0;
        stream.Wall = speaker != ears ? 1 : 0;
    }

    /// <summary>
    /// The game's fade at a distance.
    /// </summary>
    public static float At(float distance)
    {
        for (int i = 1; i < Fade.Length; i++)
            if (distance < Fade[i].At)
                return float.Lerp(Fade[i - 1].Gain, Fade[i].Gain, (distance - Fade[i - 1].At) / (Fade[i].At - Fade[i - 1].At));
        return 0;
    }

    void End(Voice v)
    {
        streams.Stop(v.Playing, CutOff);
        _voices.Remove(v);
    }

    static bool OfPlayers(WorldSnapshot world, int faction)
    {
        foreach (var f in world.HumanFactions)
            if (f.Index == faction) return true;
        return false;
    }

    static CharacterSnapshot? Find(WorldSnapshot world, CharacterId who)
    {
        foreach (var c in world.Characters)
            if (c.Id == who) return c;
        return null;
    }
}
