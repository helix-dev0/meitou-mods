# SampledEngine

Class in `VehicleFramework.Audio`, a `IEngineVoice`, `ISampleStream`

An engine voice (`EngineSoundDefinition.Voice`) that loops recordings of the engine: each at the speed it was made at, played faster or slower to follow the engine's speed, and louder with its load. Simplifications: the pitch follows the speed exactly, so the recording's timbre shifts with it as a tape's would (a formant does not stay put); a loop is not smoothed at its seam, so the recording must loop cleanly; with several recordings the two nearest the speed are crossfaded linearly in rpm, beyond the lowest and the highest the nearest one alone is stretched; the load changes only the level, from `IdleLevel` at no load to full; the speed and load glide a little to hide the host's steps. Resampling is linear.

## Constructor

```csharp
SampledEngine(int rate, IEnumerable<EngineRecording> recordings, float level = 1)
```

A voice made for `rate` from `recordings`, in any order (at least one, none empty, speeds above 0), `level` times as loud as they were recorded.

```csharp
SampledEngine(int rate, float[] pcm, int pcmRate, float rpm, float level = 1)
```

A voice of one recording.

## Properties

### Rpm

```csharp
float Rpm { set; }
```

### Load

```csharp
float Load { set; }
```

## Fields

### IdleLevel

```csharp
const float IdleLevel = 0.55
```

The level at no load, as a share of full load's.

## Methods

### Of

```csharp
static Func<int, IEngineVoice> Of(EngineRecording[] recordings)
```

The voice of recordings, for a definition: `Voice = SampledEngine.Of(recordings)`.

### Read

```csharp
void Read(Span<float> buffer)
```
