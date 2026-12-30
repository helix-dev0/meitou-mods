using System.Globalization;
using Meitou.Simulation.Factions;

namespace Foreman.Core;

/// <summary>
/// Which squads are ticked, and the squad's outfit: a tag on the squad itself (<see cref="Squad.ModTags"/>), because squads get new ids at every load.
/// The game saves and hashes it.
/// </summary>
static class Ticks
{
    /// <summary>The outfit of a ticked squad; null when it is not ticked.</summary>
    public static int? Of(Squad squad, string mod) =>
        !squad.ModTags.TryGetValue(mod, out string? tag) ? null
            : int.TryParse(tag.Split(',')[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int outfit) ? outfit : Outfit.None;

    /// <summary>What Optimize keeps up for a ticked squad: the tag is "outfit" or "outfit,parts".</summary>
    public static AutoParts Auto(Squad squad, string mod) =>
        squad.ModTags.TryGetValue(mod, out string? tag) && tag.Split(',') is [_, var parts, ..]
        && byte.TryParse(parts, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte auto) ? (AutoParts)auto & (AutoParts.Work | AutoParts.Gear) : AutoParts.None;

    /// <summary>Null unticks it, and forgets what Optimize kept up.</summary>
    public static void Set(Squad squad, string mod, int? outfit)
    {
        if (outfit is { } id) Write(squad, mod, id, Auto(squad, mod));
        else squad.ModTags.Remove(mod);
    }

    /// <summary>Does nothing for a squad that is not ticked.</summary>
    public static void SetAuto(Squad squad, string mod, AutoParts auto)
    {
        if (Of(squad, mod) is { } outfit) Write(squad, mod, outfit, auto);
    }

    static void Write(Squad squad, string mod, int outfit, AutoParts auto) => squad.ModTags[mod] = auto == AutoParts.None
        ? outfit.ToString(CultureInfo.InvariantCulture) : string.Create(CultureInfo.InvariantCulture, $"{outfit},{(byte)auto}");

    /// <summary>Ticked and not run by the AI: one or the other per squad.</summary>
    public static bool Managed(Squad squad, string mod) => !squad.Autonomous && Of(squad, mod) is not null;
}
