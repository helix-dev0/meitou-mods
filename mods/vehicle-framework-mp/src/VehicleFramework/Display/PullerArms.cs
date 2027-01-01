using System.Collections.Concurrent;
using System.Numerics;
using Meitou.Modding;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Display;

/// <summary>
/// Draws a walking rider holding the bar of what it pulls (<see cref="SeatDefinition.Grip"/>). The gait swings the arms and a
/// mod's clip is not played on the move, so the two bones of each arm are turned after the animation. A joined client also draws
/// its own character's walk ahead of the server for a moment (the engine's walk prediction, up to 2.5 m), but not the cart: the
/// puller's body is drawn by the bar of the cart as drawn instead (<see cref="Stand"/>). Display only.
/// </summary>
sealed class PullerArms : IPoseModifier
{
    /// <summary>
    /// A puller between the two snapshots, all in the world: where the simulation has it, where it is drawn standing
    /// (<see cref="Stand"/>), and the middle of the bar it holds.
    /// </summary>
    readonly record struct Bar(Vector3 At, Vector3 Stand, Vector3 Grip);

    /// <summary>
    /// The furthest a puller's body is moved back (world units): over the engine's longest lead, 25.
    /// </summary>
    const float MaxBack = 30;

    /// <summary>
    /// A body drawn no further than this along the ground from where it is is not drawn ahead.
    /// </summary>
    const float NotAhead = 0.2f;

    /// <summary>
    /// How far below its position each puller is drawn (the engine lowers a body by its shape and does not say by how much), seen
    /// while it is not ahead: a lead up or down a slope is taken back by it. Written by the posing workers.
    /// </summary>
    readonly ConcurrentDictionary<CharacterId, float> _lowered = new();

    /// <summary>
    /// The pullers of the last frame: replaced whole by the host thread, read by the workers that pose.
    /// </summary>
    volatile Dictionary<CharacterId, Bar> _bars = [];

    /// <summary>
    /// The arm bones of each side and where its elbow points: back, and only a little out (more looks like hands on hips when the
    /// bar is close to the body).
    /// </summary>
    static readonly (string Upper, string Fore, string Hand, Vector3 Bend)[] Arms =
    [
        ("Bip01 L UpperArm", "Bip01 L Forearm", "Bip01 L Hand", new(0.15f, 0, -1)),
        ("Bip01 R UpperArm", "Bip01 R Forearm", "Bip01 R Hand", new(-0.15f, 0, -1)),
    ];

    /// <summary>
    /// How far the hand reaches past the wrist to where it closes on the bar, in a character's own units.
    /// </summary>
    internal const float Palm = 0.8f;

    /// <summary>
    /// How far over the bar's middle a wrist is held, in a character's own units.
    /// </summary>
    internal const float Over = 0.2f;

    /// <summary>
    /// The share of an arm's length it reaches to: never locked quite straight.
    /// </summary>
    const float FullReach = 0.999f;

    /// <summary>
    /// Once a frame, before the characters are posed: who holds a bar now.
    /// </summary>
    internal void Update(WorldSnapshot now, WorldSnapshot previous, float alpha)
    {
        Dictionary<CharacterId, Bar> bars = [];
        foreach (var v in now.Vehicles)
        {
            var seats = v.Definition.Seats;
            for (int s = 0; s < v.Riders.Length && !v.Destroyed; s++)
            {
                var id = v.Riders[s];
                if (id.IsNone || seats[s] is not { Walks: true, Grip: { } grip } seat) continue;
                if (now.Characters.FirstOrDefault(c => c.Id == id) is not { } puller) continue;

                var at = previous.Characters.FirstOrDefault(c => c.Id == id) is { } was ? Vector3.Lerp(was.Position, puller.Position, alpha) : puller.Position;
                var before = previous.Vehicles.FirstOrDefault(p => p.Id == v.Id) ?? v;
                var position = Vector3.Lerp(before.Position, v.Position, alpha);
                var rotation = Quaternion.Slerp(before.Rotation, v.Rotation, alpha);
                bars[id] = new(at, Stand(seat.Position, grip, position, rotation, at), position + Vector3.Transform(grip, rotation));
            }
        }

        _bars = bars;
    }

    public bool NeedsRepose(long characterKey, CharacterId? character) => character is { } id && _bars.ContainsKey(id);

    public void AdjustPose(in PoseModifierContext context, PosedSkeleton pose)
    {
        if (context.Character is not { } id || !_bars.TryGetValue(id, out var bar)) return;
        if (context.IsRagdoll || context.IsPortrait) return;

        var drawn = context.World.Translation;
        if (Vector2.Distance(new(drawn.X, drawn.Z), new(bar.At.X, bar.At.Z)) <= NotAhead) _lowered[id] = bar.At.Y - drawn.Y;
        if (pose.Bone("Bip01") is { } root)
            pose.Move(root, Back(context.World, bar.Stand, _lowered.TryGetValue(id, out float lowered) ? lowered : bar.At.Y - drawn.Y));
        if (context.WeaponDrawn) return;

        foreach (var (upper, fore, hand, bend) in Arms)
        {
            if (pose.Bone(upper) is not { } shoulder || pose.Bone(fore) is not { } elbow || pose.Bone(hand) is not { } wrist) continue;

            var at = pose.Position(shoulder);
            var (turn, bent) = Reach(at, pose.Position(elbow), pose.Position(wrist), Wrist(context.World, bar.Grip, at), bend);
            pose.Turn(shoulder, turn);
            pose.Turn(elbow, bent);
        }
    }

