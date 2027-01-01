using Meitou.Modding;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Display;

/// <summary>
/// The switch over the vehicles' developer tools: the test keys, the spawn, the recover by command, the cheats, the window with all of these and
/// the vehicle command's tests. It is the player's setting (<see cref="PlayerSettings.DeveloperTools"/>), which the console's vehicle-debug sets as
/// the Mods page does, so it is kept from one start to the next. In a joined player's game they are off whatever it says: a server takes
/// none of them.
/// </summary>
static class VehicleDebug
{
    internal static bool On { get; set; } = true;

    /// <summary>
    /// Whether the last frame shown was of a server's world that this game joined (<see cref="VehicleRole.Remote"/>).
    /// </summary>
    internal static bool Joined { get; set; }

    /// <summary>
    /// Whether the test tools work here now.
    /// </summary>
    internal static bool Usable => On && !Joined;

    /// <summary>
    /// Why they don't, when they are not <see cref="Usable"/>.
    /// </summary>
    internal static string Refusal => On ? "vehicle tools don't work on a server you joined" : "vehicle-debug is off";

    /// <summary>
    /// Whether a test tool may run; a command's refusal when not.
    /// </summary>
    internal static bool Allowed() => Usable ? true : throw new ArgumentException(Refusal);

    /// <summary>
    /// The console's vehicle-debug: on, off, or what it is; <paramref name="setting"/> is <see cref="PlayerSettings.DeveloperTools"/> as registered.
    /// </summary>
    internal static string Set(string word, ModSetting setting)
    {
        if (word.Length > 0)
        {
            setting.Set(word switch
            {
                "on" => true,
                "off" => false,
                _ => throw new ArgumentException("usage: vehicle-debug [on|off]"),
            });
        }

        return "vehicle-debug " + (On ? "on" : "off");
    }
}
