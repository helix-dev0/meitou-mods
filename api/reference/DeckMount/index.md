# DeckMount

Record in `VehicleFramework.Vehicles`

Where a building carried on a vehicle's deck stands there (`Mount`): its place and turn in the vehicle's space.

## Constructor

```csharp
DeckMount(VehicleId Vehicle, Vector3 Local, Quaternion Turn)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Local

```csharp
Vector3 Local { get; init; }
```

### Turn

```csharp
Quaternion Turn { get; init; }
```
