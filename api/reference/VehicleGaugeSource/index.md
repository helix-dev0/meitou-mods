# VehicleGaugeSource

Class in `VehicleFramework.Vehicles`, a `ITickSystem`, `ISnapshotSource`

Publishes the gauges of a server's vehicles ([`VehicleGauges`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleGauges/)): the same ones until a second of ticks has passed, or until the vehicles or what one is fitted with have changed, so that a refitted one is right at once. Nothing outside a server. It holds no state of the world's.

## Methods

### Publish

```csharp
object? Publish(World world)
```