    /// <summary>
    /// Where a puller is drawn standing: as far behind its bar, over the ground, as <paramref name="grip"/> is ahead of
    /// <paramref name="seat"/> on a level cart, at the height the simulation has it (<paramref name="simulated"/>). The puller stands
    /// upright while the cart pitches about its wheels, so at its seat a slope would put the bar in its belly or out of reach.
    /// </summary>
    internal static Vector3 Stand(Vector3 seat, Vector3 grip, Vector3 position, Quaternion rotation, Vector3 simulated)
    {
        var forward = Vector3.Transform(Vector3.UnitZ, rotation);
        var level = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(forward.X, forward.Z));
        return (position + Vector3.Transform(grip, rotation) - Vector3.Transform(grip - seat, level)) with { Y = simulated.Y };
    }

    /// <summary>
    /// Where the wrist of the arm at <paramref name="shoulder"/> (in the character's space, drawn by <paramref name="world"/>) goes
    /// to hold the bar through <paramref name="grip"/> (in the world): in line with that shoulder, a <see cref="Palm"/> behind the
    /// bar and just <see cref="Over"/> it, so that the hand lies on it.
    /// </summary>
    internal static Vector3 Wrist(Matrix4x4 world, Vector3 grip, Vector3 shoulder)
    {
        if (!Matrix4x4.Invert(world, out var inverse)) return shoulder;

        var there = Vector3.Transform(grip, inverse);
        return new(shoulder.X, there.Y + Over, there.Z - Palm);
    }

    /// <summary>
    /// The turns that bring an arm's hand to <paramref name="target"/>, or point it straight at a target beyond its length:
    /// <c>Upper</c> about the shoulder, then <c>Fore</c> about the elbow where that put it. The elbow points towards
    /// <paramref name="bend"/>. All in one space.
    /// </summary>
    internal static (Quaternion Upper, Quaternion Fore) Reach(Vector3 shoulder, Vector3 elbow, Vector3 hand, Vector3 target, Vector3 bend)
    {
        float upper = Vector3.Distance(shoulder, elbow), fore = Vector3.Distance(elbow, hand);
        var to = target - shoulder;
        if (upper <= 0 || fore <= 0 || to.LengthSquared() <= 0) return (Quaternion.Identity, Quaternion.Identity);

        var way = Vector3.Normalize(to);
        float distance = Math.Clamp(to.Length(), MathF.Abs(upper - fore), (upper + fore) * FullReach);
        float cos = Math.Clamp((upper * upper + distance * distance - fore * fore) / (2 * upper * distance), -1, 1);
        var side = bend - way * Vector3.Dot(bend, way);
        side = side.LengthSquared() > 0 ? Vector3.Normalize(side) : Vector3.Zero;
        var joint = shoulder + upper * (cos * way + MathF.Sqrt(1 - cos * cos) * side);

        var turn = Between(elbow - shoulder, joint - shoulder);
        var carried = shoulder + Vector3.Transform(hand - shoulder, turn);
        return (turn, Between(carried - joint, shoulder + distance * way - joint));
    }

    /// <summary>
    /// How far, in the character's space, a body drawn by <paramref name="world"/>, <paramref name="lowered"/> below its position,
    /// is to be moved to stand at <paramref name="at"/>. Nothing beyond <see cref="MaxBack"/>: that is no walk's lead.
    /// </summary>
    internal static Vector3 Back(Matrix4x4 world, Vector3 at, float lowered)
    {
        var off = at - new Vector3(0, lowered, 0) - world.Translation;
        return off.LengthSquared() <= MaxBack * MaxBack && Matrix4x4.Invert(world, out var inverse)
            ? Vector3.TransformNormal(off, inverse)
            : Vector3.Zero;
    }

    /// <summary>
    /// The shortest turn from one direction to another.
    /// </summary>
    static Quaternion Between(Vector3 from, Vector3 to)
    {
        from = Vector3.Normalize(from);
        to = Vector3.Normalize(to);
        float dot = Vector3.Dot(from, to);
        if (dot > -0.9999f) return Quaternion.Normalize(new(Vector3.Cross(from, to), 1 + dot));

        // Opposite: half a turn about any axis across it.
        var across = Vector3.Cross(MathF.Abs(from.X) < 0.9f ? Vector3.UnitX : Vector3.UnitY, from);
        return Quaternion.CreateFromAxisAngle(Vector3.Normalize(across), MathF.PI);
    }
}
