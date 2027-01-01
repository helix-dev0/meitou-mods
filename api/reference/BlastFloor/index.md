# BlastFloor

Class in `VehicleFramework.Vehicles`

The terrain's heights round a blast (the bed under water), sampled once on a square grid: the display has no ground to ask, and the debris must land on it.

## Constructor

```csharp
BlastFloor(float x, float z, Func<float, float, float> height)
```

The heights round (`x`, `z`) as `height` gives them.

## Methods

### At

```csharp
float At(float x, float z)
```

The ground's height at a point (the grid's edge beyond it).
