using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Locks;

namespace Latchkey;

/// <summary>
/// <c>LockSystem.DropDoorWay</c>, which ends a walker's way through its door, in the form this Meitou has: 0.54.0 added the character's hot row to it
/// (Locks/LockSystem.Bash.cs). The one engine member looked up by name, so that one build runs on both.
/// </summary>
static class DoorWay
{
    delegate void DropOf054(ref CharacterHot n, CharacterCold c);

    static Action<CharacterCold>? s_drop053;
    static DropOf054? s_drop054;

    /// <summary>Looks it up. Throws when Meitou has neither form, so the mod is not loaded, instead of stopping in play.</summary>
    public static void Find()
    {
        s_drop054 = Form(typeof(CharacterHot).MakeByRefType(), typeof(CharacterCold))?.CreateDelegate<DropOf054>();
        s_drop053 = s_drop054 is null ? Form(typeof(CharacterCold))?.CreateDelegate<Action<CharacterCold>>() : null;
        if (s_drop054 is null && s_drop053 is null) throw new MissingMethodException(nameof(LockSystem), "DropDoorWay");
    }

    static MethodInfo? Form(params Type[] parameters) =>
        typeof(LockSystem).GetMethod("DropDoorWay", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, parameters);

    public static void Drop(ref CharacterHot n, CharacterCold c)
    {
        if (s_drop054 is { } drop) drop(ref n, c);
        else s_drop053!(c);
    }
}
