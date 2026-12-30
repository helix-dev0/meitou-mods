using System.Text.Json;
using Meitou.Content;

namespace CaravanRadio;

/// <summary>
/// Reads the track lists (<c>caravan-radio.json</c>) of the enabled mods: our own with songs and mixes, and any track pack's songs.
/// </summary>
static class TrackLists
{
    const string File = "caravan-radio.json";
    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true, AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip,
    };

    sealed record List(Song[]? Songs, MixPiece[]? Mixes);

    public static (List<Song> Songs, List<MixPiece> Mixes) Read(string ownFolder, IReadOnlyList<ModInfo> enabled, Action<string> error)
    {
        var songs = new List<Song>();
        var mixes = new List<MixPiece>();
        var names = enabled.Select(m => m.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string own = Path.GetFullPath(ownFolder);
        var folders = enabled.Select(m => m.Folder).Select(Path.GetFullPath).Prepend(own).Distinct();
        foreach (string folder in folders)
        {
            string path = Path.Combine(folder, File);
            if (!System.IO.File.Exists(path)) continue;

            try
            {
                var list = JsonSerializer.Deserialize<List>(System.IO.File.ReadAllText(path), Json);
                foreach (var song in list?.Songs ?? [])
                {
                    if (song is not { Id.Length: > 0, Title.Length: > 0, Event.Length: > 0, Seconds: > 0 }) error($"{path}: a song without id, title, event or seconds is left out");
                    else if (song.Biomes is not { Length: > 0 }) error($"{path}: song {song.Id} has no biomes: made for Caravan Radio 0.1; left out");
                    else if (songs.Any(s => s.Id == song.Id)) error($"{path}: song id {song.Id} is taken; left out");
                    else if (song.Needs is not { Length: > 0 } needs || names.Contains(needs)) songs.Add(song);
                }

                if (folder == own) mixes.AddRange((list?.Mixes ?? []).Where(p => p is { Event.Length: > 0, Seconds: > 0 }));
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                error($"{path}: {e.Message}; left out");
            }
        }

        return (songs, mixes);
    }
}
