# VehicleGauges

Record in `VehicleFramework.Vehicles`

The gauges, the third snapshot extra a server sends: each vehicle's figures, which change all the time but need not be seen at once, and the light of day. Sent apart so that they go out at most once a second, and neither with every pose nor with the roster.

## Constructor

```csharp
VehicleGauges(IReadOnlyList<VehicleGauge> All, bool Night, float Daylight)
```

## Properties

### All

```csharp
IReadOnlyList<VehicleGauge> All { get; init; }
```

### Night

```csharp
bool Night { get; init; }
```

### Daylight

```csharp
float Daylight { get; init; }
```
