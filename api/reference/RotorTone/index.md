# RotorTone

Record in `VehicleFramework.Audio`

What a rotor's beat is made of: the defaults are a light machine's soft beat; a heavy two-blader's whop is a lower thump that kicks (`Punch`), a brighter, louder slap and some `Drive`. The defaults are settled by ear: every try at a heavier, punchier one was rejected.

## Properties

### ThumpLow

```csharp
float ThumpLow { get; init; }
```

The thump's tone at no and at full lift (Hz).

### ThumpHigh

```csharp
float ThumpHigh { get; init; }
```

### Thump

```csharp
float Thump { get; init; }
```

The shares of the thump, the slap (the blade's crack of noise) and the rush of air.

### Slap

```csharp
float Slap { get; init; }
```

### Rush

```csharp
float Rush { get; init; }
```

### SlapHz

```csharp
float SlapHz { get; init; }
```

Up to where the slap's noise reaches (Hz): higher is a sharper crack.

### Decay

```csharp
float Decay { get; init; }
```

How fast a pass dies away (per second, at no lift; under full lift 8 slower): lower rings longer into the next pass.

### Attack

```csharp
float Attack { get; init; }
```

The seconds the thump takes to come in (0: at once, with a click's worth of rumble under it and of brightness over it).

### Punch

```csharp
float Punch { get; init; }
```

The thump's kick: it starts this many octaves over its tone and falls to it within `PunchSeconds`, as a drum's does (0: a steady tone).

### PunchSeconds

```csharp
float PunchSeconds { get; init; }
```

### Pulse

```csharp
float Pulse { get; init; }
```

The punch on top of the thump (what a recorded two-blader's beat is made of): in each pass one short clean pulse, a tone of `PulseHz` that starts `PulseFall` octaves up and falls to it within `PulseSeconds`, comes in over `PulseAttack` and dies at `PulseDecay` a second. Its share; 0: none.

### PulseHz

```csharp
float PulseHz { get; init; }
```

### PulseDecay

```csharp
float PulseDecay { get; init; }
```

### PulseAttack

```csharp
float PulseAttack { get; init; }
```

### PulseSeconds

```csharp
float PulseSeconds { get; init; }
```

### PulseFall

```csharp
float PulseFall { get; init; }
```

The octaves the pulse starts over its tone.

### Knock

```csharp
float Knock { get; init; }
```

A second, higher note in each pass (its share, its tone in Hz and how fast it dies away a second): the blade's crack as a note instead of noise. 0: none.

### KnockHz

```csharp
float KnockHz { get; init; }
```

### KnockDecay

```csharp
float KnockDecay { get; init; }
```

### Rumble

```csharp
float Rumble { get; init; }
```

A steady low rumble under the beat (its share): tones at twice and three times the beat. 0: none.

### Tail

```csharp
float Tail { get; init; }
```

The tail rotor's whine (its share, and its blades' passes a second at speed): steady notes at 6 to 11 times that, as a recorded two-blader's has them. 0: none.

### TailHz

```csharp
float TailHz { get; init; }
```

### Drive

```csharp
float Drive { get; init; }
```

How hard the beat is driven into a soft limit (0: not at all): fuller and louder at the same peak, the bass with overtones a small speaker still gives.
