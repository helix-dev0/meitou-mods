using System.Numerics;

namespace VehicleFramework.Vehicles;

/// <summary>
/// The forces of a hovering vehicle (<see cref="VehicleDefinition.Hover"/>), one physics step at a time. Its wheels are lift pads: each is swept,
/// sprung and damped as a wheel is, so it meets bumps and other vehicles as one does, and pushes along the body's up. In place of tyres, all at the
/// centre of mass and only while a pad is over something: a thrust along the ground, a hold against sliding sideways, the turn the steering asks
/// for and the brake. Four wheels and not rays or a body of its own, so that spawning, saving, the network, plans, tipping and steering stay a
/// wheeled vehicle's. Pads alone only push back what is under them: a fast one also looks at the terrain ahead (<c>Cushion</c>). Tried: without
/// it the Beep's Garage speeder at 100 to 130 km/h struck rises with its body and flew off crests into a wreck on open dirt; a speed limit from
/// the ground was not needed with it.
/// </summary>
internal static partial class VehicleDynamics
{
    /// <summary>
    /// The share of its weight the cushion drags against the way along it.
    /// </summary>
    const float CushionDrag = 0.01f;
    /// <summary>
    /// The least lift (of 1) that thrusts or rights the body.
    /// </summary>
    const float ThrustFrom = 0.5f;
    /// <summary>
    /// How hard a hovering body in the air is turned upright (per second squared, by the sine of its tilt) and its tumble damped (per second).
    /// </summary>
    const float Righting = 12, RightingDamp = 5;

    /// <summary>
    /// The lift <paramref name="v"/>'s pads head for now (0 or 1): on while its engine runs.
    /// </summary>
    public static float LiftWanted(Vehicle v) => v.EngineRuns && !v.Destroyed ? 1 : 0;

