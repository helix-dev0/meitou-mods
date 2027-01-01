# StationGauge

Record struct in `VehicleFramework.Vehicles`

A weapon station's figures ([`StationView`](https://helix-dev0.github.io/meitou-mods/api/reference/StationView/)): they flip during a fight.

## Constructor

```csharp
StationGauge(bool Worked, bool Unpowered, bool Bears, CharacterId Target, CharacterId Ordered, WeaponGauge[] Weapons)
```

## Properties

### Worked

```csharp
bool Worked { get; init; }
```

### Unpowered

```csharp
bool Unpowered { get; init; }
```

### Bears

```csharp
bool Bears { get; init; }
```

### Target

```csharp
CharacterId Target { get; init; }
```

### Ordered

```csharp
CharacterId Ordered { get; init; }
```

### Weapons

```csharp
WeaponGauge[] Weapons { get; init; }
```
