# SceneHit

Record struct in `VehicleFramework.Vehicles`

What a ray met first in the scene the vehicles collide with ([`VehicleSystem.Raycast`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)), `Distance` units on: where, and its surface's direction there, turned to where the ray came from. `Vehicle`: the vehicle whose body it is ([`VehicleId.None`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleId/): none's); `Building`: a building, a rock or a tree, and not the ground.

## Constructor

```csharp
SceneHit(float Distance, Vector3 Point, Vector3 Normal, VehicleId Vehicle, bool Building)
```

## Properties

### Distance

```csharp
float Distance { get; init; }
```

### Point

```csharp
Vector3 Point { get; init; }
```

### Normal

```csharp
Vector3 Normal { get; init; }
```

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Building

```csharp
bool Building { get; init; }
```
