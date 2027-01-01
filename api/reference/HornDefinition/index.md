# HornDefinition

Record in `VehicleFramework.Vehicles`

How a vehicle's horn sounds: a beep of two buzzing notes, `Pitch` and `Pitch` times `Interval`, each with `Harmonics` harmonics; its loudness and how far it is heard. The default is a car's twin horn.

## Properties

### Pitch

```csharp
float Pitch { get; init; }
```

The lower note (Hz): a ship's horn low, a small car's high.

### Interval

```csharp
float Interval { get; init; }
```

The upper note over the lower (1: one note; 1.25 a major third, as a car's twin horn; 1.5 a fifth).

### Harmonics

```csharp
int Harmonics { get; init; }
```

How many harmonics each note has (the k-th at 1 / k): more is brassier, fewer purer (1: a sine).

### Voice

```csharp
Func<int, IOneShot>? Voice { get; init; }
```

The mod's own beep instead of the synthesizer's (null: the synthesizer), made for the sample rate it is given; silence once it is over ([`Samples.Once`](https://helix-dev0.github.io/meitou-mods/api/reference/Samples/) for a recorded one).

### VolumeDb

```csharp
float VolumeDb { get; init; }
```

Its loudness against the synthesizer's level (dB; 0 as made).

### Reach

```csharp
float Reach { get; init; }
```

How far it is heard (units; full at the vehicle, falling linearly to silence there).
