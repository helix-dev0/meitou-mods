using System.Numerics;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// A vehicle that stalls on a hill under its load says so to its player, once on an order; one that gets up, or is empty, says nothing.
/// </summary>
public class OverloadedHillTests
{
    const string Cart = "test-loaded-cart", TooHeavy = "Hand cart is too heavy for this hill.";

    /// <summary>
    /// A hand cart drawn by a puller of <paramref name="strength"/> is sent up 8 degrees, and <paramref name="load"/> kilograms are on it from
    /// the foot of the hill on (its way was planned before): what its player is told while the order lasts.
    /// </summary>
    static List<string> Told(float strength, float load)
    {
        var cart = TestVehicles.HandCartDefinition with { Id = Cart, Gearing = new Gearing { PullSpeed = 3.5f } };
        using var sim = new SimWorld(definitions: new Dictionary<string, VehicleDefinition> { [Cart] = cart },
            shape: (x, z) => MathF.Tan(8 * MathF.PI / 180) * Math.Clamp(z - 60, 0, 600));
        var v = sim.Get(sim.Spawn(Cart));
        var puller = sim.AddCharacter(30, 0, player: true);
        sim.InTick(world =>
        {
            Assert.True(world.Characters.TryResolveNext(puller, out int slot));
            var values = new float[StatsInfo.Count];
            values[(int)StatsEnumerated.Strength] = strength;
            world.Characters.Cold(slot)!.Stats = CharacterStats.FromValues(values);
        });
        Assert.True(sim.Seat(v.Id, puller));
        sim.RunSeconds(2);
        sim.World.TakeMessages();
        var spot = new Vector3(0, sim.Walk.GroundHeight(0, 700), 700);
        sim.Send(tick => new MoveOrder([puller], spot) { Tick = tick });
        sim.Run(1);
        sim.RunClick();
        var told = new List<string>();
        float furthest = 0;   // where it ends up is where it rolled back to
        for (int i = 0; i < 30 * 120 && v.Route.Goal is not null; i++)
        {
            if (v.Position.Z > 150) v.Load = load;
            sim.Run(1);
            furthest = MathF.Max(furthest, v.Position.Z);
            told.AddRange(sim.World.TakeMessages());
        }

        Assert.True(furthest > 150, $"it never came to the hill: {furthest}, {string.Join(" ", told)}");
        return told;
    }

    [Fact]
    public void ALoadThatHoldsItOnAHillIsSaidOnce() => Assert.Single(Told(1, 720), TooHeavy);

    [Theory]
    [InlineData(1, 0)]
    [InlineData(100, 100)]
    public void OneThatGetsUpSaysNothing(float strength, float load) => Assert.DoesNotContain(TooHeavy, Told(strength, load));
}
