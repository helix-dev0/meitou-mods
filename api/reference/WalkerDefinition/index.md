# WalkerDefinition

Record in `VehicleFramework.Vehicles`

A ground vehicle that walks on legs instead of rolling on wheels ([`VehicleDefinition.Walker`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)). Standing, its body is carried on rails: it goes as fast as asked within its power and pace, at the height its legs carry it over the ground, leaning with the ground and with what it does, while its feet step by themselves under it. What happens to it (a hit, a crash, a blast, walking into something) makes it stagger: it is thrown aside and leans, and its feet step to catch it. Each such knock costs it balance, which comes back with time; with none left it falls as a body about its feet, its legs giving way, and past `FallTilt` it lies with its legs loose until it gets up or is recovered.

On two legs or three it balances over its feet: each bad footing costs it balance too (a trip on what it doesn't step over, a foot put down high or low, a step into nothing, a slide). On four or more it stands by itself: its feet look for good ground round where they step, and whatever they meet, it falls only when its weight comes out from between them. On ground steeper than its feet hold on (`AnkleTilt`, their grip, `Dig`) either kind slides.

## Properties

### Legs

```csharp
IReadOnlyList<LegDefinition> Legs { get; init; }
```

The legs, at least two. The legs of one [`LegDefinition.Group`](https://helix-dev0.github.io/meitou-mods/api/reference/LegDefinition/) step together, the groups in turn.

### Stand

```csharp
float Stand { get; init; }
```

How far its legs are stretched standing: the hip's height over the ankle as a share of the leg's full length (the rest is the stride's reach).

### StepHeight

```csharp
float StepHeight { get; init; }
```

How high a foot is lifted in its step (units): what it steps over and onto.

### Stomp

```csharp
float Stomp { get; init; }
```

How a foot comes down at the end of its step, 0 to 1: 0 glides in, lifted early and carried on low as its knee straightens, 1 stomps, coming straight down from high up.

### StepSeconds

```csharp
float? StepSeconds { get; init; }
```

How long a foot is in the air in one step, and how long all feet stand between two steps (seconds). Null: as long as for any walker of its size (`Natural`).

### DoubleSeconds

```csharp
float? DoubleSeconds { get; init; }
```

### RunFrom

```csharp
float? RunFrom { get; init; }
```

The speeds it starts to run at and runs fully at (units per second; an infinite `RunFrom`: it never runs). Whatever its gait, a foot stands as long as it takes the body to pass over it, shorter the faster it goes, and its steps quicken with that. One on two legs, or on four in two groups, goes from its quickened steps over into a run its legs carry it in, a third faster than `RunFrom` (`Strides`). Any other quickens its steps further: its body goes lower, which lengthens its stride, leans into the run and flies between its steps (`Flight`). Null: where any walker of its size starts to run, and well past the fastest a walk can go (`RunFroude`).

### RunFull

```csharp
float? RunFull { get; init; }
```

### RunSeconds

```csharp
float? RunSeconds { get; init; }
```

The quickest its steps follow one another (seconds from one step's start to the next's). Null: as quick as for any walker of its size. Its steps quicken with its speed down to that, which is the fastest its gait carries it (`Pace`).

### Flight

```csharp
float Flight { get; init; }
```

The share of its quickest step all its feet are in the air running fully (0 to under 1). 0: a foot is always down, its steps the quicker for it; the more, the longer and higher it leaps from step to step. Slower it flies as long a time (as far as it runs) and stands longer. It changes how it runs, not how fast: `Paced` comes after it. One whose legs carry it (`Strides`) is off the ground for a moment only, however much it is given (`RunGait`): in long leaps it seemed to float (user).

### RunLift

```csharp
float RunLift { get; init; }
```

How much higher a running foot is lifted in its step, as a share of its leg's length: a heavy machine's stays low, a runner on springs folds its leg up under it. One whose legs carry it (`Strides`) lifts them as its run has it.

### Feet

```csharp
static GroundResponse Feet { get; }
```

A walker's feet on each ground when its vehicle's [`VehicleDefinition.Ground`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) says nothing else: for a mod to make its own from (feet with more hold take steeper slopes).

### RiseSeconds

```csharp
float RiseSeconds { get; init; }
```

How long it takes to stand up after a fall from lying on its belly, its legs drawn in first (seconds): with its driver aboard, lying still on ground its feet hold on well, it does so by itself. From any other side it rolls onto its belly in between, where it has the room, which comes on top: some two seconds a side for one 3.5 m wide, longer the bigger it is. 0: it never gets up, and lies until it is recovered.

### StepVoice

```csharp
Func<int, IOneShot>? StepVoice { get; init; }
```

The sound of a foot coming down, made for a sample rate: the mod's own in place of the built-in thud (null: that one).

### TurnRate

```csharp
float TurnRate { get; init; }
```

The fastest it turns (radians per second), where its feet hold it.

### FallTilt

```csharp
float FallTilt { get; init; }
```

The tilt past which it is down (radians off upright).

### AnkleTilt

```csharp
float AnkleTilt { get; init; }
```

The steepest ground a sole rests on flat (radians): on steeper ground it stands on its edge.

### Dig

```csharp
float Dig { get; init; }
```

How much steeper ground its feet hold on by digging into it than their grip and their ankles alone do (rise over run): all of it on dirt, grass and dried mud, half on sand, ash and a stream's bed, which give way, nothing on concrete, wood and metal. Claws dig in best. 0: they stand on every ground as on a floor. Feet of every kind dig in, and only so far: past it they plough down the slope (user).

### Acceleration

```csharp
float Acceleration { get; init; }
```

The most it speeds up by (units per second each second), if its power gives that much.

### BackShare

```csharp
float BackShare { get; init; }
```

The fastest it goes backwards, a share of its top speed: its gait runs backward as it runs ahead.

### Fold

```csharp
float Fold { get; init; }
```

The shortest its legs fold with a foot on the ground (a share of their length: how far its knees bend). Its body goes no lower over a standing foot, so ground further down than that and its legs' length is out of a stepping foot's reach: it steps into nothing and falls.

### Collapses

```csharp
bool Collapses { get; init; }
```

Whether, its balance gone, it collapses instead of going over: its legs buckle and its body comes down on the ground between its feet. For one that stands low and wide (legs splayed round it), which would only go over by rolling onto its back. Tilted past `FallTilt` after all (off an edge), it falls as any other.

### Lean

```csharp
float Lean { get; init; }
```

How far it leans into its pull, its turns and its run (1: as one balancing on two legs does; less for one that stands on legs fore and aft, which hold its body level).

### KnockSpeed

```csharp
float KnockSpeed { get; init; }
```

The sudden change of its speed (units per second) that alone throws it off its balance: a hit that much changes it by knocks it down, a smaller one takes its share of its balance.

### Recovery

```csharp
float Recovery { get; init; }
```

How much of its balance comes back each second.

### Pace

```csharp
float Pace { get; }
```

The fastest its gait carries it (units per second): its body goes over a standing foot (`Travel`) in its shortest stance, running if it runs (`LeastStance`), else walking (a step of the others and the pauses).

## Methods

### Paced

```csharp
WalkerDefinition Paced(float pace)
```

This walker with its quickest step (`RunSeconds`) set so that its gait carries it as fast as `pace` (units per second) and no faster: a cap on its top speed, as a gearbox's on wheels.
