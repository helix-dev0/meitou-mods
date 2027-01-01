# EngineCylinderTone

Record struct in `VehicleFramework.Audio`

One cylinder of an [`EngineTone`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineTone/): its crank's offset in the cycle, the exhaust bank it blows into and its pipes' lengths (seconds of sound).

## Constructor

```csharp
EngineCylinderTone(float Offset, int Bank, float Exhaust, float Intake, float Extractor)
```

## Properties

### Offset

```csharp
float Offset { get; init; }
```

### Bank

```csharp
int Bank { get; init; }
```

### Exhaust

```csharp
float Exhaust { get; init; }
```

### Intake

```csharp
float Intake { get; init; }
```

### Extractor

```csharp
float Extractor { get; init; }
```
