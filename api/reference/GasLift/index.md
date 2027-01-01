# GasLift

Record in `VehicleFramework.Vehicles`

Gas that lifts an air vehicle in place of a rotor: an airship. It carries `Lift` whatever its engine does, stays level, is pushed along its nose by a propeller (forward and back) and turned by another, and makes no way sideways: its nose leads wherever it goes. With nobody at its controls it hangs where it is; broken, its gas leaks and it sinks; only a destroyed one falls.

## Constructor

```csharp
GasLift(float Lift)
```

- `Lift`: What the gas carries at most (kg): the vehicle with everything aboard.

## Properties

### Lift

```csharp
float Lift { get; init; }
```

What the gas carries at most (kg): the vehicle with everything aboard.

### Spare

```csharp
float Spare { get; init; }
```

The lift left over its mass (kg) with which it climbs at [`FlightDefinition.MaxClimb`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/); with less, slower in proportion.

### Radius

```csharp
float Radius { get; init; }
```

Half the gas bag's length (units): the circle it sweeps as it turns ([`FlightDefinition.Sweep`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/)).

### PropellerRadius

```csharp
float PropellerRadius { get; init; }
```

The radius of the propeller that pushes it (units): a larger one pushes harder from rest with the same power.

### Astern

```csharp
float Astern { get; init; }
```

The share of its propeller's push it has backwards: backing, and braking from way ahead, for which the propeller is turned the other way at once (way backwards is braked with the whole push).

### LeakSink

```csharp
float LeakSink { get; init; }
```

How fast a broken one comes down as its gas leaks (units per second), all the way to the ground.

### Keel

```csharp
float Keel { get; init; }
```

How fast the air takes its drift across its length (per second): its long side holds it as a keel does a hull, so it goes where its nose points and slips out only a little in a turn.
