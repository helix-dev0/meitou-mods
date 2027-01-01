# CharacterImpacts

Record in `VehicleFramework.Vehicles`

How a vehicle's body meets characters: below `MinSpeed` of closing speed one no heavier than `HeavyMass` stops against them; faster, or heavier, they take the blunt and cut damage the hit's momentum gives, are knocked out and thrown by the body, the vehicle loses the momentum it gives them, and the driver is taken for their attacker.

## Properties

### MinSpeed

```csharp
float MinSpeed { get; init; }
```

The closing speed below which a vehicle no heavier than `HeavyMass` stops against a character instead of hitting it (units per second; 3 m/s).

### HeavyMass

```csharp
float HeavyMass { get; init; }
```

The mass (kg) past which no character stops the vehicle: one it closes on at any speed is hit (run over), as at `MinSpeed` at least. A hit hurts as one of a vehicle this heavy at most (a heavier one does not throw a character harder).

### Blunt

```csharp
float Blunt { get; init; }
```

The blunt damage of the reference hit (`ReferenceMomentum`); a hit's is this times its vehicle's mass times its closing speed over the reference's, shared over `Parts` body parts. Blunt damage is mostly stun, a share of it permanent (the race's `blunt permanent organ damage`).

### Cut

```csharp
float Cut { get; init; }
```

The cut damage of the reference hit, scaled and shared as `Blunt`: permanent, and it bleeds.

### Parts

```csharp
int Parts { get; init; }
```

How many body parts a hit spreads its damage over, each chosen as a blow chooses it.

### KnockOutSeconds

```csharp
float KnockOutSeconds { get; init; }
```

How long a hit character stays knocked out at least (seconds), when the damage did not already down it.

### Bounce

```csharp
float Bounce { get; init; }
```

How springy a hit is: a struck body part leaves the body at its speed there plus this share of the closing speed (0: it moves on with the body, 1: a perfectly elastic hit). The vehicle loses the momentum that throw takes.

### Lift

```csharp
float Lift { get; init; }
```

The upward speed a struck body part gets, as a share of the closing speed: the throw's lift.

## Fields

### ReferenceMomentum

```csharp
const float ReferenceMomentum = 100000
```

The momentum of the reference hit `Blunt` and `Cut` are given for: 1000 kg closing at 10 m/s (kg x units/s).
