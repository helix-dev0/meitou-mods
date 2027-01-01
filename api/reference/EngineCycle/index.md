# EngineCycle

Record struct in `VehicleFramework.Audio`

An engine's working cycle as `EngineCylinder` runs it: how many turns of the crank it takes, how many times the piston goes up and down in it, where in it (0..1) the combustion pushes into the pipes, and the parts of it the intake and the exhaust are open for.

## Constructor

```csharp
EngineCycle(float Turns, float PistonStrokes, float IgnitionAt, (float, float) IntakeOpen, (float, float) ExhaustOpen)
```

## Properties

### Turns

```csharp
float Turns { get; init; }
```

### PistonStrokes

```csharp
float PistonStrokes { get; init; }
```

### IgnitionAt

```csharp
float IgnitionAt { get; init; }
```

### IntakeOpen

```csharp
(float, float) IntakeOpen { get; init; }
```

### ExhaustOpen

```csharp
(float, float) ExhaustOpen { get; init; }
```

## Fields

### FourStroke

```csharp
static readonly EngineCycle FourStroke
```

Two turns: intake in the first quarter, ignition at the middle, exhaust in the last quarter (enginesound's).

### TwoStroke

```csharp
static readonly EngineCycle TwoStroke
```

One turn, with ports instead of valves: both open around the bottom of the stroke, the exhaust's first and longer, the pressure reaching the pipes as it opens (Meitou's).
