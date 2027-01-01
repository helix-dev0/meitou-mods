# VehicleLight

Record in `VehicleFramework.Vehicles`

A fixed lamp of a vehicle: a spot at `Position` of the vehicle's space shining along `Direction`, drawn as the game's outdoor lamps are (only at night), while the vehicle's lights are on auto and its driver sits in it. The defaults are a car's headlamp.

## Constructor

```csharp
VehicleLight(Vector3 Position, Vector3 Direction)
```

- `Position`: Where the light comes from, in the vehicle's space: a little ahead of the lamp's glass, so the lamp's own mesh casts no shadow over it.
- `Direction`: The way it shines, in the vehicle's space (not normalised).

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

Where the light comes from, in the vehicle's space: a little ahead of the lamp's glass, so the lamp's own mesh casts no shadow over it.

### Direction

```csharp
Vector3 Direction { get; init; }
```

The way it shines, in the vehicle's space (not normalised).

### Colour

```csharp
Vector3 Colour { get; init; }
```

Its colour (each channel 0 to 1), as a LIGHT record's `diffuse`: a warm white.

### Brightness

```csharp
float Brightness { get; init; }
```

Its power, as a LIGHT record's `brightness` (the game's lamps: 0.2 to 1).

### Radius

```csharp
float Radius { get; init; }
```

How far it reaches (units).

### Inner

```csharp
float Inner { get; init; }
```

The full angles of its cone's bright core and of its edge (radians).

### Outer

```csharp
float Outer { get; init; }
```

### Falloff

```csharp
float Falloff { get; init; }
```

How the light falls off from the core to the edge (1 linear, above 1 soft, below 1 hard).

### Draw

```csharp
float Draw { get; init; }
```

The electricity it draws while it shines, in the game's power units (a lamp building's `power output`, positive; 0: none, an oil lantern). A vehicle's lamps that draw any shine only while its engine supplies them (`VehicleElectrics`).
