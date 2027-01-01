# IHullWaves

Interface in `VehicleFramework.Vehicles`

The waves the hulls float on, as the simulation reads them (`Water`): the one seam between the hulls' physics and wherever the waves come from. In the game that is the water the renderer draws ([`DrawnWaves`](https://helix-dev0.github.io/meitou-mods/api/reference/DrawnWaves/)), on purpose: for this framework the water is an active medium like rough terrain. The tests give waves of their own; with none the water is flat.

## Methods

### At

```csharp
(float, float)? At(VehicleId hull, float x, float z, double ticks)
```

The water's surface under (`x`, `z`) for `hull` at the world's `ticks` (fractions between ticks too): its height (world units) and how fast it rises (units a tick); null where there is nothing to read there (flat water at the level).

### Covers

```csharp
bool Covers(VehicleId hull, double ticks)
```

Whether there is water to read for `hull` at `ticks` (a hull without it eases onto flat water).

### ForShell

```csharp
float? ForShell(int shell, float x, float z, double ticks)
```

The water's height under (`x`, `z`) for the framework's shell number `shell` (`VehicleShells`) at the world's `ticks`, from what is read for it alone (round where it comes down); null where there is nothing of its own (a hull's water may still cover the point, `ShellWater`).
