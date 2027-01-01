using System.Globalization;
using Meitou.Simulation;
using VehicleFramework.Display;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// The vehicles as a test reads them from a game's log (<see cref="VehicleStateLog"/>).
/// </summary>
public class StateLogTests
{
    [Fact]
    public void AServerAndAJoinedPlayersGameSayTheSameOfAVehicle()
    {
        using var sim = new SimWorld(server: new ServerScaling());
        var cart = sim.Spawn(TestVehicles.Cart, yaw: 1);
        var driver = sim.AddCharacter(20, 0, player: true);
        Assert.True(sim.Seat(cart, driver));
        sim.Hit(cart, 5);
        var server = new WorldSnapshot(sim.Tick, []) { Extras = Wires.Published(sim) };

        var here = VehicleStateLog.Lines(server).ToArray();
        var there = VehicleStateLog.Lines(Wires.Joined(sim)).ToArray();

        Assert.Equal($"vehicle-state tick {sim.Tick} role Server count 1", here[0]);
        Assert.Equal($"vehicle-state tick {sim.Tick} role Remote count 1", there[0]);
        var (a, b) = (here[1].Split(' '), there[1].Split(' '));
        Assert.Equal(["1", TestVehicles.Cart], a[6..8]);
        Assert.Equal(a[6..8], b[6..8]);
        foreach (var field in new[] { "at", "load", "health" }) Assert.Equal(After(a, field), After(b, field));
        Assert.Equal(After(a, "riders", 2), After(b, "riders", 2));
        Assert.Contains($"c:{driver.Slot}.{driver.Generation}", After(a, "riders", 2));
        var (turned, seen) = (Numbers(After(a, "rotation")[0]), Numbers(After(b, "rotation")[0]));
        for (int i = 0; i < 4; i++) Assert.Equal(turned[i], seen[i], 0.0021f);
    }

    static string[] After(string[] words, string field, int count = 1)
    {
        int at = Array.IndexOf(words, field);
        Assert.True(at >= 0, $"no {field}");
        return words[(at + 1)..(at + 1 + count)];
    }

    static float[] Numbers(string word) => [.. word.Split(',').Select(n => float.Parse(n, CultureInfo.InvariantCulture))];
}
