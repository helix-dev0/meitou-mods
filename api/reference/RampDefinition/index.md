# RampDefinition

Record in `VehicleFramework.Vehicles`

A ramp: a plate hinged along the deck's edge at `Hinge` (its `Side`: the back by default), standing up over the deck's edge when raised and sloping down outwards at `Lowered` when lowered, made longer then until both of its free corners reach the ground (the one over the deeper ground on it, the other a little into the ground; it stays a rectangle). With `Slides` it is stowed flat inside the body instead and slides out before it tilts down; a `Gate` closes the deck's gap while it is stowed, and with `Kneel` the body sinks on its springs as it lowers. Its driver raises and lowers it; the vehicle drives only with all of its ramps fully raised, and a ramp lowers only while the vehicle stands. Its geometry is a back ramp's turned about its hinge by `Yaw`.

## Constructor

```csharp
RampDefinition(Vector3 Hinge, float Width, float Length)
```

- `Hinge`: The middle of the hinge line in the vehicle's space (on the deck's edge at its side).
- `Width`: The plate's width along its hinge (units): give it the widest vehicle that is to take it and about half a metre each side (one without `SideGap` each side doesn't fit).
- `Length`: The plate's length from the hinge to its free edge (units): before it is made longer to reach the ground, or a sliding plate's whole length.

## Properties

### Hinge

```csharp
Vector3 Hinge { get; init; }
```

The middle of the hinge line in the vehicle's space (on the deck's edge at its side).

### Width

```csharp
float Width { get; init; }
```

The plate's width along its hinge (units): give it the widest vehicle that is to take it and about half a metre each side (one without `SideGap` each side doesn't fit).

### Length

```csharp
float Length { get; init; }
```

The plate's length from the hinge to its free edge (units): before it is made longer to reach the ground, or a sliding plate's whole length.

### Lowered

```csharp
float Lowered { get; init; }
```

The plate's angle below the deck when lowered (radians; it slopes down outwards); a sliding plate's steepest (it tilts only as far as the ground needs).

### Raised

```csharp
float Raised { get; init; }
```

The plate's angle above the deck when raised (radians; a half turn up stands it upright; a sliding plate lies flat instead).

### Seconds

```csharp
float Seconds { get; init; }
```

The seconds the plate takes from raised to lowered or back (its gate's and its slide's included).

### Mesh

```csharp
string? Mesh { get; init; }
```

The mesh drawn as the plate, its origin on the hinge line's middle, lying along -z when flat, `Length` long (null: none drawn; turned to the ramp's side). With an `Extension`, the outer section only.

### Side

```csharp
RampSide Side { get; init; }
```

The side of the deck it is at.

### AtFront

```csharp
bool AtFront { get; init; }
```

Whether the ramp is at the front ([`RampSide.Front`](https://helix-dev0.github.io/meitou-mods/api/reference/RampSide/)): kept for mods written before `Side`; setting it true sets the side to the front.

### Id

```csharp
string Id { get; init; }
```

The ramp's id among the vehicle's, used by orders, the console and saves' readers (null or empty: its side's name in lower case, `back`, `front`, `port` or `starboard`).

### Name

```csharp
string Name { get; init; }
```

Its name as the player sees it, in English (shown through [`VehicleDefinition.Text`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): the menu's verbs name it. Empty: the plain Lower ramp / Raise ramp of a vehicle with one ramp.

### Slides

```csharp
bool Slides { get; init; }
```

Whether the plate is stowed flat inside the body, its free edge at the hinge (raised: `Raised` unused), slides out its whole `Length` and then tilts down about the hinge until its free edge reaches the ground (at most `Lowered`): a long, gentle ramp that does not stand up over the vehicle. Its mesh is drawn at its own length.

### Extension

```csharp
RampExtension? Extension { get; init; }
```

A sliding plate drawn in two telescoping sections (null: drawn whole by `Mesh`). Drawn only: the simulated plate stays one box of its whole length.

### Gate

```csharp
RampGate? Gate { get; init; }
```

The gate closing the deck's gap at the hinge while the ramp is up (null: none); it sinks into the body before the plate moves.

### Kneel

```csharp
float Kneel { get; init; }
```

How far the body sinks on its springs while the ramp lowers (units; 0: not at all), before the plate tilts: the deck nearer the ground, a gentler ramp. It rises again as the ramp is raised.

### Out

```csharp
float Out { get; }
```

The way along the vehicle's z the plate lies from its hinge when flat: -1 at the back, +1 at the front, 0 at a side (use `Outward`).

### Yaw

```csharp
float Yaw { get; }
```

The turn about y (radians) from a back ramp's frame to this one's: back 0, front a half turn, port -π/2, starboard +π/2.

### Outward

```csharp
Vector3 Outward { get; }
```

The unit vector in the vehicle's space the flat plate lies along from its hinge (outwards).

### Across

```csharp
Vector3 Across { get; }
```

The unit vector along its hinge line: a back ramp's +x turned with it (`Across` × `Outward` is up).

### GateEnd

```csharp
float GateEnd { get; }
```

The share of the ramp's travel (0 raised, 1 lowered) by which its gate has sunk.

### TiltStart

```csharp
float TiltStart { get; }
```

The share of the ramp's travel at which the plate starts tilting: after its gate and its slide.

## Methods

### IdOf

```csharp
static string IdOf(RampSide side)
```

The default `Id` of a ramp at `side`.

### Extended

```csharp
float Extended(float lowered)
```

How far a sliding plate has slid out at `lowered` (units, 0 stowed to `Length`); a plate that only tilts is always out.

### Kneeled

```csharp
float Kneeled(float lowered)
```

How far the body has sunk at `lowered` (units): `Kneel` by the time the plate starts tilting (over the first half for a ramp that only tilts).

### Plate

```csharp
(Vector3, Quaternion, float) Plate(float lowered, float fit)
```

The plate at `lowered` (0 raised, 1 lowered) for its fit (`fit`: a plate that only tilts, its length as a share of `Length` when lowered; a sliding one, its lowered angle): its origin (the hinge's end of it, vehicle space), its turn (positive about x tips its free edge up; then turned to its side, `Facing`) and its length now.

### Edge

```csharp
Vector3 Edge(float lowered, float fit)
```

The plate's free edge (its middle) in the vehicle's space for `lowered` and `fit`.

### GateAt

```csharp
Vector3? GateAt(float lowered)
```

The gate's origin (its bottom's middle, vehicle space) at `lowered`: standing on the hinge line just outside it, sunk by [`RampGate.Sink`](https://helix-dev0.github.io/meitou-mods/api/reference/RampGate/) once the ramp has gone `GateEnd` of its way; null without a gate.
