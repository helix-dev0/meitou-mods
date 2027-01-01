# DrawnWaves

Class in `VehicleFramework.Vehicles`, a `IHullWaves`

The drawn water under each hull, sampled by the display every frame (`Display/WaveSampler`) and read by the tick: a patch of heights on a lattice fixed in the world round where the hull will be, with how fast each rises, swapped in whole (the tick only reads the patches it finds). A patch older than `MaxAge` ticks is none (flat water: no frames, a paused display, another world); between frames the water is carried on by its rate for at most `MaxLead` ticks (ticks outrun frames at a high game speed), then held. Shells of the framework's get patches of their own round where they come down (`ForShell`), by their numbers. Accepted on purpose: without a renderer (a server, the tests, `mod-check`), with the Faithful water and past the waves' fade from the camera the hulls float on flat water, and on the sea the simulation is not repeatable.

## Fields

### MaxAge

```csharp
const double MaxAge = 30
```

The oldest patch read (ticks), and the longest a patch's water is carried on by its rate.

### MaxLead

```csharp
const double MaxLead = 6
```

The oldest patch read (ticks), and the longest a patch's water is carried on by its rate.

## Methods

### Publish

```csharp
void Publish(IReadOnlyDictionary<int, DrawnWaves.Patch> patches)
```

The frame's patches by vehicle id, in place of the last (host thread).

### Publish

```csharp
void Publish(IReadOnlyDictionary<int, DrawnWaves.Patch> hulls, IReadOnlyDictionary<int, DrawnWaves.Patch> shells)
```

The frame's patches by vehicle id and by shell number, in place of the last (host thread).

### Covers

```csharp
bool Covers(VehicleId hull, double ticks)
```

### At

```csharp
(float, float)? At(VehicleId hull, float x, float z, double ticks)
```

### ForShell

```csharp
float? ForShell(int shell, float x, float z, double ticks)
```
