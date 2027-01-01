# TrackDefinition

Record in `VehicleFramework.Vehicles`

A track unit: a belt of `Links` links running round its `Wheels` as far as the wheel it stands for rolls. Drawn in that wheel's space (its hub the origin, its axle along x); a mirrored wheel's unit is turned half round with its frame. A long belt (`Long`: some of its wheels ride other wheels of the vehicle) is the body's instead: drawn from its wheel's mount, neither steered, dropped nor turned round, with no frame (the body's parts have it), bending where the wheels it rides rise and drop.

## Constructor

```csharp
TrackDefinition(string Link)
```

- `Link`: One link's mesh: its origin on the belt's line, its outer face toward its y, its length along its z.

## Properties

### Link

```csharp
string Link { get; init; }
```

One link's mesh: its origin on the belt's line, its outer face toward its y, its length along its z.

### Wheels

```csharp
IReadOnlyList<TrackWheel> Wheels { get; init; }
```

The wheels the belt runs round, in order round the unit (either way), each on the outside of the loop: a sprocket, the idlers.

### Links

```csharp
int Links { get; init; }
```

How many links the belt has, spread evenly over its length.

### Lift

```csharp
float Lift { get; init; }
```

How far outside the wheels' rims the links' origins run (units).

### Long

```csharp
bool Long { get; }
```

Whether the belt runs over several of the vehicle's wheels ([`TrackWheel.Rides`](https://helix-dev0.github.io/meitou-mods/api/reference/TrackWheel/)).
