# WeaponPlace

Record in `VehicleFramework.Vehicles`

A weapon's place on a station: in the frame of the station's carriage (its tilting frame's origin the elbow, +z the way it points), or in the station's space when the station has none (the weapon's own carriage stands there). It holds the weapon installed in `Slot`, or a fixed one (`Weapon`).

## Constructor

```csharp
WeaponPlace(Vector3 Position)
```

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

### Slot

```csharp
string? Slot { get; init; }
```

The slot whose installed weapon stands here: one of the definer's own (a component's [`ComponentDefinition.Slots`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), a vehicle's [`VehicleDefinition.Slots`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)). Empty, nothing stands here.

### Weapon

```csharp
WeaponDefinition? Weapon { get; init; }
```

The weapon built in here (null: `Slot`'s).

### Rotation

```csharp
Quaternion Rotation { get; init; }
```

How the weapon is turned in its place (its roll about the barrel: a gun hung on an arm's side).
