# VehicleId

Record struct in `VehicleFramework.Vehicles`

A vehicle in the world: a running number of the world, 0 for none. Saved with it and never given again, so what a mod saves about a vehicle goes by it.

## Constructor

```csharp
VehicleId(int Value)
```

## Properties

### Value

```csharp
int Value { get; init; }
```

### IsNone

```csharp
bool IsNone { get; }
```

Whether this is no vehicle.

## Fields

### None

```csharp
static readonly VehicleId None
```

No vehicle.
