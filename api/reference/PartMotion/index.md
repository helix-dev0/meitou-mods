# PartMotion

Record in `VehicleFramework.Vehicles`

A part's motion, drawn only: the part turns about `Axis` through `Pivot` by `Turn` for each unit of its `Input` and is moved by `Slide` for each. A wreck's parts lie as at 0.

## Constructor

```csharp
PartMotion(PartInput Input)
```

## Properties

### Input

```csharp
PartInput Input { get; init; }
```

### Pivot

```csharp
Vector3 Pivot { get; init; }
```

The point the part turns about, in the vehicle's space (units).

### Axis

```csharp
Vector3 Axis { get; init; }
```

The axis it turns about, in the vehicle's space.

### Turn

```csharp
float Turn { get; init; }
```

The turn for one unit of the input (radians).

### Slide

```csharp
Vector3 Slide { get; init; }
```

The move for one unit of the input, in the vehicle's space (units).

### Ramp

```csharp
int Ramp { get; init; }
```

For [`PartInput.Ramp`](https://helix-dev0.github.io/meitou-mods/api/reference/PartInput/): which of the vehicle's ramps drives it (an index into [`VehicleDefinition.Ramps`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)).

### Screw

```csharp
int Screw { get; init; }
```

For [`PartInput.Screw`](https://helix-dev0.github.io/meitou-mods/api/reference/PartInput/): which of the hull's screws turns it (0 its main one, [`WaterHull.Screw`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/), then the others in their order), and how fast its shaft turns at full ahead (turns a minute: a big screw turns slowly, a small one fast).

### Rpm

```csharp
float Rpm { get; init; }
```

### Blades

```csharp
int Blades { get; init; }
```

How many times the part repeats itself round its turn (a screw's blades; 0: not counted): it is drawn turning no more than a share of that a frame, past which it would seem to stand or turn backwards.

### Rate

```csharp
float Rate { get; init; }
```

The fastest the part follows its input (units of the input a second; 0: at once): a rudder's steering gear.

### Then

```csharp
PartMotion? Then { get; init; }
```

A motion that carries the part after this one (null: none): a screw turning on its shaft and swung with its outboard motor.
