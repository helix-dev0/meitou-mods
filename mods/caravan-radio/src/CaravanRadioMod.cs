using Meitou.Content;
using Meitou.Modding;
using Meitou.Simulation;

namespace CaravanRadio;

/// <summary>
/// One soundtrack for everyone on the server. The sound bank mutes the game's own music and holds an event per track; this
/// code posts them on the server, and Meitou sends a posted sound to every player.
/// </summary>
public sealed class CaravanRadioMod : IMod
{
    const string Own = "CaravanRadio", Expanded = "Vanilla Style Music Expanded", Rotation = "Vanilla Style Music Expanded - Meitou Rotation";

    public void Initialize(ModContext context)
    {
        var settings = new RadioSettings();
        context.AddSettings(settings);

        var enabled = GameInstall.Locate() is { } install ? ReKenshiFile.EnabledMods(install) : [];
        CheckOrder(context, [.. enabled.Select(m => m.Name)]);
        var (songs, mixes) = TrackLists.Read(context.Folder, enabled, context.LogError);
        if (songs.Count + mixes.Count == 0)
        {
            context.LogError("no tracks: the radio stays silent");
            return;
        }

        context.Log($"{songs.Count} songs and {mixes.Count} mix pieces");
        var radio = new Radio(new Schedule(songs, mixes, settings, new Random()), context.Log, context.LogError);
        context.AddSystem("radio", _ => new RadioSystem(radio), SystemAnchor.End);
        SkipCommand.Install(context, radio);
    }

    /// <summary>
    /// The first bank to load an event keeps it, so ours must load before Expanded's; Rotation plays Expanded's songs on each player's own.
    /// </summary>
    static void CheckOrder(ModContext context, List<string> enabled)
    {
        int own = enabled.IndexOf(Own), expanded = enabled.IndexOf(Expanded);
        if (expanded >= 0 && own > expanded) context.LogError($"must be above '{Expanded}' in the load order: its music will play over the radio");
        if (enabled.Contains(Rotation)) context.LogError($"turn '{Rotation}' off: it plays its own music on each player's game");
    }
}
