# ComponentIcon

Record in `VehicleFramework.Vehicles`

How a component's icon is rendered from its mesh, as the game's item records say it (`icon zoom`, `icon offset H` and so on): the camera stands 5 units off for each unit of `Zoom` and sees about 4 units of height for each, and the mesh's origin is moved `OffsetH` across and `OffsetV` up from the picture's middle.

## Properties

### Zoom

```csharp
float Zoom { get; init; }
```

### OffsetH

```csharp
float OffsetH { get; init; }
```

### OffsetV

```csharp
float OffsetV { get; init; }
```

### Pitch

```csharp
float Pitch { get; init; }
```

### Yaw

```csharp
float Yaw { get; init; }
```

### Roll

```csharp
float Roll { get; init; }
```
