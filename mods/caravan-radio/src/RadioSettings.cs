using Meitou.Modding;

namespace CaravanRadio;

/// <summary>
/// The server's settings; read by the radio when it next needs them, on its own thread.
/// </summary>
public sealed class RadioSettings
{
    [Setting("Shortest quiet time (minutes)", Hint = "Silence after a track, at least this long.", Min = 0, Max = 60, Step = 0.5, Server = true)]
    public float QuietMin { get; set; } = 4;

    [Setting("Longest quiet time (minutes)", Hint = "Silence after a track, at most this long.", Min = 0, Max = 60, Step = 0.5, Server = true)]
    public float QuietMax { get; set; } = 7;

    [Setting("Songs (%)", Hint = "How many of the tracks are whole songs; the rest are Kenshi's biome mixes.", Min = 0, Max = 100, Step = 5, Server = true)]
    public int SongShare { get; set; } = 50;

    [Setting("Longest song (minutes)", Hint = "Longer songs are never picked. Someone who joins during a song waits for the next track.",
        Min = 1, Max = 30, Step = 0.5, Server = true)]
    public float LongestSong { get; set; } = 8;
}
