using System.Numerics;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// The puller of a hand cart keeps its bar down: a stone under its front throws the empty cart up, and it went over backwards with them.
/// </summary>
public class BarHoldTests
{
    /// <summary>
    /// The cart's front thrown up, at <paramref name="turning"/> (radians a second), as a stone does: how far nose up it came (degrees), and
    /// how it stands 4 s later.
    /// </summary>
    static (float Reared, float After) Thrown(bool puller, float turning)
    {
        using var sim = new SimWorld(definitions: new Dictionary<string, VehicleDefinition> { [TestVehicles.HandCart] = TestVehicles.HandCartDefinition });
        var v = sim.Get(sim.Spawn(TestVehicles.HandCart));
        if (puller) Assert.True(sim.Seat(v.Id, sim.AddCharacter(30, 0, player: true)));
        sim.RunSeconds(1);
        sim.InTick(_ =>
        {
            var body = sim.Vehicles.Scene!.Simulation.Bodies[v.Body];
            body.Awake = true;
            body.Velocity.Angular = Vector3.Transform(new Vector3(-turning, 0, 0), v.Rotation);
        });

        float reared = 0;
        for (int i = 0; i < 120; i++)
        {
            sim.Run(1);
            var up = Vector3.Transform(Vector3.UnitY, v.Rotation);
            float nose = MathF.Atan2(v.Forward.Y, up.Y) * 180 / MathF.PI;
            reared = MathF.Max(reared, nose);
        }

        return (reared, MathF.Atan2(v.Forward.Y, Vector3.Transform(Vector3.UnitY, v.Rotation).Y) * 180 / MathF.PI);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void ItsPullerKeepsAThrownCartFromGoingOver(float turning)
    {
        var (reared, after) = Thrown(true, turning);
        Assert.True(reared < 45, $"{reared:0} degrees nose up");
        Assert.InRange(after, -5, 5);
    }

    // Nobody there to hold it: the same throw takes the empty cart further.
    [Fact]
    public void WithNobodyAtItsBarItGoesFurther() => Assert.True(Thrown(false, 5).Reared > Thrown(true, 5).Reared + 10);

    // Turning on the spot, its front comes onto a stone's edge between one step and the next. Sprung for a full load there, the empty cart was
    // thrown 27 to 47 degrees up, and over backwards with its puller.
    [Theory]
    [InlineData(0, 4)]
    [InlineData(0, 6)]
    [InlineData(10, 4)]
    [InlineData(10, 6)]
    public void AStonesEdgeUnderItsFrontDoesNotThrowTheEmptyCart(float degrees, float high)
    {
        float slope = MathF.Tan(degrees * MathF.PI / 180);
        using var sim = new SimWorld(definitions: new Dictionary<string, VehicleDefinition> { [TestVehicles.HandCart] = TestVehicles.HandCartDefinition },
            shape: (_, z) => slope * z);
        var v = sim.Get(sim.Spawn(TestVehicles.HandCart));
        Assert.True(sim.Seat(v.Id, sim.AddCharacter(30, 0, player: true)));
        sim.RunSeconds(1);

        float at = sim.Walk.GroundHeight(0, 8), stood = Nose(v), reared = stood;
        sim.Environment.Build(new Vector3(-2, at - 15, 5), new Vector3(2, at + high, 11));
        for (int i = 0; i < 120; i++)
        {
            sim.InTick(_ =>
            {
                var body = sim.Vehicles.Scene!.Simulation.Bodies[v.Body];
                body.Awake = true;
            });
            reared = MathF.Max(reared, Nose(v));
        }

        Assert.InRange(reared - stood, 2, 25);
    }

    /// <summary>
    /// How far nose up it stands (degrees).
    /// </summary>
    static float Nose(Vehicle v) => MathF.Atan2(v.Forward.Y, Vector3.Transform(Vector3.UnitY, v.Rotation).Y) * 180 / MathF.PI;
}
