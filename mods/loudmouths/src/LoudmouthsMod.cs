using Meitou.Modding;

namespace Loudmouths;

/// <summary>
/// Enemies say their speech bubbles out loud. Sound only: nothing in the world, saved or sent.
/// </summary>
public sealed class LoudmouthsMod : IMod
{
    public void Initialize(ModContext context)
    {
        var settings = new Settings();
        context.AddSettings(settings);

        // Read when the first voice is wanted: never on a dedicated server, which has no ears.
        string path = Path.Combine(context.Folder, "voices.pak");
        var pack = new Lazy<Task<VoicePack>>(() => Task.Run(() =>
        {
            var p = new VoicePack(path);
            context.Log($"{p.Lines.Count()} lines, {p.Lines.Sum(l => l.Clips.Values.Sum(c => c.Length))} recordings");
            return p;
        }));
        Action<string>? trace = Environment.GetEnvironmentVariable("LOUDMOUTHS_TRACE") == "1" ? context.Log : null;
        var chorus = new Chorus(context.Streams, settings, pack, context.LogError, trace);
        context.AddFrame(chorus.Frame);
    }
}
