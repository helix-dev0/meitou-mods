using Meitou.Game.Host.Input;
using Meitou.Modding;

namespace Wallwright;

/// <summary>What the player chose; kept between games.</summary>
sealed class WallSettings
{
    [Setting("Level walls", Hint = "Off: walls follow the ground, as in the game. Also a key and a button in build mode")]
    public bool Level { get; set; } = true;

    [Setting("Curved walls", Hint = "Click the start, click the end, bow the wall out with the mouse, click again")]
    public bool Curve { get; set; }

    [Setting("Join walls", Hint = "New walls snap to the ends of walls and gates nearby and to the sides of buildings, and ramps to any place along a wall")]
    public bool Join { get; set; } = true;
}

/// <summary>
/// Build mode lays walls level, along a curve and closed against their neighbours. It changes the pieces the wall tool proposes;
/// the game checks, queues, builds and saves them as its own.
/// </summary>
public sealed class WallwrightMod : IMod
{
    public void Initialize(ModContext context)
    {
        var settings = new WallSettings();
        var group = context.AddSettings(settings);
        try
        {
            Tool.Settings = settings;
            Tool.Keep = (key, value) => group.Settings.First(s => s.Key == key).Set(value);
            Tool.Install(context.Harmony);
        }
        catch (Exception e)
        {
            context.Harmony.UnpatchAll(context.Id);
            context.LogError($"off, walls are the game's own: {(e.InnerException ?? e).Message}");
            return;
        }

        context.AddKeyAction("level", "Build mode: level walls", _ => Tool.Toggle(nameof(WallSettings.Level)), Binding.Of(Key.G).With(KeyModifiers.Shift));
        context.AddKeyAction("curve", "Build mode: curved walls", _ => Tool.Toggle(nameof(WallSettings.Curve)), Binding.Of(Key.U).With(KeyModifiers.Shift));
        context.AddKeyAction("join", "Build mode: join walls", _ => Tool.Toggle(nameof(WallSettings.Join)), Binding.Of(Key.N).With(KeyModifiers.Shift));
        context.AddKeyAction("flip", "Build mode: hold the wall by its other end", _ => Tool.Toggle(Tool.Flip), Binding.Of(Key.K).With(KeyModifiers.Shift));
        try
        {
            Strip.Install(context);
        }
        catch (Exception e)
        {
            context.LogError($"no buttons in build mode, the keys still work: {e.Message}");
        }
        context.Log("wall tool ready");
    }
}
