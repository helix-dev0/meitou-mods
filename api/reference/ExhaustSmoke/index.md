# ExhaustSmoke

Record in `VehicleFramework.Vehicles`

How an engine's exhaust smokes: its colour, the smoke's size from idle to flat out, how dense it is at idle, how much opening the throttle puffs, and from what density the thick smoke joins the thin.

## Properties

### Tint

```csharp
Vector3 Tint { get; init; }
```

The smoke's colour, a factor on the systems' grey (1 the full channel, up to 4).

### IdleSize

```csharp
float IdleSize { get; init; }
```

The smoke's size at no density and at full (a factor on the systems' own).

### FullSize

```csharp
float FullSize { get; init; }
```

### Idle

```csharp
float Idle { get; init; }
```

The density at idle (0 to 1).

### Puff

```csharp
float Puff { get; init; }
```

How much a sudden opening of the throttle adds to the density, and how strongly it puffs (0: none).

### ThickFrom

```csharp
float ThickFrom { get; init; }
```

The density from which the thick smoke joins the thin (above 1: never).

## Methods

### For

```csharp
static ExhaustSmoke For(EngineKind kind)
```

The smoke of an engine of `kind`: a two-stroke's bluish and visible even at idle, a petrol engine's light and nearly clean cruising, a diesel's dark, thick under load and puffing black when the throttle opens.
