# VehicleMotionSource

Class in `VehicleFramework.Vehicles`, a `ITickSystem`, `ISnapshotSource`

Publishes the motions of a server's vehicles ([`VehicleMotions`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleMotions/)): a system of its own, since a system publishes one extra. Nothing outside a server. It holds no state.

## Methods

### Publish

```csharp
object? Publish(World world)
```
