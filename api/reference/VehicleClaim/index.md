# VehicleClaim

Class in `VehicleFramework.Vehicles`

A mod's hold on a vehicle ([`VehicleSystem.Claim`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)): its driver goes where the mod says, and the combat AI leaves it alone (its gunners fight as ever). Who has a vehicle (user): the player's order before a mod, a mod before the combat AI; so any order of the player's ends the claim, and so does a vehicle that can't go on. Every call says whether the claim still holds; once it doesn't, they do nothing.

While it holds the crew stays aboard, as on a move order, and the player's speed limit is kept. A claim not used for `LapseSeconds` ends by itself, but for one on its way by `DriveTo`: the engine stops a mod's system that throws for good, and its vehicle must not go on forever. However a claim ends, the vehicle stops, unless it has a new order.

Serial phases only. Not saved, as no driver's route is: after a load the mod claims the vehicle again, by its id, which stays.

## Properties

### Vehicle

```csharp
VehicleId Vehicle { get; }
```

The vehicle claimed.

### Ended

```csharp
ClaimEnd Ended { get; }
```

Why the claim ended ([`ClaimEnd.None`](https://helix-dev0.github.io/meitou-mods/api/reference/ClaimEnd/): it holds).

### Driving

```csharp
bool Driving { get; }
```

Whether it is still on its way by `DriveTo`, the search for that way included. False once it got there or gave up: where it stands tells which.

## Fields

### LapseSeconds

```csharp
const float LapseSeconds = 1
```

How long a claim holds without being used (seconds of game time).

## Methods

### Steer

```csharp
bool Steer(Vector3 point, float speed, bool reverse = false, float? height = null)
```

Drives it straight at `point` at `speed` (units per second, 10 units a metre; its definition's top speed or more: all it makes; 0: it stands), backing with `reverse`. No way is searched and nothing is gone round but other vehicles; it slows for a turn and for rough ground. An aircraft flies at `height` over the ground (units; null: the height the player set), taking off for it, and never backs. Holds until the next call: a mod that steers does it every tick.

### DriveTo

```csharp
bool DriveTo(Vector3 goal)
```

Sends it to `goal` as a click of the player's does: its way is searched, it drives round what stands there, onto decks too, and an aircraft lands or hovers there by its flight mode. Given once; the same goal again only keeps the claim, also when the vehicle got there or gave up (`Driving`): after a `Stop` it sets off again.

### Stop

```csharp
bool Stop()
```

Stops it where it is (an aircraft hovers), the claim still held.

### Release

```csharp
void Release()
```

Gives it up: it stops, free for the player and the combat AI.
