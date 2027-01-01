using Meitou.Modding;
using Meitou.Simulation;
using VehicleFramework;

namespace BeepsGarage;

/// <summary>What a server sets about the vehicles out in the world; every player on it sees its values.</summary>
sealed class WorldSettings
{
    [Setting("Bandits can steal vehicles", Server = true,
        Hint = "In multiplayer bandits nearby may take a vehicle nobody looks after, and strip it at their lair")]
    public bool BanditsSteal { get; set; } = true;

    [Setting("Days until a key part is back", Min = 0, Max = 180, Step = 1, Server = true,
        Hint = "An Ancient engine or hover unit taken out of its ruin is there again after this many game days")]
    public float KeyPartDays { get; set; } = 60;

    [Setting("Hours between rumours of a stolen vehicle", Min = 0, Max = 240, Step = 1, Server = true,
        Hint = "Game hours, counted while a player of the owners is connected. 0: no rumours")]
    public float RumourHours { get; set; } = 24;

    [Setting("Hours a garage takes to repair a vehicle", Min = 0, Max = 240, Step = 1, Server = true,
        Hint = "Game hours from nearly wrecked to whole, while it stands in or beside your clan's Garage. 0: garages repair nothing")]
    public float GarageRepairHours { get; set; } = 24;
}

/// <summary>The vehicles out in the world: garages that mend them, key parts in ruins, the marks of stolen ones, bandits who steal them.</summary>
static class VehicleWorld
{
    public static void Register(ModContext context, VehicleFrameworkMod framework)
    {
        var settings = new WorldSettings();
        context.AddSettings(settings);
        context.AddSystem("key-parts", _ => new KeyPartSystem(context, settings), SystemAnchor.End);
        context.AddSystem("recovery", _ => new RecoverySystem(context, settings), SystemAnchor.End);
        context.AddSystem("bandits", _ => new BanditSystem(context, settings), SystemAnchor.End);
        context.AddSystem("garage-care", _ => new GarageCare(context, settings), SystemAnchor.End);
        context.AddSystem("sold-parts", _ => new SoldPartSystem(context), SystemAnchor.End);
        context.RegisterSnapshotExtra("recovery", new RecoveryViewCodec());
        framework.AddListener(new WorldListener());
        var definitions = framework.Definitions;
        context.AddUi(new RecoveryPins(
            id => definitions.TryGetValue(id, out var d) ? d.Text(d.Name) : id,
            english => context.Tr(english),
            (english, value) => context.Tr(english, value)));
    }
}
