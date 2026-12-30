using Meitou.Modding;
using Meitou.Simulation;

namespace Latchkey;

/// <summary>What the server's owner can change (Settings, Mods in a game of one's own; a server keeps them in its settings file).</summary>
public sealed class LatchkeySettings
{
    [Setting("Your people work your gates", Hint = "Off: gates behave as in the plain game")]
    public bool Enabled { get; set; } = true;

    [Setting("Raid distance (m)", Hint = "A gate stays shut while an enemy is this near to it", Min = 10, Max = 200, Step = 5)]
    public int RaidMetres { get; set; } = 50;

    [Setting("Closing delay (s)", Hint = "How long a gate waits after the last of your people is through", Min = 0, Max = 30, Step = 1)]
    public int ClearSeconds { get; set; } = 3;
}

/// <summary>A clan's characters unlock, open, pass, shut and lock their clan's own gates. Runs on the server only.</summary>
public sealed class LatchkeyMod : IMod
{
    public void Initialize(ModContext context)
    {
        DoorWay.Find();
        var settings = new LatchkeySettings();
        context.AddSettings(settings);
        // Before the movement: a walk is seen before its path is asked for, as a player's order is gone once a path has failed.
        // The end: the last word before the world looks whether an order is done (GateSystem.HoldOrders).
        GateSystem? gates = null;
        context.AddSystem("gates", build => gates = new GateSystem(build.Data, settings), SystemAnchor.Before(StandardParts.Movement));
        context.AddSystem("orders", _ => new OrderHold(gates!), SystemAnchor.End);
        context.Log("gate system ready");
    }
}
