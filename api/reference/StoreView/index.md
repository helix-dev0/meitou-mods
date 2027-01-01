# StoreView

Record struct in `VehicleFramework.Vehicles`

An inventory of a vehicle as the display gets it ([`VehicleSnapshot.Stores`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)).

## Constructor

```csharp
StoreView(string Key, bool Ammo, int Width, int Height, int Taken, float Weight)
```

- `Key`: Its container's key.
- `Ammo`: Whether it is the ammo store.
- `Width`: Its grid's width (cells).
- `Height`: Its grid's height (cells).
- `Taken`: How many of its cells items take.
- `Weight`: What it holds weighs, as the vehicle's load counts it (kg).

## Properties

### Key

```csharp
string Key { get; init; }
```

Its container's key.

### Ammo

```csharp
bool Ammo { get; init; }
```

Whether it is the ammo store.

### Width

```csharp
int Width { get; init; }
```

Its grid's width (cells).

### Height

```csharp
int Height { get; init; }
```

Its grid's height (cells).

### Taken

```csharp
int Taken { get; init; }
```

How many of its cells items take.

### Weight

```csharp
float Weight { get; init; }
```

What it holds weighs, as the vehicle's load counts it (kg).

### Cells

```csharp
int Cells { get; }
```
