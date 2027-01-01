# SetVehicleCombat

Record in `VehicleFramework.Vehicles`, a `SimCommand`

The combat AI's setting for a vehicle (the dev console's test): `auto` (its own choice), `off` (never), or a mode it always fights in (`ground_assault`, `air_range`, ...: `Name`). Not saved.

## Constructor

```csharp
SetVehicleCombat(VehicleId Vehicle, string Setting)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Setting

```csharp
string Setting { get; init; }
```
