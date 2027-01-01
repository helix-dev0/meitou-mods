# RotorSoundDefinition

Record in `VehicleFramework.Vehicles`

How an air vehicle's rotor sounds: its blades' beat on top of the engine sound.

## Properties

### Blades

```csharp
int Blades { get; init; }
```

The blades of the rotor heard and its turns a minute when up to speed (the beat is their product).

### Rpm

```csharp
float Rpm { get; init; }
```

### VolumeDb

```csharp
float VolumeDb { get; init; }
```

Its loudness (dB on top of the mix) and how far it is heard (units, as an engine sound's).

### Reach

```csharp
float Reach { get; init; }
```

### Tone

```csharp
RotorTone? Tone { get; init; }
```

What its beat is made of (null: the default, a light machine's).

### Voice

```csharp
Func<int, IRotorVoice>? Voice { get; init; }
```

The mod's own sound instead of the synthesizer's (null: the synthesizer), made for the sample rate it is given.
