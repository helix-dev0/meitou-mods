# StationView

Record in `VehicleFramework.Vehicles`

A weapon station as the display gets it ([`VehicleSnapshot.Stations`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/)): where its carriage stands (its turn and tilt, or the turn of each part of one of the game's turrets; radians), whether somebody works it, whether it asks for electricity and gets none, whether it has a target and bears on it, and the tick of each weapon's last shot (-1: none yet).

## Constructor

```csharp
StationView(float[] Angles, bool Worked, bool Unpowered, bool Aiming, bool Bears, long[] Fired)
```

## Properties

### Angles

```csharp
float[] Angles { get; init; }
```

### Worked

```csharp
bool Worked { get; init; }
```

### Unpowered

```csharp
bool Unpowered { get; init; }
```

### Aiming

```csharp
bool Aiming { get; init; }
```

### Bears

```csharp
bool Bears { get; init; }
```

### Fired

```csharp
long[] Fired { get; init; }
```

### Operator

```csharp
CharacterId Operator { get; init; }
```

Who works it, what it aims at and what the player ordered it onto (none: nobody, nothing).

### Target

```csharp
CharacterId Target { get; init; }
```

### Ordered

```csharp
CharacterId Ordered { get; init; }
```

### Shots

```csharp
int[] Shots { get; init; }
```

The shots each weapon has fired, in its weapons' order.

### Looks

```csharp
WeaponLook[] Looks { get; init; }
```

How each weapon looks now, in its weapons' order ([`IVehicleWeapon.Look`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/)): its spin and whether it fires.

### Weapons

```csharp
WeaponView[] Weapons { get; init; }
```

Its weapons now, in their order.
