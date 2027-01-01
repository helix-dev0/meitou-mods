# MechanismSoundDefinition

Record in `VehicleFramework.Vehicles`

A weapon's mechanism as it is heard ([`WeaponDefinition.Mechanism`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)), the framework's synthesized sounds: a round sliding home and locking, and an electric motor's hum at `MotorHz`.

## Properties

### MotorHz

```csharp
float MotorHz { get; init; }
```

### Size

```csharp
float Size { get; init; }
```

The size of what is loaded as heard (1: a light rocket; more is heavier and slower).

### VolumeDb

```csharp
float VolumeDb { get; init; }
```

How loud they are (dB over the framework's level) and how far they are heard (units).

### Reach

```csharp
float Reach { get; init; }
```
