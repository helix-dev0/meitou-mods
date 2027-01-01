# HullRoom

Static class in `VehicleFramework.Vehicles`

How much room a hull has round it (`Room`): how far its body box moves to either side, ahead, astern and down (counted `DownShare` times: a hull heaves far less than it rolls and pitches its ends) before it meets the ground, a building or another vehicle, within `Open`. Looked at in the tick every `Every` ticks (not saved: a load looks again): a hull takes the sea's waves only as far as it allows (`HullSea`), so it lies calm beside a pier, a shore or another hull.

## Methods

### Open

```csharp
static float Open(VehicleDefinition d)
```

The room a hull of `d` takes the open waves fully in (units).
