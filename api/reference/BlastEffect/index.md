# BlastEffect

Record struct in `VehicleFramework.Display`

A blast the display is about to show ([`VehicleFrameworkMod.AddBlastEffect`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/)): either a vehicle's explosion (primary or secondary, `Vehicle` set) or a shell's burst (`Shell` set). Its `Point` is where it is drawn: a burst on the water on the drawn surface. Display only, host thread.

## Constructor

```csharp
BlastEffect(Vector3 Point, float Size, int Seed, BlastDefinition Blast, bool First, VehicleSnapshot? Vehicle = null, ShellDefinition? Shell = null)
```

## Properties

### Point

```csharp
Vector3 Point { get; init; }
```

### Size

```csharp
float Size { get; init; }
```

### Seed

```csharp
int Seed { get; init; }
```

### Blast

```csharp
BlastDefinition Blast { get; init; }
```

### First

```csharp
bool First { get; init; }
```

### Vehicle

```csharp
VehicleSnapshot? Vehicle { get; init; }
```

### Shell

```csharp
ShellDefinition? Shell { get; init; }
```

### Surface

```csharp
float Surface { get; init; }
```

The height of the drawn water's surface over the blast (the water's level where it is flat).

### Underwater

```csharp
bool Underwater { get; }
```

Whether the blast's point lies below the water surface (the stock particles skip underwater blasts).
