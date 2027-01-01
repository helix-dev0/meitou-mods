# DamageVehicle

Record in `VehicleFramework.Vehicles`, a `SimCommand`

Damage dealt to a vehicle (a mod's explosion, the agent's test): it takes `Damage` as a besieger's blow does, and breaks when that uses up its health.

## Constructor

```csharp
DamageVehicle(VehicleId Vehicle, float Damage)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Damage

```csharp
float Damage { get; init; }
```
