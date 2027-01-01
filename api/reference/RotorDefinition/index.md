# RotorDefinition

Record in `VehicleFramework.Vehicles`

A rotor drawn turning with an air vehicle: its mesh, its hub's place in the vehicle's space and the axis it turns about, at `Rpm` when up to speed.

## Constructor

```csharp
RotorDefinition(string Mesh, Vector3 Position, Vector3 Axis)
```

- `Mesh`: The rotor's mesh, its origin at the hub's middle.
- `Position`: Where its hub sits in the vehicle's space.
- `Axis`: The axis it turns about, in the vehicle's space (not normalised).

## Properties

### Mesh

```csharp
string Mesh { get; init; }
```

The rotor's mesh, its origin at the hub's middle.

### Position

```csharp
Vector3 Position { get; init; }
```

Where its hub sits in the vehicle's space.

### Axis

```csharp
Vector3 Axis { get; init; }
```

The axis it turns about, in the vehicle's space (not normalised).

### Rpm

```csharp
float Rpm { get; init; }
```

Its turns a minute when up to speed.

### Blades

```csharp
int Blades { get; init; }
```

How many blades it has, evenly round its hub (the drawing keeps a fast one's steps between frames under what would show it standing or turning backwards).

### Drive

```csharp
RotorDrive Drive { get; init; }
```

What turns it.
