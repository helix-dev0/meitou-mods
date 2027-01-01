# TankView

Record struct in `VehicleFramework.Vehicles`

One of a vehicle's tanks as the display reads it: its fuel slot's index (negative: the chassis' own), whether it is a transport tank, the litres it holds when full and now, and its switches.

## Constructor

```csharp
TankView(int Slot, bool Transport, float Capacity, float Litres, FuelTap Tap)
```

## Properties

### Slot

```csharp
int Slot { get; init; }
```

### Transport

```csharp
bool Transport { get; init; }
```

### Capacity

```csharp
float Capacity { get; init; }
```

### Litres

```csharp
float Litres { get; init; }
```

### Tap

```csharp
FuelTap Tap { get; init; }
```
