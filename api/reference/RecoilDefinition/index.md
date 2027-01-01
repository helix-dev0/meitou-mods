# RecoilDefinition

Record in `VehicleFramework.Vehicles`

How a weapon's shots shake what carries it ([`WeaponDefinition.Recoil`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/)), as drawn only: nothing of it reaches the simulation. Each shot (its station's shot count rising) gives a kick that comes and settles again in a spring's swing, the kicks of a burst or a ripple adding up.

## Properties

### Kick

```csharp
float Kick { get; init; }
```

How far a shot throws its station's aim (radians): its carriage turned and tilted as drawn, or a weapon on no carriage turned about its place; the muzzle up by this, and to a side and up or down by up to `Shake` of it at random.

### Shake

```csharp
float Shake { get; init; }
```

### Push

```csharp
float Push { get; init; }
```

How far a shot pushes the vehicle's body back along the barrel (units), and how far it tips the body about its middle the way a push at the weapon's place turns it (radians).

### Tip

```csharp
float Tip { get; init; }
```

### KickSeconds

```csharp
float KickSeconds { get; init; }
```

The seconds from a shot to its kick's full swing on the station and on the body: it has settled again in about four times that.

### BodySeconds

```csharp
float BodySeconds { get; init; }
```
