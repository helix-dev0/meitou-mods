using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Concentus;

namespace Loudmouths;

/// <summary>
/// One recording: what it says and where its Opus packets are.
/// </summary>
public readonly record struct Clip(string Text, long Offset, int Bytes, int Samples);

/// <summary>
/// A dialogue line as the game's data has it: <paramref name="Pattern"/> matches it with any of its swap words (null: it has none), and the
/// recordings by voice.
/// </summary>
public sealed record Line(string Text, Regex? Pattern, IReadOnlyDictionary<string, Clip[]> Clips);

/// <summary>
/// The recordings (<c>voices.pak</c>, made by tools/voice_pack.py): "LMV1", the index's length, the index (JSON), then every clip's 20 ms Opus
/// packets, each after its length (u16). Safe to use from several threads.
/// </summary>
public sealed class VoicePack
{
    public const int Rate = 48000;
    const int Frame = 960;

    readonly string _path;
    readonly long _start;
    readonly Dictionary<string, Line> _plain = [];
    readonly List<Line> _swapped = [];

    public IEnumerable<Line> Lines => _plain.Values.Concat(_swapped);

    public VoicePack(string path)
    {
        _path = path;
        using var file = new BinaryReader(File.OpenRead(path));
        if (Encoding.ASCII.GetString(file.ReadBytes(4)) != "LMV1") throw new InvalidDataException($"{path} is not a voice pack");

        byte[] index = file.ReadBytes(file.ReadInt32());
        _start = 8 + index.Length;
        using var json = JsonDocument.Parse(index);
        foreach (var l in json.RootElement.EnumerateArray())
        {
            var clips = l.GetProperty("clips").EnumerateObject().ToDictionary(v => v.Name, v => v.Value.EnumerateArray()
                .Select(c => new Clip(c[0].GetString()!, c[1].GetInt64(), c[2].GetInt32(), c[3].GetInt32())).ToArray());
            string text = l.GetProperty("text").GetString()!;
            if (l.TryGetProperty("pattern", out var p))
                _swapped.Add(new Line(text, new Regex(p.GetString()!, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), clips));
            else
            {
                // "No!" and "NO!" read the same: one line with the recordings of both.
                if (_plain.TryGetValue(Normal(text), out var same))
                    foreach (var (voice, more) in same.Clips) clips[voice] = [.. more, .. clips.GetValueOrDefault(voice) ?? []];
                _plain[Normal(text)] = new Line(text, null, clips);
            }
        }
    }

    /// <summary>
    /// The lines a bubble can be, the most specific first (the pack lists them so); none: not recorded.
    /// </summary>
    public IEnumerable<Line> Find(string bubble)
    {
        string text = Normal(bubble);
        if (_plain.TryGetValue(text, out var line)) yield return line;
        foreach (var l in _swapped)
            if (l.Pattern!.IsMatch(text)) yield return l;
    }

    /// <summary>
    /// The recording of <paramref name="line"/> in <paramref name="voice"/> whose words are nearest the bubble's; null when that voice has none.
    /// </summary>
    public static Clip? Nearest(Line line, string voice, string bubble)
    {
        if (!line.Clips.TryGetValue(voice, out var clips) || clips.Length == 0) return null;

        var said = Words(bubble);
        return clips.MaxBy(c =>
        {
            var words = Words(c.Text);
            int shared = words.Count(said.Contains);
            return 2.0 * shared / Math.Max(1, words.Count + said.Count);
        });
    }

    static HashSet<string> Words(string s) => [.. Regex.Split(s.ToLowerInvariant(), "[^a-z']+").Where(w => w.Length > 0)];

    /// <summary>
    /// Lower case, single spaces.
    /// </summary>
    public static string Normal(string s) => Regex.Replace(s, @"\s+", " ").Trim().ToLowerInvariant();

    /// <summary>
    /// The clip's samples (mono, <see cref="Rate"/>).
    /// </summary>
    public float[] Decode(Clip clip)
    {
        byte[] data = new byte[clip.Bytes];
        using (var file = File.OpenRead(_path))
        {
            file.Position = _start + clip.Offset;
            file.ReadExactly(data);
        }

        const int preSkip = 312;
        var decoder = OpusCodecFactory.CreateDecoder(Rate, 1);
        float[] all = new float[clip.Samples + preSkip + Frame * 6];
        int at = 0, made = 0;
        while (at + 2 <= data.Length && made + Frame * 6 <= all.Length)
        {
            int size = data[at] | data[at + 1] << 8;
            made += decoder.Decode(data.AsSpan(at + 2, size), all.AsSpan(made), Frame * 6, false);
            at += 2 + size;
        }

        return all.AsSpan(preSkip, Math.Clamp(made - preSkip, 0, clip.Samples)).ToArray();
    }
}
