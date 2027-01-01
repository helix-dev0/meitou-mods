using System.Numerics;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// A hand-drawn vehicle's way is planned for whoever has the bar, at a walker's crawl: laden, it is taken up the hill its puller can push it up
/// (planned at an engine's climbing speed, a laden cart was refused every slope over 3 degrees, and stopped on rolling ground).
/// </summary>
public class HandDrawnClimbTests
{
    const string Laden = "test-laden-cart";

    /// <summary>
    /// Level ground, then a hill of <paramref name="length"/> units from z 60, then level again.
    /// </summary>
    static Func<float, float, float> Hill(float degrees, float length) =>
        (x, z) => MathF.Tan(degrees * MathF.PI / 180) * Math.Clamp(z - 60, 0, length);

    /// <summary>
    /// The cart sent from the foot of a hill to level ground past its top, drawn by a puller of <paramref name="strength"/>: where it stands
    /// once the order has ended.
    /// </summary>
    static float Sent(float strength, float degrees, float length, float goal, float mass = 500, float pull = 5)
    {
        // The hand cart with a load's weight in its own.
        var cart = TestVehicles.HandCartDefinition with { Id = Laden, Mass = mass, Gearing = new Gearing { PullSpeed = pull } };
        using var sim = new SimWorld(definitions: new Dictionary<string, VehicleDefinition> { [Laden] = cart }, shape: Hill(degrees, length));
        var v = sim.Get(sim.Spawn(Laden));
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

        var spot = new Vector3(0, sim.Walk.GroundHeight(0, goal), goal);
        for (int k = 0; k < 3; k++)
        {
            sim.Send(tick => new MoveOrder([puller], spot) { Tick = tick });
            sim.Run(1);
        }

        sim.RunClick();
        for (int i = 0; i < 30 * 400 && v.Route.Goal is not null; i++) sim.Run(1);
        return v.Position.Z;
    }

    [Fact]
    public void ALadenCartIsTakenUpAHillItsPullerCanPushItUp() => Assert.InRange(Sent(40, 8, 400, 700), 680, 720);

    // A weak puller creeps up this one at some 5 units a second: not 500 units in the 90 s another vehicle is given for them.
    [Fact]
    public void ALongCreepUpIsNotGivenUpAsGettingNowhere() => Assert.InRange(Sent(10, 8, 900, 1200, mass: 600, pull: 4), 1180, 1220);
}
