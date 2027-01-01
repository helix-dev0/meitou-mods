# IVehicleWeapon

Interface in `VehicleFramework.Vehicles`

What a weapon does. One object serves every weapon of its definition: what it keeps of one lies in [`WeaponTick.Memory`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/). Simulation code: deterministic (its randomness from [`WeaponTick.Roll`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)), reading nothing of the display.

## Methods

### Facts

```csharp
WeaponFacts Facts(WeaponTick tick)
```

What it is like now, asked each tick its station is worked, before the station takes its target and aims.

### Work

```csharp
void Work(WeaponTick tick)
```

One tick of a worked station, after it aimed: reload, and shoot when it wants to ([`WeaponTick.Bears`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)).

### Unworked

```csharp
void Unworked(Span<float> memory, float seconds)
```

One tick of a weapon nobody works (no operator, no electricity, disarmed, a wreck) for its own `memory`: what runs down by itself (a spin). Nothing by default.

### Takes

```csharp
bool Takes(WeaponTick tick, int target)
```

Whether it would shoot at the character in slot `target` once it bears, beyond reach and aim (a launcher's crowd rule): the question its operator's shared choice of target asks of each candidate ([`StationTick.CanBear`](https://helix-dev0.github.io/meitou-mods/api/reference/StationTick/)). True by default.

### Look

```csharp
WeaponLook Look(ReadOnlySpan<float> memory)
```

What the display shows of it ([`WeaponLook`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/)), from its own numbers. At rest by default.
