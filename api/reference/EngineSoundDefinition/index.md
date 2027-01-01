# EngineSoundDefinition

Record in `VehicleFramework.Vehicles`

How a vehicle's engine sounds: the engine's speed at idle and flat out (rpm), which the host's engine synthesizer runs between by the throttle and the speed, which engine it sounds like, whether a turbocharger is heard over it, how much louder or softer than the synthesizer's level it is heard (dB) and how far.

## Constructor

```csharp
EngineSoundDefinition(float IdleRpm, float MaxRpm)
```

## Properties

### IdleRpm

```csharp
float IdleRpm { get; init; }
```

### MaxRpm

```csharp
float MaxRpm { get; init; }
```

### Kind

```csharp
EngineKind Kind { get; init; }
```

The engine it sounds like.

### Tone

```csharp
EngineTone? Tone { get; init; }
```

The synthesizer's settings instead of `Kind`'s (null: the kind's): a mod's own engine, made from scratch or from a kind's ([`EngineTone.For`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineTone/)`with { ... }`).

### Voice

```csharp
Func<int, IEngineVoice>? Voice { get; init; }
```

The mod's own sound instead of the synthesizer's (null: the synthesizer), made for the sample rate it is given: generated, or recorded ([`SampledEngine`](https://helix-dev0.github.io/meitou-mods/api/reference/SampledEngine/)).

### Turbo

```csharp
bool Turbo { get; init; }
```

Whether a turbocharger is heard over it: a whistle that spins up with the engine, loudest at the top of its speed under load.

### VolumeDb

```csharp
float VolumeDb { get; init; }
```

Its loudness against the synthesizer's level (dB; 0 as made).

### Reach

```csharp
float Reach { get; init; }
```

How far it is heard (units; full at the vehicle, falling linearly to silence there): a big engine carries farther.
