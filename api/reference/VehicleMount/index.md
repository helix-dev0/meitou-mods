# VehicleMount

Record in `VehicleFramework.Vehicles`

A snap node on a vehicle's deck: a building whose snap node type it is snaps there in build mode, at its place facing its yaw, and is carried with the deck (a turret: `Node Turret`, and only there on a vehicle with turret nodes).

## Constructor

```csharp
VehicleMount(Vector3 Position, float Yaw)
```

- `Position`: Its place in the vehicle's space, on the deck (units).
- `Yaw`: The way a building on it faces, about the vehicle's up from its forward (radians; positive toward +x).

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

Its place in the vehicle's space, on the deck (units).

### Yaw

```csharp
float Yaw { get; init; }
```

The way a building on it faces, about the vehicle's up from its forward (radians; positive toward +x).

### NodeType

```csharp
int NodeType { get; init; }
```

The game's snap `node type` it is (3: `Node Turret`, what a building with a `gun turret` snaps to; 5: `Node Light Mount`).
