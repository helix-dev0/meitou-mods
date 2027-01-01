# IVehicleListener

Interface in `VehicleFramework.Vehicles`

What a mod is told about the vehicles ([`VehicleFrameworkMod.AddListener`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/)): every method is called inside the simulation's tick, on its serial phase, right after the thing happened. A listener is part of the simulation: it must be deterministic (no wall clock, no unseeded randomness, nothing from the display) and whatever it keeps must be saved and hashed by its mod. It may read the world and the vehicles ([`VehicleSystem.View`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)) and give orders through the system it is handed. A vehicle it spawns or removes comes or goes once the vehicles' step or commands under way are done, in the same tick ([`VehicleSystem.Spawn`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/), [`VehicleSystem.Remove`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)): until then the one is not found by its id and the other is still there.

## Methods

### Spawned

```csharp
void Spawned(World world, VehicleSystem vehicles, VehicleId vehicle)
```

A vehicle was put in the world (not one read from a save).

### Removed

```csharp
void Removed(World world, VehicleSystem vehicles, VehicleId vehicle)
```

A vehicle is about to be taken out of the world.

### Boarded

```csharp
void Boarded(World world, VehicleSystem vehicles, VehicleId vehicle, CharacterId character, int seat)
```

A character took a seat.

### Left

```csharp
void Left(World world, VehicleSystem vehicles, VehicleId vehicle, CharacterId character, int seat)
```

A character left its seat: it got out, was thrown out or was taken out.

### Taken

```csharp
void Taken(World world, VehicleSystem vehicles, VehicleId vehicle, int from, int to, CharacterId by)
```

On a server a vehicle changed hands without its owners giving it: `from` used it and `to` does now (their places in the world's faction list), a theft or a taking back; `by` names who did it (`None`: a mod that named nobody).

### Damaging

```csharp
void Damaging(World world, VehicleSystem vehicles, VehicleId vehicle, ref PendingDamage damage)
```

A vehicle is about to lose health: the listener may set [`PendingDamage.Amount`](https://helix-dev0.github.io/meitou-mods/api/reference/PendingDamage/), to less (armour) or more; at 0 nothing happens. Each sees what those before it left; what one that throws or leaves a bad amount did is undone. A fire, water and a foot on the vehicle ask every tick, for a little each time.

### Damaged

```csharp
void Damaged(World world, VehicleSystem vehicles, VehicleId vehicle, float damage)
```

A vehicle lost health: `damage` of its definition's health points, whatever the cause (a crash, a blow, its own breakdown).

### Broke

```csharp
void Broke(World world, VehicleSystem vehicles, VehicleId vehicle)
```

A vehicle broke down (its health fell under what it works with).

### Repaired

```csharp
void Repaired(World world, VehicleSystem vehicles, VehicleId vehicle)
```

A broken vehicle works again.

### Destroyed

```csharp
void Destroyed(World world, VehicleSystem vehicles, VehicleId vehicle)
```

A vehicle was destroyed: a wreck from now on.
