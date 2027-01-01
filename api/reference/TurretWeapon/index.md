# TurretWeapon

Class in `VehicleFramework.Vehicles`, a `IVehicleWeapon`

One of the game's turrets as a vehicle's weapon (`Of`): the game's own turret rules worked by the framework's station. Its gun's data is the BUILDING's (range, aim speed, reload, shots, deviation, the harpoon's mesh and the shot's sound); it reloads by its operator's Turrets and dexterity, holds its aim steady before a shot and fires the game's harpoon. It stands on a vehicle, not on a wall: no mount bonus, and its electricity is the vehicle's. It needs no ammunition unless a mod gives it some with `with` ([`WeaponDefinition.Ammo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/); the game's bolts: `RegularBolts`, `HeavyBolts`): then each harpoon it fires uses one of them ([`WeaponTick.TakeAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/)), and without them it does not fire.

## Fields

### RegularBolts

```csharp
const string RegularBolts = "95781-rebirth.mod"
```

The game's own bolts, by ITEM record id: Bolts [Regulars] and Bolts [Heavies].

### HeavyBolts

```csharp
const string HeavyBolts = "95872-Newwworld.mod"
```

The game's own bolts, by ITEM record id: Bolts [Regulars] and Bolts [Heavies].

## Methods

### Of

```csharp
static WeaponDefinition Of(string building, float draw = 0)
```

The weapon that is the game's turret `building` (a BUILDING record's id), drawing `draw` units of electricity while it is worked.

### Facts

```csharp
WeaponFacts Facts(WeaponTick tick)
```

### Work

```csharp
void Work(WeaponTick tick)
```

### Look

```csharp
WeaponLook Look(ReadOnlySpan<float> memory)
```