    /// <summary>
    /// One step of <paramref name="dt"/> seconds of a moving hovering vehicle, <paramref name="power"/> its engine's in watts.
    /// </summary>
    public static void StepHover(Vehicle v, VehiclePhysics physics, Surfaces ground, DriveInput input, float power, float dt,
        Func<float, float, float> terrain)
    {
        var definition = v.Definition;
        var hover = definition.Hover!;
        var body = physics.Simulation.Bodies[v.Body];
        var frame = new Frame(definition, body.Pose, body.Velocity);

        float wanted = LiftWanted(v), fade = dt / hover.FadeSeconds;
        v.HoverLift += Math.Clamp(wanted - v.HoverLift, -fade, fade);
        float lift = v.HoverLift;

        v.Under = 0;
        if (v.Destroyed)
        {
            for (int i = 0; i < v.Wheels.Length; i++)
                (v.Wheels[i].Compression, v.Wheels[i].Grounded, v.Wheels[i].Spinning, v.Wheels[i].SpinRate, v.Wheels[i].Forces) = (0, false, false, 0, default);
            body.ApplyImpulse(AirAndWater(definition, v.Mass, frame.Velocity.Linear, frame.Origin) * dt, Vector3.Zero);
            return;
        }

        float speed = Vector3.Dot(frame.Velocity.Linear, frame.Forward), turning = Vector3.Dot(frame.Velocity.Angular, frame.Up);
        // Into the turn: the pads of the inner side hold the body lower. +x is the vehicle's left, and a positive turn goes that way.
        float lean = Math.Clamp(hover.LeanShare * turning * speed / VehiclePhysics.Gravity, -hover.MaxLean, hover.MaxLean);
        float slope = MathF.Tan(lean);

        float shares = 0;
        foreach (var wheel in definition.Wheels) shares += wheel.Share;

        var normals = Vector3.Zero;
        float steer = 0, pushed = 0;
        int touches = 0, steering = 0;
        for (int i = 0; i < v.Wheels.Length; i++)
        {
            var wheel = definition.Wheels[i];
            ref var state = ref v.Wheels[i];
            Steer(ref state, wheel, definition.MaxSteer, (-definition.MaxSteer, definition.MaxSteer), input.Steer, 0, dt);
            if (wheel.Steers) (steer, steering) = (steer + state.Steer, steering + 1);

            float sink = (1 - lift) * hover.Sink + wheel.Mount.X * slope;
            if (Contact(physics, ground, frame, v, wheel, ref state, wheel.Share / shares, dt, sink) is not { } contact) continue;

            var push = frame.Up * contact.Load * dt;
            pushed += contact.Load * frame.Up.Y;
            body.ApplyImpulse(push, contact.Point - frame.Pose.Position);
            PushBack(physics, contact, push);
            (state.Ground, state.Spinning, state.SpinRate, state.Forces) = (contact.Ground, false, 0, default);
            (normals, touches) = (normals + contact.Normal, touches + 1);
            if (contact.Under is { } under) v.Under = physics.OwnerOf(under);
        }

        if (lift >= ThrustFrom && Cushion(definition, frame, terrain, pushed / v.Mass) is var extra && extra != 0)
            body.ApplyImpulse(new Vector3(0, v.Mass * extra * lift * dt, 0), Vector3.Zero);

        float watts = power * UnitsPerWatt, thrust = 0;
        // Nose straight down on it, or between two faces that cancel out, it has no way along the ground: a direction of zero length is no number.
        var normal = normals.LengthSquared() > 1e-6f ? Vector3.Normalize(normals) : Vector3.Zero;
        var ahead = frame.Forward - normal * Vector3.Dot(frame.Forward, normal);
        if (touches > 0 && normal != Vector3.Zero && ahead.LengthSquared() > 1e-6f)
        {
            var along = Vector3.Normalize(ahead);
            var across = Vector3.Normalize(Vector3.Cross(normal, along));

            if (lift >= ThrustFrom && input.Throttle != 0)
            {
                // Its gearbox's redline ahead and its reverse's behind, as a wheel's drive (Tyre.Drive).
                float limit = input.Throttle < 0 ? TopSpeeds.Astern(definition) : TopSpeeds.DriveLimit(definition);
                if (speed * MathF.Sign(input.Throttle) <= limit)
                    thrust = input.Throttle * MathF.Min(watts / MathF.Max(MathF.Abs(speed), hover.PullSpeed), hover.MaxThrust * v.Mass * VehiclePhysics.Gravity);
                body.ApplyImpulse(along * thrust * dt, Vector3.Zero);
            }

            float aside = Vector3.Dot(frame.Velocity.Linear, across), grip = hover.SideGrip * VehiclePhysics.Gravity;
            float held = -Math.Clamp(aside * (1 - MathF.Exp(-hover.SideHold * dt)), -grip * dt, grip * dt);
            body.ApplyImpulse(across * (v.Mass * held), Vector3.Zero);
            float drag = MathF.Min(CushionDrag * v.Mass * VehiclePhysics.Gravity * dt, MathF.Abs(speed) * v.Mass);
            body.ApplyImpulse(along * (-MathF.Sign(speed) * drag), Vector3.Zero);
            body.ApplyImpulse(Resisted(definition, v.Mass, frame.Velocity.Linear, frame.Forward, dt) * dt, Vector3.Zero);

            float most = grip / MathF.Max(MathF.Abs(speed), 1);
            float turn = steering > 0 ? Math.Clamp(speed * MathF.Tan(steer / steering) / VehicleDriver.Wheelbase(definition), -most, most) : 0;
            body.Velocity.Angular += frame.Up * ((turn - turning) * (1 - MathF.Exp(-hover.YawResponse * dt)));

            // The brake last, against what is left of the way along the ground and what the slope adds this step.
            var pull = new Vector3(0, -VehiclePhysics.Gravity, 0);
            var velocity = body.Velocity.Linear;
            var way = velocity - normal * Vector3.Dot(velocity, normal) + (pull - normal * Vector3.Dot(pull, normal)) * dt;
            float length = way.Length();
            if (input.Brake > 0 && length > 0)
                body.ApplyImpulse(way * (-MathF.Min(1, input.Brake * definition.Braking * dt / length) * v.Mass), Vector3.Zero);
        }
        else if (touches == 0 && lift >= ThrustFrom)
        {
            var spin = body.Velocity.Angular;
            var tumble = spin - frame.Up * Vector3.Dot(spin, frame.Up);
            body.Velocity.Angular += (Vector3.Cross(frame.Up, Vector3.UnitY) * Righting - tumble * RightingDamp) * dt;
        }

        body.ApplyImpulse(AirAndWater(definition, v.Mass, frame.Velocity.Linear, frame.Origin) * dt, Vector3.Zero);
        v.DriveWork += MathF.Min(MathF.Max(0, thrust * speed) / UnitsPerWatt + hover.IdleShare * lift * power, power) * dt;
    }

