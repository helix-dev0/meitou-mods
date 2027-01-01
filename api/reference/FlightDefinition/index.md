# FlightDefinition

Record in `VehicleFramework.Vehicles`

How an air vehicle flies. What lifts it is a rotor, unless it has `Gas`. A rotor's lift and climb come from its engine's power ([`VehicleDefinition.Power`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)), the rotor's size and its mass with its load, by the momentum theory of a hovering rotor, and it leans to move; a gas bag's come from its gas, it stays level and its engine only pushes it ([`GasLift`](https://helix-dev0.github.io/meitou-mods/api/reference/GasLift/)). The rest is how its pilot flies it, the same for both.

## Properties

### Gas

```csharp
GasLift? Gas { get; init; }
```

Gas that lifts it in place of a rotor (null: a rotor): an airship.

### RotorRadius

```csharp
float RotorRadius { get; init; }
```

The lifting rotor's radius (units): a larger disc lifts more with the same power.

### Sweep

```csharp
float Sweep { get; }
```

The radius round its `Hub` it keeps clear of everything as it flies, turns and lands (units): its rotor's, or its gas bag's.

### Efficiency

```csharp
float Efficiency { get; init; }
```

The share of the engine's power that becomes lift (the rotor's figure of merit, the tail rotor's and the gears' losses taken out).

### CruiseHeight

```csharp
float CruiseHeight { get; init; }
```

The height it flies at over the ground (units) until the player sets another ([`FlightHeights`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightHeights/)), and the least it keeps over anything standing on the ground (buildings, trees, rocks, other vehicles).

### Clearance

```csharp
float Clearance { get; init; }
```

### MaxTilt

```csharp
float MaxTilt { get; init; }
```

The most it leans to speed up, slow down and turn (radians), and the fastest its nose turns (radians per second).

### TurnRate

```csharp
float TurnRate { get; init; }
```

### MaxClimb

```csharp
float MaxClimb { get; init; }
```

The fastest it climbs whatever power it has to spare, the fastest it comes down, and how fast it comes down over the last stretch before its wheels touch (units per second).

### SinkRate

```csharp
float SinkRate { get; init; }
```

### DescentRate

```csharp
float DescentRate { get; init; }
```

The fastest it comes down onto its landing spot from high up (units per second): it starts down gently, comes to this while it has far to go, and slows again for the touch.

### Wade

```csharp
float Wade { get; init; }
```

How deep the water may be where it lands (units; 0: dry ground only): one on tall skids stands in a marsh's shallows, where dry ground is rare. Water does an air vehicle no harm.

### SpotSlope

```csharp
float SpotSlope { get; init; }
```

How far the ground it lands on may differ in height under it, as a share of its footprint's diagonal (its wheels and its body's corners): less for a long deck that should stand level.

### TouchRate

```csharp
float TouchRate { get; init; }
```

### SpoolSeconds

```csharp
float SpoolSeconds { get; init; }
```

The seconds its rotor takes to come up to speed before it lifts off, and to run down.

### Wander

```csharp
float Wander { get; init; }
```

How far it wanders round its line and its height so it does not hang still (units; 0: none): slow waves of its own.

### Gusts

```csharp
float Gusts { get; init; }
```

How hard the air knocks it about (units per second squared at its design mass; 0: still air): gusts that push it off its line and tip it, which its pilot only corrects after they are felt. A machine laden near what it can lift has less to answer with.

### Steadiness

```csharp
float Steadiness { get; init; }
```

How steadily it flies, 0 to 1: 0 is a machine cobbled together, thrown about by the air and swaying as its pilot corrects; toward 1 the gusts and its wandering go (by this share) and its attitude follows what the pilot asks more tightly (up to four times as fast), so it holds its place and its line. A mod sets it for the machine.

### Rotors

```csharp
IReadOnlyList<RotorDefinition> Rotors { get; init; }
```

The rotors drawn turning (none: nothing turns).

### Hub

```csharp
Vector3 Hub { get; init; }
```

The lifting rotor's hub in the vehicle's space: where the lift acts and the height its blades sweep at. A gas bag's: the middle of its underside (what stands lower may stand under it where it lands).

### Sound

```csharp
RotorSoundDefinition? Sound { get; init; }
```

How its blades sound (null: silent).

### LeastClimbRate

```csharp
float LeastClimbRate { get; }
```

The least climb it takes off with and counts on (units per second).

## Methods

### Thrust

```csharp
float Thrust(float watts)
```

The most the rotor lifts on `watts` of engine power, as a force in world units (kg units/s²): a hovering rotor's, the cube root of twice the air's density times its disc's area times the square of the power it turns into lift.

### HoverPower

```csharp
float HoverPower(float mass)
```

The engine power (watts) it takes to hover with `mass` kilograms.

### TakesOff

```csharp
bool TakesOff(float watts, float mass)
```

Whether it leaves the ground with `mass` kilograms on `watts`: lift to spare over the weight and the least climb. The one rule for the pilot (with the mass it has) and for the top speed (with the mass it is fitted for), so one that takes off always makes way.

### Climb

```csharp
float Climb(float watts, float mass)
```

How fast it climbs with `mass` kilograms on `watts` (units per second): the power left over from hovering lifts its weight, no faster than `MaxClimb`; 0 or less when it cannot hover. With gas: by the lift it has to spare ([`GasLift.Spare`](https://helix-dev0.github.io/meitou-mods/api/reference/GasLift/)).

### Lifts

```csharp
float Lifts(float watts)
```

The most that lifts it on `watts` of engine power, as a force in world units (kg units/s²): its rotor's `Thrust`, or what its gas carries whatever the power.

### Push

```csharp
float Push(float watts, float speed)
```

The most an airship's propeller pushes it at `speed` (units per second) on `watts`, as a force in world units: a standing propeller's (as `Thrust`, of its own disc), and no more than its power gives at that speed. 0 without gas.
