# HoverDefinition

Record in `VehicleFramework.Vehicles`

A ground vehicle that floats ([`VehicleDefinition.Hover`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): its wheels are lift pads, each a spring and a damper that hold the body over the ground without a mesh, and in place of tyres it has a thrust at its centre of mass, a hold against sliding sideways, a turn and a brake (`StepHover`). The lift is on while the engine runs; off, the body settles on the same springs.

## Properties

### Sink

```csharp
float Sink { get; init; }
```

How far the body settles with the lift off (units).

### FadeSeconds

```csharp
float FadeSeconds { get; init; }
```

How long the lift takes to come on or go off (seconds).

### PullSpeed

```csharp
float PullSpeed { get; init; }
```

The speed under which the thrust no longer grows as power over speed (units per second).

### MaxThrust

```csharp
float MaxThrust { get; init; }
```

The most the thrust pushes (g).

### SideHold

```csharp
float SideHold { get; init; }
```

How fast a sideways slide is taken out (per second), and the most it takes (g).

### SideGrip

```csharp
float SideGrip { get; init; }
```

### YawResponse

```csharp
float YawResponse { get; init; }
```

How fast the body takes the turn the steering asks for (per second).

### LeanShare

```csharp
float LeanShare { get; init; }
```

How far the body leans into a turn: the share of the lean a bike would take, and the most (radians).

### MaxLean

```csharp
float MaxLean { get; init; }
```

### IdleShare

```csharp
float IdleShare { get; init; }
```

The share of the engine's power that floating burns with no thrust.

### Cushion

```csharp
float Cushion { get; init; }
```

The most the unit and the pads together push up (g) to keep the body off the ground ahead: over a rise, and at the end of a jump (`StepHover`; 0: the pads alone). Past about 4.5 g the push itself shakes the riders as a crash does.

### Climb

```csharp
float Climb { get; init; }
```

The steepest ground ahead it lifts itself over (rise over run); what is steeper it runs into.

### Stick

```csharp
float Stick { get; init; }
```

The most the unit pulls the body down (g) when it is over its height with the ground still near: what keeps a crest from launching it.
