# FuelSlot

Record in `VehicleFramework.Vehicles`

A slot whose installed component is a tank ([`VehicleDefinition.FuelSlots`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/)): the component's id, the litres it holds of regular fuel (`Fuel`, which an engine may burn) or of transport fuel (`Cargo`), never both, and the switches it starts with ([`ComponentDefinition.FuelUsed`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), [`ComponentDefinition.FuelGives`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/), [`ComponentDefinition.FuelTakes`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/)). Its fuel lies in the component's item (`FuelTanks`).

## Constructor

```csharp
FuelSlot(string Slot, string Component, float Fuel, float Cargo, FuelTap Default)
```

## Properties

### Slot

```csharp
string Slot { get; init; }
```

### Component

```csharp
string Component { get; init; }
```

### Fuel

```csharp
float Fuel { get; init; }
```

### Cargo

```csharp
float Cargo { get; init; }
```

### Default

```csharp
FuelTap Default { get; init; }
```

### Capacity

```csharp
float Capacity { get; }
```

The litres it holds, of whichever kind.
