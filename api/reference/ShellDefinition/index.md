# ShellDefinition

Record in `VehicleFramework.Vehicles`

A projectile of the framework's own that flies an arc and bursts (`VehicleShells`): a weapon launches it at a point ([`WeaponTick.Launch`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)), it leaves at `Elevation` at the speed that brings it there (off by its [`LaunchError`](https://helix-dev0.github.io/meitou-mods/api/reference/LaunchError/)), falls by `Gravity` and bursts where its path meets a building or the ground, or when its `Lifetime` is over, as a small blast (`Blast`). A weapon names the shells it may launch ([`WeaponDefinition.Shells`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)), which is how a save knows them by `Id`.

## Constructor

```csharp
ShellDefinition(string Id)
```

- `Id`: Its id, which a save names it by: prefixed by its mod, as content ids are.

## Properties

### Id

```csharp
string Id { get; init; }
```

Its id, which a save names it by: prefixed by its mod, as content ids are.

### Elevation

```csharp
float Elevation { get; init; }
```

The angle it leaves at (radians up from level, 0 to half pi exclusive): its speed is what brings it to its point at that angle.

### Gravity

```csharp
float Gravity { get; init; }
```

What pulls it down (units a second squared). The framework's figure, 15 m/s², makes a short artillery arc: at the default elevation a shot to 30 m lands in about 2 s, one to 150 m in about 4.5 s, topping out at about a quarter of its range.

### Lifetime

```csharp
float Lifetime { get; init; }
```

The seconds it flies at most: it bursts where it is then.

### Blast

```csharp
BlastDefinition Blast { get; init; }
```

Its burst: a blast at a point ([`BlastDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/BlastDefinition/): its reach, its damage at the point by kind falling off to its reach, the parts it is shared over, the fling, the damage to vehicles and their push, its sound's level, reach and voice).

### FireSize

```csharp
float FireSize { get; init; }
```

The size of its burst as seen (the fireball's, 1: the smallest vehicle's) and as heard (the explosion's, 1: a car's).

### SoundSize

```csharp
float SoundSize { get; init; }
```

### Parts

```csharp
IReadOnlyList<VehiclePart> Parts { get; init; }
```

What is drawn of it in flight: its origin its place, +z along its flight.

### Trail

```csharp
string? Trail { get; init; }
```

The particle effect it trails in flight (a `.pu` system's name, kept emitting on it while it flies, its particles living out as their system says; null: none).

### TrailFrom

```csharp
Vector3 TrailFrom { get; init; }
```

Where the trail leaves it, in its own space (+z along its flight; its tail is behind its origin).

## Fields

### Warhead

```csharp
static readonly BlastDefinition Warhead
```

The burst's default: a rocket's warhead, felt to 3 m. Within its first metre (a third of its reach) it is whole: each body part takes 120 cut and 200 blunt (times 0.85 to 1.15) through its armour and toughness, past twice a human part's 100 health even at toughness 50 (times 1), so whoever stands there dies unless good heavy armour covers the part (high-grade heavy plate lets through 15% of the cut and 40% of the blunt: at most 113 a part, which downs but does not kill). It falls to a third at 2 m (heavy wounds) and a tenth at 3 m (light ones). Everybody it reaches is knocked off its feet for a moment and thrown away from it and up, by its share: about 6 m/s in the core (a flight of a few metres), 2 m/s at 2 m, and at the edge only enough to fall over. Between a real burst, which fells people where they stand, and a film's: decided by the owner.

## Methods

### Velocity

```csharp
Vector3? Velocity(Vector3 from, Vector3 to)
```

The velocity that takes it from `from` to `to` at its elevation, null when none does (the point is right above it, or higher than that elevation ever climbs to on its bearing).

### Velocity

```csharp
Vector3? Velocity(Vector3 from, Vector3 to, LaunchError error)
```

`Velocity` launched off by `error`: its speed by its share, its bearing turned and its elevation raised by its angles.

### FlightSeconds

```csharp
float? FlightSeconds(Vector3 from, Vector3 to)
```

The seconds it flies from `from` to `to`, as `Velocity` sends it (null: it does not get there).
