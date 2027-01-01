using VehicleFramework.Vehicles;

namespace VehicleFramework.Display;

/// <summary>
/// With the environment variable VEHICLE_STATE_LOG set, the console's <c>vehicles</c> lines into the game's log once a second, from the shown
/// snapshot: how a test reads a server's vehicles, whose console it cannot give a mod's command, and a joined player's in the same words.
/// </summary>
sealed class VehicleStateLog
{
    const long EveryMs = 1000;

    static readonly bool s_on = Environment.GetEnvironmentVariable("VEHICLE_STATE_LOG") is { Length: > 0 };

    long _next;

    internal void Update(WorldSnapshot shown)
    {
        if (!s_on || Environment.TickCount64 < _next) return;

        _next = Environment.TickCount64 + EveryMs;
        foreach (var line in Lines(shown)) Console.WriteLine(line);
    }

    /// <summary>
    /// The count, then a line a vehicle, all with the snapshot's tick: a reader takes the last tick's.
    /// </summary>
    internal static IEnumerable<string> Lines(WorldSnapshot shown)
    {
        var vehicles = shown.Vehicles;
        string head = $"vehicle-state tick {shown.Tick} role {shown.VehicleRole}";
        yield return $"{head} count {vehicles.Count}";
        foreach (var v in vehicles) yield return $"{head} vehicle {VehicleConsole.Line(v)}";
    }
}
