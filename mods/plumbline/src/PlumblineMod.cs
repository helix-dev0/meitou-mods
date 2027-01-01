using Meitou.Game.Host.Input;
using Meitou.Modding;

namespace Plumbline;

/// <summary>The one choice; kept between games.</summary>
sealed class PlumblineSettings
{
    [Setting("Flat placing", Hint = "New and moved pieces sit flat on the ground or floor, and Shift+scroll turns them. Off: build mode as in the game")]
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Build mode puts pieces down and moves them flat on the ground or floor without height and tilt fiddling. It changes where
/// the ghost and the gizmo put a piece; the game checks, queues, builds and saves it as its own.
/// </summary>
public sealed class PlumblineMod : IMod
{
    public void Initialize(ModContext context)
    {
        var settings = new PlumblineSettings();
        context.AddSettings(settings);
        Mod.Settings = settings;
        Mod.Context = context;
        try
        {
            var patched = Patches.Install(context.Harmony);
            context.Log($"patched {patched}");
        }
        catch (Exception e)
        {
            context.Harmony.UnpatchAll(context.Id);
            context.LogError($"off, build mode is the game's own: {(e.InnerException ?? e).Message}");
            return;
        }

        Mod.Key = context.AddKeyAction("flush", "Build mode: level or flush", _ => Patches.Guard("the level key", Switch.Toggle),
            Binding.Of(Key.L).With(KeyModifiers.Shift));
        context.AddConsoleCommand("glizzmo-classes", "glizzmo-classes [name]",
            "Every buildable piece with how Glizzmo stands it: level, flush, or the game's own rule", c => Classes.List(c.Arguments));
    }
}

/// <summary>What the patches share. All of it runs on the thread that draws and reads input; none of it is simulation state.</summary>
static class Mod
{
    public static ModContext Context = null!;
    public static PlumblineSettings Settings = null!;
    public static ModKeyAction? Key;
    /// <summary>Set by the first fault: the game's own behaviour from then on.</summary>
    public static bool Broken;

    public static bool On => !Broken && Settings.Enabled;
}
