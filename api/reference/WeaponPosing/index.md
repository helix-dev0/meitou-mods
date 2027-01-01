# WeaponPosing

Struct in `VehicleFramework.Vehicles`

What an [`IWeaponPose`](https://helix-dev0.github.io/meitou-mods/api/reference/IWeaponPose/) gets and may change of its station's carriage for a frame.

## Properties

### Value

```csharp
float Value { get; }
```

The weapon's own number ([`WeaponLook.Pose`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/)), between the last tick's and this one's.

## Fields

### Yaw

```csharp
float Yaw
```

The carriage's turn and tilt as they are drawn (radians): the station's, to change.

### Pitch

```csharp
float Pitch
```

The carriage's turn and tilt as they are drawn (radians): the station's, to change.

### Moving

```csharp
Matrix4x4 Moving
```

Where everything of the carriage that moves (its turning and tilting parts, its weapons) is drawn, in the station's space: the identity, to change.

## Methods

### Draw

```csharp
void Draw(VehiclePart part, in Matrix4x4 placed)
```

Draws `part` as well, `placed` in the station's space (after the part's own offset, turn and scale).
