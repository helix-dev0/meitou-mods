# FuelTap

Record struct in `VehicleFramework.Vehicles`

A tank's three switches, set by the player per vehicle (`Taps`): `Use`, the engine burns its fuel (a regular tank's only); `Gives`, workers may take its fuel for other tanks; `Takes`, workers refuel it. With both of the last two it is refuelled only with spare fuel and never from another tank with both (`FuelTanks`).

## Constructor

```csharp
FuelTap(bool Use, bool Gives, bool Takes)
```

## Properties

### Use

```csharp
bool Use { get; init; }
```

### Gives

```csharp
bool Gives { get; init; }
```

### Takes

```csharp
bool Takes { get; init; }
```
