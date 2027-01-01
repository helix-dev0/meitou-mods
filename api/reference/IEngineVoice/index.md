# IEngineVoice

Interface in `VehicleFramework.Audio`, a `ISampleStream`

An engine's sound a mod makes itself ([`EngineSoundDefinition.Voice`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineSoundDefinition/)). `Read` runs on the audio thread (mono); the host sets the speed and the load from its own thread, so keep them in plain fields.

## Properties

### Rpm

```csharp
float Rpm { set; }
```

The engine's speed now (rpm, between the definition's idle and top).

### Load

```csharp
float Load { set; }
```

How hard it works now, 0 (coasting) to 1 (full throttle).
