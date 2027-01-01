using System.Numerics;
using VehicleFramework.Display;
using Xunit;

namespace VehicleFramework.Tests.Display;

/// <summary>
/// The turns that put a puller's hands on its cart's bar (<see cref="PullerArms.Reach"/>): an arm of an upper arm 3 long and a
/// forearm 3 long, hanging from a shoulder at (2, 14, 0) in a character's space (+X its left, +Y up, +Z ahead).
/// </summary>
public class PullerArmsTests
{
    static readonly Vector3 Shoulder = new(2, 14, 0), Elbow = new(2, 11, 0), Hand = new(2, 8, 0);
    static readonly Vector3 Behind = new(0.5f, 0, -1);

    /// <summary>
    /// Where the elbow and the hand are once the upper arm is turned about the shoulder and then the forearm about the elbow.
    /// </summary>
    static (Vector3 Elbow, Vector3 Hand) Turned(Vector3 elbow, Vector3 hand, Vector3 target)
    {
        var (upper, fore) = PullerArms.Reach(Shoulder, elbow, hand, target, Behind);
        var movedElbow = Shoulder + Vector3.Transform(elbow - Shoulder, upper);
        var carried = Shoulder + Vector3.Transform(hand - Shoulder, upper);
        return (movedElbow, movedElbow + Vector3.Transform(carried - movedElbow, fore));
    }

    static void Near(Vector3 expected, Vector3 actual) => Assert.True(Vector3.Distance(expected, actual) < 0.01f, $"{actual}, not {expected}");

    [Theory]
    [InlineData(2, 10, 2.2f)]
    [InlineData(2, 12, 5)]
    [InlineData(0, 11, 3)]
    [InlineData(2, 14, -4)]
    public void TheHandIsBroughtToATargetInReach(float x, float y, float z)
    {
        var (elbow, hand) = Turned(Elbow, Hand, new(x, y, z));
        Near(new(x, y, z), hand);
        Assert.InRange(Vector3.Distance(Shoulder, elbow), 2.99f, 3.01f);
        Assert.InRange(Vector3.Distance(elbow, hand), 2.99f, 3.01f);
    }

    [Theory]
    [InlineData(2, 9, 6)]
    [InlineData(2, 14, -30)]
    public void AnArmTooShortPointsStraightAtTheTarget(float x, float y, float z)
    {
        var (_, hand) = Turned(Elbow, Hand, new(x, y, z));
        var way = Vector3.Normalize(new Vector3(x, y, z) - Shoulder);
        Assert.InRange(Vector3.Distance(Shoulder, hand), 5.9f, 6.01f);
        Assert.True(Vector3.Dot(Vector3.Normalize(hand - Shoulder), way) > 0.999f, $"hand at {hand}");
    }

    [Fact]
    public void TheElbowBendsTheWayAsked()
    {
        var (elbow, _) = Turned(Elbow, Hand, new(2, 10, 2.2f));
        Assert.True(elbow.Z < 1, $"elbow ahead at {elbow}");
        Assert.True(elbow.X > 2, $"elbow inwards at {elbow}");
    }

    [Fact]
    public void AnArmAlreadySwungIsBroughtToTheSameHand()
    {
        var swung = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.1f);
        var bent = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.4f);
        var elbow = Shoulder + Vector3.Transform(Elbow - Shoulder, swung);
        var hand = elbow + Vector3.Transform(Hand - Elbow, bent);
        Near(new(2, 10, 2.2f), Turned(elbow, hand, new(2, 10, 2.2f)).Hand);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1.1f, 2.4f)]
    public void ABodyDrawnAheadIsBroughtBackToWhereItIs(float scale, float yaw)
    {
        // The engine draws a body this far below where it is; predicted, it is also drawn ahead and up a slope.
        const float lowered = 1.2f;
        var at = new Vector3(100, 5, 40);
        var drawn = at + new Vector3(-12, 3, 16);
        var world = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(drawn - new Vector3(0, lowered, 0));
        var moved = Vector3.Transform(PullerArms.Back(world, at, lowered), world);
        Near(at - new Vector3(0, lowered, 0), moved);
    }

    [Fact]
    public void ABodyFarFromWhereItIsIsLeftAlone() => Assert.Equal(Vector3.Zero, PullerArms.Back(Matrix4x4.Identity, new(0, 0, 80), 0));

    [Theory]
    [InlineData(0)]
    [InlineData(0.2f)]
    [InlineData(-0.2f)]
    public void TheWristStopsAPalmShortOfTheBarAsTheCartPitches(float pitch)
    {
        // A cart on a slope, its bar 10 over and 2.2 ahead of the feet of a puller who stands upright: nose down, the bar
        // goes on ahead of the body.
        var feet = new Vector3(40, 2, 70);
        var bar = feet + Vector3.Transform(new Vector3(0, 10, 2.2f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch));
        var world = Matrix4x4.CreateRotationY(0.7f) * Matrix4x4.CreateTranslation(feet);
        var shoulder = new Vector3(2, 14, 0);
        Assert.True(Matrix4x4.Invert(world, out var inverse));
        var there = Vector3.Transform(bar, inverse);

        var wrist = PullerArms.Wrist(world, bar, shoulder);

        // The hand lies on the bar from behind: the wrist a palm back and just over it, in line with the shoulder.
        Near(new(shoulder.X, there.Y + PullerArms.Over, there.Z - PullerArms.Palm), wrist);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.18f, 1.3f)]
    [InlineData(-0.18f, -2.6f)]
    public void ThePullerStandsAsFarBehindItsBarOnASlopeAsOnTheFlat(float pitch, float yaw)
    {
        Vector3 seat = new(0, -7, 16.4f), grip = new(0, 3, 18.6f), position = new(30, 50, 80);
        var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch);
        var simulated = new Vector3(1, 42, 2);

        var stand = PullerArms.Stand(seat, grip, position, rotation, simulated);

        var bar = position + Vector3.Transform(grip, rotation);
        var ahead = Vector3.Transform(new Vector3(0, 0, 2.2f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        Near((bar - ahead) with { Y = simulated.Y }, stand);
    }

    [Fact]
    public void ATargetStraightBackAlongTheArmIsStillReached() => Near(new(2, 18, 0), Turned(Elbow, Hand, new(2, 18, 0)).Hand);
}
