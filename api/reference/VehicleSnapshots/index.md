# VehicleSnapshots

Static class in `VehicleFramework.Vehicles`

The vehicles' part of the engine's snapshots, in the framework's terms.

## Methods

### get_Vehicles

```csharp
static IReadOnlyList<VehicleSnapshot> get_Vehicles(WorldSnapshot snapshot)
```

### get_VehicleRole

```csharp
static VehicleRole get_VehicleRole(WorldSnapshot snapshot)
```

### get_Shells

```csharp
static IReadOnlyList<ShellView> get_Shells(WorldSnapshot snapshot)
```

### get_Bursts

```csharp
static IReadOnlyList<BurstView> get_Bursts(WorldSnapshot snapshot)
```

### get_VehicleNoticeRead

```csharp
static int get_VehicleNoticeRead(WorldSnapshot snapshot)
```

### get_VehicleCharacterSpeeds

```csharp
static bool get_VehicleCharacterSpeeds(WorldSnapshot snapshot)
```

### get_VehicleClockSpeed

```csharp
static float get_VehicleClockSpeed(WorldSnapshot snapshot)
```

### get_VehiclesPublished

```csharp
static bool get_VehiclesPublished(WorldSnapshot snapshot)
```

### VehicleCheatOn

```csharp
static bool VehicleCheatOn(WorldSnapshot snapshot, VehicleCheat cheat)
```

### get_Riding

```csharp
static VehicleId get_Riding(CharacterSnapshot character)
```
