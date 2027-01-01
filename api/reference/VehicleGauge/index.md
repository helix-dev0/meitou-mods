# VehicleGauge

Record in `VehicleFramework.Vehicles`

A vehicle's figures, as [`VehicleSnapshot`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/) has them: `Health` 0 to 1, `Load` in kilograms.

## Constructor

```csharp
VehicleGauge(VehicleId Id, float Health, float Load)
```

## Properties

### Id

```csharp
VehicleId Id { get; init; }
```

### Health

```csharp
float Health { get; init; }
```

### Load

```csharp
float Load { get; init; }
```

### Fuel

```csharp
float Fuel { get; init; }
```

### FuelCargo

```csharp
float FuelCargo { get; init; }
```

### Litres

```csharp
float[] Litres { get; init; }
```

The litres in each tank, in [`VehicleSnapshot.Tanks`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)' order.

### FuelRate

```csharp
float FuelRate { get; init; }
```

### FuelPer100Km

```csharp
float FuelPer100Km { get; init; }
```

### ElectricAsked

```csharp
float ElectricAsked { get; init; }
```

### ElectricLoad

```csharp
float ElectricLoad { get; init; }
```

### EngineLoad

```csharp
float EngineLoad { get; init; }
```

### AmmoItems

```csharp
int AmmoItems { get; init; }
```

### AmmoRounds

```csharp
int AmmoRounds { get; init; }
```

### AmmoFill

```csharp
float? AmmoFill { get; init; }
```

### Watts

```csharp
float Watts { get; init; }
```

The power of whoever draws it by hand (0 for one with an engine).

### Stations

```csharp
StationGauge[] Stations { get; init; }
```
