# BuiltInTank

Record in `VehicleFramework.Vehicles`

One of the tanks a chassis' own regular fuel is split into ([`VehicleDefinition.BuiltInTanks`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): its name (the mod's text, shown through [`VehicleDefinition.Text`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)), the litres it holds and where it lies in the vehicle's space.

## Constructor

```csharp
BuiltInTank(string Name, float Capacity, Vector3 Position)
```

## Properties

### Name

```csharp
string Name { get; init; }
```

### Capacity

```csharp
float Capacity { get; init; }
```

### Position

```csharp
Vector3 Position { get; init; }
```
