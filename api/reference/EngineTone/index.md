# EngineTone

Record in `VehicleFramework.Audio`

What makes `EngineSynth` sound like one engine or another: the cycle, the cylinders and their firing order, the exhaust's pipes and the mix. The defaults are enginesound's default preset, which [`EngineKind.Inline4`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineKind/) is; the other kinds are Meitou's tunings of the same model.

## Properties

### Cycle

```csharp
EngineCycle Cycle { get; init; }
```

### Cylinders

```csharp
required EngineCylinderTone[] Cylinders { get; init; }
```

### BankPipes

```csharp
float[] BankPipes { get; init; }
```

The straight pipe from each exhaust bank's collector to the muffler (seconds of sound): banks with pipes of their own lengths keep their own uneven pulses apart, a V engine's burble.

### Muffler

```csharp
float[] Muffler { get; init; }
```

The muffler's chambers (seconds of sound).

### ExhaustEnd

```csharp
float ExhaustEnd { get; init; }
```

The reflection at the far end of a cylinder's exhaust pipe: stronger rings more (a two-stroke's chamber).

### Mix

```csharp
(float, float, float) Mix { get; init; }
```

The levels of the intake, the exhaust and the block's vibration in the mix.

### IntakeNoise

```csharp
float IntakeNoise { get; init; }
```

### VibrationCutoff

```csharp
float VibrationCutoff { get; init; }
```

The cutoff of the block's vibration (Hz): higher lets the knock through.

### Cutoff

```csharp
(float, float) Cutoff { get; init; }
```

The cutoff of a low-pass over the whole mix at idle and at the top speed (Hz, moving between them by the speed; 0: none): a big engine's dull roar, or a small one's single firings rounded off where they are heard one by one.

### Drive

```csharp
(float, float, float) Drive { get; init; }
```

How strongly the piston's motion and the combustion push into the pipes, and how long the combustion takes (share of a cycle).

### CrankFluctuation

```csharp
float CrankFluctuation { get; init; }
```

How much the crank's place wanders (share of a cycle, of low-passed noise).

### Misfire

```csharp
float Misfire { get; init; }
```

The chance a cylinder's combustion is weak at no load, falling to none at full: a two-stroke's stutter off the throttle.

### IdleLoudness

```csharp
float IdleLoudness { get; init; }
```

The loudness at no load, as a share of full load's.

### Gain

```csharp
float Gain { get; init; }
```

The level that brings this tone's loudness to about [`EngineKind.Inline4`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineKind/)'s (measured with tools/EngineSound).

### RevSeconds

```csharp
(float, float) RevSeconds { get; init; }
```

The seconds the engine takes to rev from idle to the top, and to fall back.

## Methods

### For

```csharp
static EngineTone For(EngineKind kind)
```

### DieselV

```csharp
static EngineTone DieselV(EngineCylinderTone[] cylinders, float[] bankPipes, float crankFluctuation, float gain)
```

A V diesel of `cylinders` blowing into a pipe a bank: the layout's firing pattern with a diesel's knock, dull mix and slow revs.

### Even

```csharp
static EngineCylinderTone[] Even(int count, int banks, float size)
```

`count` cylinders fired evenly, on `banks` banks in turn, their pipes `size` times the default's.

### Fired

```csharp
static EngineCylinderTone[] Fired(float[] offsets, int[] banks, float size)
```

Cylinders at `offsets` in the cycle on `banks`, their pipes `size` times the default's.
