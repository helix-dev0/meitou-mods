# Samples

Static class in `VehicleFramework.Audio`

Recorded sounds for a mod's own voices: reading a WAV file into mono samples and playing them once. Nothing here touches the game beyond `ISampleStream`, so a voice built on it can be tried from a tool as well.

## Methods

### ReadWav

```csharp
static (float[], int) ReadWav(string path)
```

Reads a WAV file: PCM 16-bit or 32-bit float, any rate, mono or more channels (mixed down to the mean of them).

### ParseWav

```csharp
static (float[], int) ParseWav(ReadOnlySpan<byte> file)
```

Reads the bytes of a WAV file as `ReadWav` does.

### Once

```csharp
static Func<int, IOneShot> Once(float[] pcm, int pcmRate)
```

`pcm` (mono, recorded at `pcmRate`) as a voice that plays it once, resampled (linearly) to the rate it is made for, then silence: for `HornDefinition.Voice`, `BlastDefinition.Voice` and `VehicleDefinition.BreakVoice`. The array is not copied: leave it alone.

### Resample

```csharp
static float[] Resample(float[] pcm, int from, int to)
```

`pcm` at `from` as it sounds at `to` (same duration), by linear interpolation.
