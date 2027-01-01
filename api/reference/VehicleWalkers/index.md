# VehicleWalkers

Class in `VehicleFramework.Vehicles`, a `ITickSystem`

The riders of walking seats ([`SeatDefinition.Walks`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatDefinition/)) put at their places before the tick's animation, each in its own partition: the animation plays a character's gait for the way it moved in the tick, and one put there after it (as the seated are, [`VehicleSystem`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/)'s step) would stand still to it. They are a tick behind their vehicle's body for it.

## Methods

### Schedule

```csharp
void Schedule(World world)
```

### Act

```csharp
void Act(World world, Partition partition, EffectBuffer effects)
```

Puts the partition's walkers at their places (`Walk`).