    /// <summary>
    /// When the cushion looks for the ground ahead (seconds from now).
    /// </summary>
    static ReadOnlySpan<float> Aheads => [0.1f, 0.2f, Settle, 0.45f, 0.6f, 0.8f];
    /// <summary>
    /// The time in which a body over its height is brought back down to it (one of <see cref="Aheads"/>), and how many of those heights over
    /// the ground the unit still pushes or pulls from.
    /// </summary>
    const float Settle = 0.3f, Reach = 5;

    /// <summary>
    /// What the lift unit pushes up with (negative: pulls down) besides the pads (units per second squared), which alone catch a fast one neither
    /// over a rise nor at the end of a jump. Its underside, at the nose, the middle and the tail, is followed along the way it moves now over
    /// the terrain ahead. Would it come nearer than half the height it rides at, the unit lifts by what keeps it off, up to
    /// <see cref="HoverDefinition.Cushion"/> with the pads' own push (<paramref name="pushed"/>). Over the height it rides at, the ground still
    /// near, it pulls the body back down by up to <see cref="HoverDefinition.Stick"/>, so that a crest does not launch it. The ground ahead
    /// counts no higher than a rise of <see cref="HoverDefinition.Climb"/>: a steeper face is a cliff, which it runs into. Buildings, rocks
    /// and trees are not terrain.
    /// </summary>
    static float Cushion(VehicleDefinition definition, in Frame frame, Func<float, float, float> terrain, float pushed)
    {
        var hover = definition.Hover!;
        float ride = RideHeight(definition), margin = ride / 2;
        if (margin <= 0) return 0;

        // The underside's height over the terrain now and in each of the times ahead, and the push that keeps the margin (need) and that
        // brings it back to its height (back), as net acceleration upward.
        var velocity = frame.Velocity.Linear;
        float flat = MathF.Sqrt(velocity.X * velocity.X + velocity.Z * velocity.Z), need = float.MinValue, clear = float.MaxValue, back = float.MinValue;
        for (int end = -1; end <= 1; end++)
        {
            var point = frame.World(new Vector3(0, -definition.Size.Y / 2, end * definition.Size.Z / 2));
            float here = terrain(point.X, point.Z);
            if (here > point.Y + definition.Size.Y) return 0;   // a floor cut into the ground: the terrain is not what it rides

            clear = MathF.Min(clear, point.Y - here);
            foreach (float t in Aheads)
            {
                var then = point + velocity * t;
                float over = then.Y - MathF.Min(terrain(then.X, then.Z), here + hover.Climb * flat * t);
                need = MathF.Max(need, 2 * (margin - over) / (t * t));
                if (t == Settle) back = MathF.Max(back, 2 * (ride - over) / (t * t));
            }
        }

        // Far over the ground it falls as anything does: off a cliff.
        if (clear > ride * Reach) return 0;

        float most = MathF.Max(0, hover.Cushion * VehiclePhysics.Gravity - pushed);
        if (need > 0) return Math.Clamp(need + VehiclePhysics.Gravity - pushed, 0, most);

        // Riding where its pads hold it, it is left alone; so it is over a deck or a floor they reach, however far below the terrain lies.
        if (clear <= ride + margin / 2 || pushed > VehiclePhysics.Gravity / 2) return 0;

        return Math.Clamp(MathF.Max(need, back) + VehiclePhysics.Gravity - pushed, -hover.Stick * VehiclePhysics.Gravity, 0);
    }

    /// <summary>
    /// How high over level ground the underside of a hovering vehicle of <paramref name="definition"/> rides (units): where its pads rest.
    /// </summary>
    static float RideHeight(VehicleDefinition definition)
    {
        float sum = 0;
        foreach (var wheel in definition.Wheels) sum += (1 - wheel.Rest) * wheel.Travel + wheel.Radius - wheel.Mount.Y;

        return sum / definition.Wheels.Count - definition.Size.Y / 2;
    }
}
