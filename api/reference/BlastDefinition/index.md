# BlastDefinition

Record in `VehicleFramework.Vehicles`

A destroyed vehicle's explosion, or a shell's burst (`VehicleBlasts`, [`ShellDefinition.Blast`](https://helix-dev0.github.io/meitou-mods/api/reference/ShellDefinition/)). What it does at a distance is its share there (`Share`): the damage, the throw and the push are each scaled by it.

## Properties

### Impulse

```csharp
float Impulse { get; init; }
```

The push on the body of a vehicle of one tonne (N·s, times 0.7 to 1.3), and the most speed it gives a body (m/s). A bigger vehicle has more to blow up, but not by its whole mass: the push grows with the square root of the mass (`Push`), so the speed it gives falls with it. A car of 1.2 t leaves the ground at 8 m/s, a truck of 4 t at 4.5, a barge of 130 t is bumped at 0.8.

### MaxSpeed

```csharp
float MaxSpeed { get; init; }
```

### Reach

```csharp
float Reach { get; init; }
```

How far from the blast's point it is felt (units): all of it at the point, nothing from here on.

### Blunt

```csharp
float Blunt { get; init; }
```

The damage to a rider, or to a body at the blast's point (each times 1 ± `Variation`), and the body parts it is shared over (with `Engulfs`, what each part takes).

### Cut

```csharp
float Cut { get; init; }
```

### Parts

```csharp
int Parts { get; init; }
```

### Variation

```csharp
float Variation { get; init; }
```

How far each kind of damage is rolled off its figure either way (a share: 0.5 is 0.5 to 1.5 times it).

### Engulfs

```csharp
bool Engulfs { get; init; }
```

Whether it strikes every body part with its whole `Cut` and `Blunt`, each part through the armour that covers it and the character's toughness as a bolt's hit goes; else it shares them over `Parts` parts chosen as a blow chooses them, bare of armour and toughness (a vehicle's explosion, as ever).

### Core

```csharp
float Core { get; init; }
```

Its profile over its `Reach`: the share of the reach within which it is felt whole, and its share at the reach itself (`Share`). Both 0: (1 - d / reach)², a vehicle's explosion as ever.

### Edge

```csharp
float Edge { get; init; }
```

### KnockOutShare

```csharp
float KnockOutShare { get; init; }
```

The least share that knocks a bystander out (and so throws it, `Fling`); one further out is only hurt, and thrown only if that downs it. 0: everyone it reaches.

### Fling

```csharp
float Fling { get; init; }
```

The speed a rider is thrown at (units per second, times 0.7 to 1.3), and one at the point (by its share further out).

### Damage

```csharp
float Damage { get; init; }
```

The damage to another vehicle at the blast's point.

### Area

```csharp
float Area { get; init; }
```

The footprint (width x length, square units) a blast stands for, and the most blasts of one vehicle: a big one blows up several times in quick succession, over its body (`Count`).

### Most

```csharp
int Most { get; init; }
```

### VolumeDb

```csharp
float VolumeDb { get; init; }
```

The sound's level (dB) and how far it is heard (units).

### HeardTo

```csharp
float HeardTo { get; init; }
```

### Voice

```csharp
Func<int, IOneShot>? Voice { get; init; }
```

The mod's own explosion instead of the synthesizer's (null: the synthesizer), made for the sample rate it is given; silence once it is over.

## Methods

### Push

```csharp
float Push(float mass)
```

The push (N·s) of a vehicle of `mass` kg.

### Share

```csharp
float Share(float distance)
```

Its share at `distance` (units) from its point: 1 within `Core` of its reach, falling as a square to `Edge` at the reach, nothing beyond.

### Count

```csharp
int Count(Vector3 size)
```

How many times a body of `size` blows up: its footprint over `Area`, rounded, 1 to `Most`.
