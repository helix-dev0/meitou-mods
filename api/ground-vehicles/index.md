# Ground vehicles
How a vehicle on wheels, tracks or lift pads is powered, stands, steers and drives. The buggy in [USING_FRAMEWORK.md](https://helix-dev0.github.io/meitou-mods/api/start/) is the simplest one; this page is about the choices beyond it. Machines on legs have a [page of their own](https://helix-dev0.github.io/meitou-mods/api/walkers/).

## Power and top speed
How fast a vehicle goes is an outcome: its power against its weight, the ground's rolling and what resists it at speed. There are two ways to describe it.

- **An engine built in:** give `Power` and the `TopSpeed` it should reach. The framework works out the resistance that speed stands for.
- **Engines as [components](https://helix-dev0.github.io/meitou-mods/api/components/):** give `Power = VehiclePower.Engine(0)` and a `Resistance`. The top speed then follows from whatever engine is installed.

`TopSpeed` is a figure for ideal conditions, not a limit: the same vehicle is slower uphill or laden and faster downhill. The real limits are a gearbox's redline (`Gearing.TopSpeed`, from a component) and, for a vehicle moved by muscle, the pace of whoever moves it.

Backwards it goes at `BackShare` of its `TopSpeed` at most. Left out, that is what a reverse gear gives, or a walking pace for a motorcycle, which has none. The player backs it that fast under direct control; drivers by themselves stay slow.

## Wheels
| Field | What it does |
|---|---|
| `Mount`, `Radius` | Where the suspension is fixed to the body, and the wheel's size. |
| `Travel`, `Rest` | How far the wheel moves under its mount, and how far into that the spring is pressed at rest. |
| `Frequency`, `Damping` | How stiff the spring is and how soon it settles. |
| `Steers`, `Driven` | What the wheel does. At least one must be driven. |
| `Grip` | A factor on the ground's grip. |
| `Share` | How much of the weight it carries beside the others. |
| `Mesh`, `Mirrored` | The mesh, its axle along x and its middle at the origin; mirrored for the other side. |
| `MeshSize` | The radius and width the mesh was modelled at: it is then drawn scaled to the wheel. |

On the vehicle: `MaxSteer` is the steering lock, `Braking` the brakes, `Ground` what each type of ground does to rolling and grip, and `CentreOfMass` how steady it is. A vehicle left on a hill holds as far as its tyres grip, whatever `Braking` is: a brake fully on with no throttle is a parking brake once the vehicle is all but still. One rolling faster than that stops only if `Braking` can stop it there.

- **The hub is not at the mount.** At rest it hangs `(1 - Rest) * Travel` under it, 1.8 units with the defaults. Count that in when you place the body over the ground.
- **What it gets over** follows from its shape: a step by its biggest wheel's radius, a ridge by the clearance under its belly. The route planners go by the same figures, so a low car takes longer ways round.
- **A body wider than its box** needs `MassSize`, its full width, height and length. Without it a motorcycle with a sidecar is thrown about by its own tyres.
- **A narrow, high vehicle tips over** long before its tyres slide. Lower the `CentreOfMass` or widen the track.

## Tracks and turning on the spot
Tracks are drawn only: the physics under them is still wheels. A vehicle steered by its two sides instead of turning wheels has a `Skid`.

```csharp
static VehicleDefinition Crawler()
{
    const float x = 11, mountY = -4, radius = 4;
    float[] road = [15, 5, -5, -15];                                // the road wheels of a side, front to back

    // One belt a side, drawn from that side's first wheel: round a sprocket ahead, under the road wheels, round an idler behind.
    TrackDefinition Belt(int first) => new("mycars_crawler_link.mesh")
    {
        Links = 80,
        Wheels =
        [
            new TrackWheel(new Vector2(23 - road[0], 0), 3) { Mesh = "mycars_crawler_sprocket.mesh" },
            .. road.Select((_, i) => new TrackWheel(Vector2.Zero, 3.4f) { Mesh = "mycars_crawler_roadwheel.mesh", Rides = first + 2 * i }),
            new TrackWheel(new Vector2(-23 - road[0], 0), 3) { Mesh = "mycars_crawler_sprocket.mesh" },
        ],
    };

    WheelDefinition Road(float side, int i) => new(new Vector3(side * x, mountY, road[i]), radius)
    {
        Driven = true, Width = 4,
        Track = i > 0 ? null : Belt(side > 0 ? 0 : 1),              // vehicle wheels 0, 2, 4, 6 are the left side, 1, 3, 5, 7 the right
    };

    return new VehicleDefinition("mycars-crawler")
    {
        Name = "Crawler",
        Size = new Vector3(24, 8, 50),
        Mass = 4000,
        DesignLoad = 500,
        Power = VehiclePower.Engine(90000),
        TopSpeed = 45 / 0.36f,
        Skid = new SkidSteering { TurnRate = 0.7f },
        Impacts = new CharacterImpacts(),
        Parts = [new VehiclePart("mycars_crawler_body.mesh")],
        Wheels = [.. road.SelectMany((_, i) => new[] { Road(1, i), Road(-1, i) })],
        Seats = [new SeatDefinition(new Vector3(0, -3, 8)) { Name = "Driver", Driver = true }],
    };
}
```

- A `TrackWheel` that `Rides` a vehicle's wheel (its index in `Wheels`) follows its suspension; one without it is fixed to the body, its `Centre` given ahead of and above the mount of the wheel that has the `Track`.
- A belt none of whose wheels ride is a **track unit** instead: it takes one wheel's place and steers and moves with it (a tracked kit for a car). The wheel's `Mesh` is then the unit's frame.
- A long, narrow skid-steered vehicle turns badly. With the default `Scrub`, keep the wheels' reach fore and aft under about three times the distance between the sides; with a higher `Scrub`, under twice.

## Motorcycles
Two wheels in line need a `Balance`; its defaults suit a light motorcycle. The rider leans it into turns, a hard blow throws both down, and taking the seat again stands it up.

```csharp
static VehicleDefinition Motorcycle()
{
    var wheel = new WheelDefinition(new Vector3(0, -2, 0), 3.4f) { Travel = 2.5f, Frequency = 2, Damping = 0.5f, Width = 1.3f, Mesh = "mycars_bike_wheel.mesh" };
    return new VehicleDefinition("mycars-motorcycle")
    {
        Name = "Motorcycle",
        Size = new Vector3(6, 7, 20),
        Mass = 160,
        DesignLoad = 80,
        CentreOfMass = new Vector3(0, -1.5f, -0.5f),
        Power = VehiclePower.Engine(14000),
        TopSpeed = 100 / 0.36f,
        Balance = new BalanceDefinition(),
        Impacts = new CharacterImpacts(),
        Parts = [new VehiclePart("mycars_bike_body.mesh")],
        Wheels =
        [
            wheel with { Mount = new Vector3(0, -2, 7.4f), Steers = true },
            wheel with { Mount = new Vector3(0, -2, -7), Driven = true },
        ],
        Seats = [new SeatDefinition(new Vector3(0, -3, -2)) { Name = "Rider", Driver = true, Secured = false }],
        EngineSound = new EngineSoundDefinition(1100, 7000) { Kind = EngineKind.ParallelTwin },
    };
}
```

A component that adds a third wheel (a sidecar) sets `Balance = null` in its `Apply`.

## Hovering
`Hover = new HoverDefinition()` floats a ground vehicle on its wheels, which are then lift pads: each is a spring and a damper that holds the body over the ground, and needs no mesh. In place of tyres it has a thrust, a hold against sliding sideways, a turn and a brake, so `Grip` on a wheel or the ground does nothing to it. It needs an engine, and no walker, balance or skid steering.

- **Ride height** follows from the pads: with the design load, the body rides `Radius + Travel * Rest` under a pad's mount. A pad that `Steers` says how hard the body turns, as a steering wheel does; give it `MaxSteer`.
- **Ground ahead:** pads alone only push back what is under them. The lift unit also looks at the terrain along the way it is going, up to 0.8 s on: it lifts over rises before it gets to them and catches the body at the end of a jump, with up to `Cushion` (g, pads included), and holds it down over a crest with up to `Stick` (g). A rise steeper than `Climb` it does not lift over: a cliff or a wall is still run into. Nothing slows it for any of this. A fast drive off a high steep slope still ends at the bottom of it.
- **Engine off**, the lift fades over `FadeSeconds` and the body settles `Sink` lower on the same springs. Lighter than it is sprung for, it floats and rests a little higher.
- **What it does not do:** float on water (the pads feel the bed), or hold itself up where no pad reaches the ground. In the air with the engine on it slowly rights itself.
- **Slopes:** routes are planned up to what `MaxThrust` and the engine's power hold, no steeper than for anything else.

The rest of the definition's fields say how it handles: `PullSpeed` and `MaxThrust` the pull from rest, `SideHold` and `SideGrip` how it takes a slide out, `YawResponse` how fast it turns in, `LeanShare` and `MaxLean` how far it leans into a turn, and `IdleShare` what floating alone burns.

## Moved by muscle
`Power = VehiclePower.Manual()` takes the driver's strength instead of an engine: a bicycle, a rowing boat. For a cart that is pushed or pulled, give the driver's seat `Walks = true` and place it on the ground where the person walks. Set `TopSpeed` over any runner's (MadBeep uses 150), or it holds the cart back; the walker's own legs set the pace. Its way up a hill is planned for the strength of whoever has the bar, at the speed where the pull is hardest (`Gearing.PullSpeed`): laden, it creeps up what an engine of its power would be refused. Such a cart, drawn by a walking driver, is also turned almost on the spot: sent to a spot close by, it goes there whichever side of it the spot lies on, where any other vehicle counts one off its nose as reached. Give that seat a `Grip`, the middle of the cart's bar, and the walker's hands hold it: its arms are turned after the gait, on every player's screen. The walker is also drawn standing by that bar, as far behind it as on level ground, rather than exactly at its seat: on a slope the cart's pitch moves the bar, and a joined player's game shows their own character setting off before the server does.

## Drawn by animals
`Draught = new DraughtDefinition()` makes a wagon: its `Walks` seats are the shafts, and the animals in them are all that pulls it. Keep `Power = VehiclePower.Manual()` and give the driver a seat of its own that does not walk; the animal is harnessed with the menu row its player uses to board, which then reads `Harness`, and let go with `Unharness`. The engine keeps mods' rows off the menu when only animals are selected, so with a person selected the vehicle's menu has `Harness <name>` (the nearest of the clan's animals within 20 m that the shafts take) and `Unharness` (the clan's animals in them). A right click on the vehicle with the animal selected harnesses it too.

- **Who fits:** `Bodies` names the body meshes the shafts take and each one's width at age scale 1 (by default the pack garru and the bulls); an animal's width at its age must lie from `LeastWidth` to `MostWidth`. An empty `Bodies` takes any animal. A person is refused, and so is an animal into a seat without `Animals`.
- **Give the other open seats `Animals = false`** unless a dog may ride there: an open seat takes animals by default.
- **Power** is each harnessed animal's `ManualWatts` by its strength. Set them high: animals pull more than people push. The driver adds nothing.
- **Speed** is no more than the slowest animal's own, and `TopSpeed` caps it.
- **Without an animal** on its feet it stands braked and takes no move order. A harnessed one neither fights nor leaves for a job; an order, going down or a wreck takes it out. Let go or ordered elsewhere while no other animal pulls, it stops the wagon first: the wagon's own order ends, it brakes, and then the animal gets out and does what it was told.
- **The animal walks** at its seat's `Position`, on the ground, ahead of the body. It has no collision of its own, so keep it close.

## Hitting characters
`Impacts` is null by default and the vehicle then passes through characters. Give it a `new CharacterImpacts()` for ordinary behaviour, and raise its `Cut` for blades or spikes on the front.
