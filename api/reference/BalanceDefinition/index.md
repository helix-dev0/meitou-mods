# BalanceDefinition

Record in `VehicleFramework.Vehicles`

A ground vehicle on wheels in one line (a motorcycle, a bicycle), which nothing but its rider keeps upright: the rider leans it into its turns and brings it back from what pushes it over, as far as `Hold` goes; past that it tips, and past `FallTilt` it is down: its riders are thrown and it lies on its side until somebody takes a seat, which stands it up again. Left standing by a rider who got out, it stays upright (its stand). It is meant to fall more than a car does, that is its price (decided by the user), but nine in ten should drive 10 km of rough ground.

## Properties

### MaxLean

```csharp
float MaxLean { get; init; }
```

The furthest its rider leans it into a turn (radians from upright; the steering turns no further at speed than this lean holds).

### Hold

```csharp
float Hold { get; init; }
```

How far off its balance its rider still brings it back (radians): the rider's push is what holds its weight leaning that far.

### FeetSpeed

```csharp
float FeetSpeed { get; init; }
```

The speed under which its rider's feet help hold it (units per second), and how many times the hold they make it standing (evenly less up to that speed): at a crawl it is not tipped by what tips it at speed, where only its steering saves it.

### FeetHold

```csharp
float FeetHold { get; init; }
```

### FallTilt

```csharp
float FallTilt { get; init; }
```

The tilt past which it is down (radians off upright, 65 degrees; decided by the user: a rider holds on tight). At 50 its rider was thrown from leans it comes back from, and the body, not on its side yet, rocked back upright without them.

### Frequency

```csharp
float Frequency { get; init; }
```

How quickly its rider leans it (Hz): the lean follows the one wanted at this many turns of what it lacks a second.

### SafeSpeed

```csharp
float SafeSpeed { get; init; }
```

The speeds (units per second) under which a fall does not hurt its riders, and at which it does the crashes' full blunt damage ([`CrashDefinition.RiderBlunt`](https://helix-dev0.github.io/meitou-mods/api/reference/CrashDefinition/); more past it).

### HurtSpeed

```csharp
float HurtSpeed { get; init; }
```
