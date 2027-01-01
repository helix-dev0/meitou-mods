# SetFuelTap

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Switches one of a vehicle's fuel slot's tank's switches on or off (Use only on a regular tank) ([`FuelTap`](https://helix-dev0.github.io/meitou-mods/api/reference/FuelTap/), `Taps`), or a built-in tank's (`Slot` its key, `built-in-0`..., `BuiltInTaps`): its Fuel tab's tick buttons, the console's `vehicle tap`. Taken while paused too.

## Constructor

```csharp
SetFuelTap(VehicleId Vehicle, string Slot, FuelSwitch Switch, bool On)
```

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; init; }
```

### Slot

```csharp
string Slot { get; init; }
```

### Switch

```csharp
FuelSwitch Switch { get; init; }
```

### On

```csharp
bool On { get; init; }
```
