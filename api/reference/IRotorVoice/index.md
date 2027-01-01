# IRotorVoice

Interface in `VehicleFramework.Audio`, a `ISampleStream`

A rotor's sound a mod makes itself ([`RotorSoundDefinition.Voice`](https://helix-dev0.github.io/meitou-mods/api/reference/RotorSoundDefinition/)); threads as [`IEngineVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/IEngineVoice/).

## Properties

### Speed

```csharp
float Speed { set; }
```

The rotor's speed now, 0 (standing) to 1 (full).

### Lift

```csharp
float Lift { set; }
```

The share of its full lift it makes now, 0 to 1.
