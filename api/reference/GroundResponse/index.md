# GroundResponse

Class in `VehicleFramework.Vehicles`

How each ground type slows and holds a vehicle's wheels. The original has no vehicles and its ground types only pick the footstep sounds, so these numbers are Meitou's (engine choice): rolling resistance and tyre grip of road tyres on each surface.

## Constructor

```csharp
GroundResponse(IReadOnlyList<GroundGrip> byType)
```

A table from one value per ground type, in `GroundType` order (Sand .. Dirt).

## Properties

### Default

```csharp
static GroundResponse Default { get; }
```

Road tyres: soft sand costs the most, concrete and metal floors roll freely. The original's Mud and Snow are mostly dry ground: its biomes type cracked mud flats, tar flats and gritty mud rock as Mud and ash slopes as Snow (the Ashlands' floor, its type 9, is taken as Snow too: `AshGround`), so they hold as hard earth and ash.

### Item

```csharp
GroundGrip this[GroundType type] { get; }
```

The values for `type` (an unknown type counts as dirt).

## Fields

### Count

```csharp
const int Count = 9
```
