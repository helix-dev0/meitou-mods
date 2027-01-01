# ShotSoundDefinition

Record in `VehicleFramework.Vehicles`

A shot's sound ([`WeaponDefinition.Sound`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)): the framework's synthesized gunshot for a gun of `Calibre`, or the mod's own voice.

## Properties

### Calibre

```csharp
float Calibre { get; init; }
```

The gun's size as it is heard: 1 a heavy machine gun, less a lighter and sharper one, more a cannon's deeper and longer shot.

### Kind

```csharp
ShotKind Kind { get; init; }
```

What the framework's sound is: a gun's report or a rocket's whoosh.

### VolumeDb

```csharp
float VolumeDb { get; init; }
```

How loud it is (dB over the framework's level) and how far it is heard (units).

### Reach

```csharp
float Reach { get; init; }
```

### Voice

```csharp
Func<int, IOneShot>? Voice { get; init; }
```

The mod's own sound for a shot (null: the framework's), made for each shot heard: given the sample rate.
