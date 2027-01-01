# DraughtDefinition

Record in `VehicleFramework.Vehicles`

The shafts of an animal-drawn vehicle ([`VehicleDefinition.Draught`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): which animals go between them.

## Properties

### Bodies

```csharp
IReadOnlyDictionary<string, float> Bodies { get; init; }
```

The width of each body mesh the shafts fit, by its file name (units at age scale 1). An animal's width is this at its age; a mesh not named is refused. Empty: any animal of any size. The default holds the game's pack garru and bulls.

### LeastWidth

```csharp
float LeastWidth { get; init; }
```

The narrowest animal that reaches both shafts (units).

### MostWidth

```csharp
float MostWidth { get; init; }
```

The widest animal that goes between them (units).
