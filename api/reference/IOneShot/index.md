# IOneShot

Interface in `VehicleFramework.Audio`, a `ISampleStream`

A sound a mod makes itself that is played once (a horn's beep, a breakdown, an explosion): it says how long it lasts, and reads as silence after that. Threads as [`IEngineVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/IEngineVoice/).

## Properties

### Seconds

```csharp
float Seconds { get; }
```

How long it sounds (seconds).
