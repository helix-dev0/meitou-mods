# RampExtension

Record in `VehicleFramework.Vehicles`

A sliding plate's two telescoping sections as drawn ([`RampDefinition.Extension`](https://helix-dev0.github.io/meitou-mods/api/reference/RampDefinition/)): the outer one at the free edge ([`RampDefinition.Mesh`](https://helix-dev0.github.io/meitou-mods/api/reference/RampDefinition/), `OuterLength` long) and the inner one (`Mesh`, the rest of the ramp's length and the `Overlap`) under it. Both slide out together until the inner one is out of the slot, then the outer one goes on alone. Drawn only: the simulated plate is one box.

## Constructor

```csharp
RampExtension(string Mesh, float OuterLength)
```

- `Mesh`: The inner section's mesh, as the ramp's (its origin on its hinge-side end's middle, top surface, lying along -z).
- `OuterLength`: The outer section's length (units).

## Properties

### Mesh

```csharp
string Mesh { get; init; }
```

The inner section's mesh, as the ramp's (its origin on its hinge-side end's middle, top surface, lying along -z).

### OuterLength

```csharp
float OuterLength { get; init; }
```

The outer section's length (units).

### Overlap

```csharp
float Overlap { get; init; }
```

How far the sections overlap fully out (units).

### Drop

```csharp
float Drop { get; init; }
```

How far under the outer section the inner one is drawn (units).

## Methods

### InnerLength

```csharp
float InnerLength(float length)
```

The inner section's length for a ramp `length` long.

### Sections

```csharp
((float, float), (float, float)) Sections(float extended, float length)
```

Each section's hinge-side end and its free end, as distances from the hinge out along the plate (negative: inside the slot), for the plate slid `extended` out (0 to `length`): the outer's free end at `extended`; the inner's with it until the inner is fully out, then its hinge-side end at the hinge.
