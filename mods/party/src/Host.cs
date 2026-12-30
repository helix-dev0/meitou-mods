using System.Numerics;
using System.Reflection;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace Party;

/// <summary>
/// The player interface's internal members the window uses, by name: looking at a character without selecting it, and the window's place. One that a
/// Meitou update renames turns off what needs it.
/// </summary>
static class Host
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly FieldInfo? FrameHost = typeof(ModFrame).GetField("_host", Any);
    static readonly FieldInfo? HostPlayer = FrameHost?.FieldType.GetField("Player", Any);
    /// <summary>CentreOn(id, follow): Meitou adds optional parameters after these two now and then (0.60.0: showFloor).</summary>
    static readonly MethodInfo? Centre = HostPlayer?.FieldType.GetMethods(Any).FirstOrDefault(m => m.Name == "CentreOn"
        && m.GetParameters() is [var id, var follow, .. var more] && id.ParameterType == typeof(CharacterId) && follow.ParameterType == typeof(bool)
        && more.All(p => p.HasDefaultValue));
    static object? s_player;

    /// <summary>Meitou's PlayerInterface, which is internal.</summary>
    public static Type? PlayerType => HostPlayer?.FieldType;

    /// <summary>Takes the player interface of this frame's game: joining another server makes a new one.</summary>
    public static void Capture(ModFrame frame)
    {
        s_player = FrameHost?.GetValue(frame) is { } host ? HostPlayer?.GetValue(host) : null;
        Snapshot = frame.Snapshot;
        Frame++;
    }

    /// <summary>Counts the interface's frames.</summary>
    public static long Frame { get; private set; }

    /// <summary>The player interface of this frame's game.</summary>
    public static object? Player => s_player;

    /// <summary>Whether everything the window needs was found.</summary>
    public static bool Complete => HostPlayer?.FieldType is { } type && type.GetProperty("Follow", Any) is not null
        && type.GetMethod("Inspect", Any, [typeof(CharacterId)]) is not null && Centre is not null;

    public static object? Get(object from, string name) =>
        from.GetType().GetProperty(name, Any) is { } p ? p.GetValue(from) : from.GetType().GetField(name, Any)?.GetValue(from);

    public static CharacterId? Following => s_player is { } p ? Get(p, "Follow") as CharacterId? : null;

    /// <summary>Shows the character in the HUD's character panel, as a click on another faction's does. False: send the command instead.</summary>
    public static bool Inspect(CharacterId id) => s_player is { } player && Inspect(player, id);

    public static bool Inspect(object player, CharacterId id)
    {
        if (player.GetType().GetMethod("Inspect", Any, [typeof(CharacterId)]) is not { } inspect) return false;
        inspect.Invoke(player, [id]);
        return true;
    }

    /// <summary>What a portrait's double click does with the camera (PlayerInterface.FocusMember), without its select.</summary>
    public static bool Follow(CharacterId id)
    {
        if (s_player is not { } p) return false;
        if (Get(p, "FlyTo") is Func<CharacterId, bool> fly && fly(id)) return true;
        if (Centre is null) return false;
        Centre.Invoke(p, [id, true, .. Centre.GetParameters().Skip(2).Select(more => more.DefaultValue)]);
        return true;
    }

    public static void StopFollowing()
    {
        if (s_player is { } p) p.GetType().GetProperty("Follow", Any)?.SetValue(p, null);
    }

    /// <summary>The snapshot the interface draws this frame.</summary>
    public static WorldSnapshot? Snapshot { get; private set; }

    static MyGuiScreenHost? Screens => s_player is { } p ? Get(p, "FaithfulScreens") as MyGuiScreenHost : null;

    /// <summary>Registers the window as a panel of the HUD, before Meitou's first opening registers it as an ordinary window.</summary>
    public static void RegisterPanel(string screen, Func<MyGuiLayout> layout)
    {
        if (Screens is { } screens && !screens.IsRegistered(screen)) screens.RegisterPanel(screen, layout());
    }

    /// <summary>How far the window is from its first place, in pixels; null when it cannot be read.</summary>
    public static Vector2? WindowOffset(string screen) => Screens is { } s && s.IsRegistered(screen) ? s.GetOffset(screen) : null;

    public static void PlaceWindow(string screen, Vector2 offset)
    {
        if (Screens is { } screens && screens.IsRegistered(screen)) screens.SetOffset(screen, offset);
    }
}
