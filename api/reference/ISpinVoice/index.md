# ISpinVoice

Interface in `VehicleFramework.Audio`, a `ISampleStream`

A spinning weapon's sound a mod makes itself ([`SpinSoundDefinition.Voice`](https://helix-dev0.github.io/meitou-mods/api/reference/SpinSoundDefinition/)); threads as [`IEngineVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/IEngineVoice/).

## Properties

### Spin

```csharp
float Spin { set; }
```

Its spin now, 0 (standing) to 1 (full).

### Rate

```csharp
float Rate { set; }
```

The shots a second it fires now (0: it does not fire).
