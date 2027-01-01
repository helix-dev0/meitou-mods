using Meitou.Simulation;

namespace VehicleFramework.Vehicles;

/// <summary>
/// Which animal goes in the shafts of an animal-drawn vehicle (<see cref="VehicleDefinition.Draught"/>), and whether it pulls now: its
/// draught seats (<see cref="VehicleDefinition.DraughtSeat"/>) take nobody else, and the drive's power is theirs alone.
/// </summary>
static class Draught
{
    /// <summary>
    /// Why <paramref name="cold"/> may not go in the shafts of <paramref name="d"/>, as the player is told (null: it may): a person, or an
    /// animal of a body the shafts were not made for, too wide or too narrow at its age.
    /// </summary>
    public static string? Refusal(VehicleDefinition d, CharacterCold cold)
    {
        var shafts = d.Draught!;
        string unfit = Texts.Tr("Only a garru or a bull goes in the shafts.");
        if (!VehicleRiders.Animal(cold)) return unfit;
        if (shafts.Bodies.Count == 0) return null;

        string path = cold.Appearance?.BodyMesh ?? "";
        if (!shafts.Bodies.TryGetValue(path[(path.LastIndexOfAny(['/', '\\']) + 1)..], out float width)) return unfit;

        width *= cold.Animal?.Scale(cold.ShownAge) ?? 1;
        return width > shafts.MostWidth ? Texts.Tr("{1} is too big for the shafts.", cold.Name)
            : width < shafts.LeastWidth ? Texts.Tr("{1} is too small for the shafts.", cold.Name)
            : null;
    }

    /// <summary>
    /// Whether <paramref name="cold"/> pulls from the shafts: an animal on its feet.
    /// </summary>
    public static bool Pulls(CharacterCold cold) => VehicleRiders.Animal(cold) && cold.Medical is not ({ Incapacitated: true } or { Crawling: true });
}
