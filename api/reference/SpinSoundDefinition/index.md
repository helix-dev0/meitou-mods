# SpinSoundDefinition

Record in `VehicleFramework.Vehicles`

A spinning weapon's continuous sound ([`WeaponDefinition.SpinSound`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)): the framework's synthesized motor and firing buzz, or the mod's own voice ([`ISpinVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/ISpinVoice/)).

## Properties

### MotorHz

```csharp
float MotorHz { get; init; }
```

The motor's whine at full spin (Hz): it rises from a growl with the spin.

### Calibre

```csharp
float Calibre { get; init; }
```

The size of its shots as heard (as [`ShotSoundDefinition.Calibre`](https://helix-dev0.github.io/meitou-mods/api/reference/ShotSoundDefinition/); a rotary gun's smaller rounds are under 1).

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
Func<int, ISpinVoice>? Voice { get; init; }
```

The mod's own sound (null: the framework's), made when the weapon starts to be heard: given the sample rate.
