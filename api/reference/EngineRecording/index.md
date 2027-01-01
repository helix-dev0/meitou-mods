# EngineRecording

Record struct in `VehicleFramework.Audio`

A recording of an engine running steadily at one speed: `Pcm` (mono, at `PcmRate`) is looped, so it should be a whole number of the engine's turns and start and end alike.

## Constructor

```csharp
EngineRecording(float[] Pcm, int PcmRate, float Rpm)
```

## Properties

### Pcm

```csharp
float[] Pcm { get; init; }
```

### PcmRate

```csharp
int PcmRate { get; init; }
```

### Rpm

```csharp
float Rpm { get; init; }
```
