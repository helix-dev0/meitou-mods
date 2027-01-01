# NavigationLight

Record in `VehicleFramework.Vehicles`

A navigation light of a vehicle (a ship's red and green sidelights, its white masthead or stern light, an aircraft's wing lights): a coloured glow shining at night while anybody is aboard (a seat or the deck), seen only within its arc (`Facing`, `Arc`; all round without one). It lights nothing round it (decided by the user: a real light coloured the deck). It is display only (decided by the user): it draws no electricity, ignores the lights row, and neither the save nor the state hash knows it. `PortSide`, `StarboardSide`, `Masthead` and `Stern` make the convention's lights of a power-driven vessel.

## Constructor

```csharp
NavigationLight(Vector3 Position, Vector3 Colour)
```

- `Position`: Where it shines from, in the vehicle's space: just outside its lens, so the lantern's own mesh hides no glow.
- `Colour`: Its colour (each channel 0 to 1): `Port`, `Starboard`, `White` or any other.

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

Where it shines from, in the vehicle's space: just outside its lens, so the lantern's own mesh hides no glow.

### Colour

```csharp
Vector3 Colour { get; init; }
```

Its colour (each channel 0 to 1): `Port`, `Starboard`, `White` or any other.

### GlowSize

```csharp
float GlowSize { get; init; }
```

Its glow's size (units) and strength (a multiple of its colour, up to the engine's `ModEffects.MaxTint` of 4).

### Glow

```csharp
float Glow { get; init; }
```

### Facing

```csharp
Vector3? Facing { get; init; }
```

The middle of its arc, a way in the vehicle's space (its height is ignored); null: seen all round.

### Arc

```csharp
float Arc { get; init; }
```

Its arc's full angle round `Facing` (radians; a full turn or more: all round).

## Fields

### Port

```csharp
static readonly Vector3 Port
```

The convention's colours: red on the port side (the vehicle's left, +x), green on starboard (-x), white for a masthead or a stern light. The white is dimmed to about the green's brightness to the eye, or it outshone the sidelights.

### Starboard

```csharp
static readonly Vector3 Starboard
```

The convention's colours: red on the port side (the vehicle's left, +x), green on starboard (-x), white for a masthead or a stern light. The white is dimmed to about the green's brightness to the eye, or it outshone the sidelights.

### White

```csharp
static readonly Vector3 White
```

The convention's colours: red on the port side (the vehicle's left, +x), green on starboard (-x), white for a masthead or a stern light. The white is dimmed to about the green's brightness to the eye, or it outshone the sidelights.

### Relaxed

```csharp
const float Relaxed = 0.5235988
```

The arcs (full angles, radians), each the convention's and `Relaxed` more, half of it past each edge (decided by the user: cut off exactly, a light went out too soon for the eye): the convention's are a sidelight's from dead ahead to 22.5 degrees abaft the beam on its side, a masthead light's 225 degrees round ahead, a stern light's the 135 degrees round astern the sidelights leave. So both sidelights show from nearly ahead, and a sidelight and the stern light on the quarter.

### SideArc

```csharp
const float SideArc = 2.4870942
```

### MastheadArc

```csharp
const float MastheadArc = 4.4505897
```

### SternArc

```csharp
const float SternArc = 2.8797932
```

### ArcEdge

```csharp
const float ArcEdge = 0.08726647
```

The width of an arc's edge (radians), over which its glow fades out: a real lantern's cut-off.

## Methods

### PortSide

```csharp
static NavigationLight PortSide(Vector3 at)
```

A red sidelight on the port side (+x) at `at`.

### StarboardSide

```csharp
static NavigationLight StarboardSide(Vector3 at)
```

A green sidelight on the starboard side (-x) at `at`.

### Masthead

```csharp
static NavigationLight Masthead(Vector3 at)
```

A white masthead light at `at`, shining ahead.

### Stern

```csharp
static NavigationLight Stern(Vector3 at)
```

A white stern light at `at`, shining astern.

### Seen

```csharp
float Seen(Vector3 toward)
```

How much of its glow is seen from `toward` (the way from the light to the eye, in the vehicle's space; its height ignored): 1 inside its arc, 0 outside, eased over `ArcEdge` across its edge. All round, or seen from straight over or under it, 1.
