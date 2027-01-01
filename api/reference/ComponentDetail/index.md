# ComponentDetail

Record in `VehicleFramework.Vehicles`

A row of a component's tooltip ([`ComponentDefinition.Details`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)): `Label` in English, translated through the component's own translations; `Value` shown as given (empty: none), or `Watts` when given: a power, shown in kW and hp like an engine's.

## Constructor

```csharp
ComponentDetail(string Label, string Value = "", float Watts = 0)
```

## Properties

### Label

```csharp
string Label { get; init; }
```

### Value

```csharp
string Value { get; init; }
```

### Watts

```csharp
float Watts { get; init; }
```
