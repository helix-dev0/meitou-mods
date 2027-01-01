# Components
A vehicle can be a chassis with slots, its engine, tyres and other parts being components: real items with a weight, a price and a size in inventory cells, which the player installs and takes out in the vehicle window. A component fits any vehicle with a matching slot, another mod's too.

```csharp
// One engine for every vehicle with a 4 by 4 engine bay.
static readonly ComponentDefinition Twin = new("mycars-engine-twin")
{
    Name = "Twin 2-stroke", Kind = "engine", Width = 4, Height = 4,
    Weight = 55, Value = 1500, Mesh = "mycars_engine_twin.mesh",
    Watts = 16000,
    Sound = new EngineSoundDefinition(2200, 9500) { Kind = EngineKind.TwoStrokeTwin },
};

static readonly ComponentDefinition RoadTyres = new("mycars-tyres-road")
{
    Name = "Road tires", Kind = "tyres", Width = 4, Height = 4, Weight = 60, Value = 400, Mesh = "mycars_tyre_road.mesh",
};

static readonly ComponentDefinition Paddles = new("mycars-tyres-paddles")
{
    Name = "Sand paddles", Kind = "tyres", Width = 4, Height = 4, Weight = 80, Value = 900, Mesh = "mycars_tyre_paddle.mesh",
    // What it does to any vehicle it is on.
    Apply = d => d with { MaxSteer = d.MaxSteer * 0.85f, Resistance = d.Resistance * 1.2f },
};

static readonly ComponentDefinition Bench = new("mycars-bay-bench")
{
    Name = "Bench seat", Kind = "bay", Width = 6, Height = 4, Weight = 40, Value = 300, Mesh = "mycars_bench.mesh",
    Seats = [new SeatDefinition(new Vector3(-3, 0, 0)), new SeatDefinition(new Vector3(3, 0, 0))],
};

internal static readonly ComponentDefinition[] All = [Twin, RoadTyres, Paddles, Bench];

static VehicleDefinition OnSlots(VehicleDefinition buggy) => buggy with
{
    Mass = 400,                                                     // the chassis alone
    Power = VehiclePower.Engine(0),                                 // the power comes from what is installed
    Resistance = 0.05f,                                             // what holds it back at speed
    EngineSound = null,
    Slots =
    [
        new SlotDefinition("engine")
        {
            Name = "Engine", Kind = "engine", Width = 4, Height = 4, Required = true, Stock = Twin,
            Mount = new Vector3(0, 2, -10),                         // where the engine's mesh is drawn
        },
        new SlotDefinition("tyres")
        {
            Name = "Tires", Kind = "tyres", Width = 4, Height = 4, Required = true, Stock = RoadTyres,
            Draws = false,                                          // shown as the wheels instead
            Empty = SlotDefinition.NoWheels,                        // without tyres it lies on its frame
            Fit = (d, tyres) => d with { Wheels = [.. d.Wheels.Select(w => w with { Mesh = tyres.Mesh })] },
        },
        new SlotDefinition("bay")
        {
            Name = "Bay", Kind = "bay", Width = 6, Height = 4,
            // The shared bench doesn't know this car: here are its seats and its look on it.
            Adapt = part => part.Id != Bench.Id ? part : part with
            {
                Parts = [new VehiclePart("mycars_buggy_bench.mesh")],
                Seats = [new SeatDefinition(new Vector3(-3, -4, -8)) { Name = "Rear right" }, new SeatDefinition(new Vector3(3, -4, -8)) { Name = "Rear left", Side = 1 }],
            },
        },
    ],
};
```

## Registering
Components are game items, so they need records, and those are made in the data phase, before `Initialize`. Keep the definitions in static fields (here in a class `Parts`), so both use the same ones:

```csharp
public sealed class MyCarsMod : IMod, IModDataPhase
{
    public void EditData(ModDataContext context) => VehicleComponents.AddRecords(context, Parts.All);

    public void Initialize(ModContext context)
    {
        var vehicles = context.Dependency<VehicleFrameworkMod>(VehicleFrameworkMod.Id)
            ?? throw new InvalidOperationException("VehicleFramework is not loaded.");
        foreach (var component in Parts.All) vehicles.AddComponent(component with { Translate = context.Tr });
        vehicles.AddVehicle(Parts.Buggy with { Translate = context.Tr });
    }
}
```

Add every component to that list, upgrades for other components too; one that is not registered is no item in the game.

A picture named `icons/<component id>.png` in your mod's folder becomes the item's icon: transparent background, 50 pixels a cell. Without one the game draws the `Mesh`, framed by `Icon`.

To get one while testing, use the dev console's `give "<component id>"`.

## A component's fields
| Field | What it does |
|---|---|
| `Kind`, `Width`, `Height` | What slot it fits. |
| `Weight`, `Value`, `Description` | The item's; the weight is added to the vehicle's. |
| `Mesh`, `Parts` | The item on the ground and on the vehicle; `Parts` when it looks different installed. |
| `Watts`, `Sound`, `Burn`, `Gearing` | An engine's or a gearbox's. Several engines add up. |
| `Fuel`, `FuelCargo`, `Generates` | A tank or a generator ([Fuel and electricity](https://helix-dev0.github.io/meitou-mods/api/fuel-and-electricity/)). |
| `Seats`, `Inventory` | More seats, the storage ([Seats and cargo](https://helix-dev0.github.io/meitou-mods/api/seats-and-cargo/)). |
| `Weapon`, `Weapons`, `AmmoStore` | A gun, a mount for guns, room for ammunition ([Weapons](https://helix-dev0.github.io/meitou-mods/api/weapons/)). |
| `Apply` | Any other change to the vehicle, whichever it is. |
| `DamagedItem` | The ITEM record the part is in a wreck, see [Wrecks and stolen vehicles](#wrecks-and-stolen-vehicles). |
| `StrippedLast` | Whether `VehicleSystem.Strip` takes the part out of a stolen vehicle after every other one (a rare part). |
| `Slots`, `Tune`, `Refuses` | Slots of its own, such as an engine's upgrades. |
| `Details`, `PickerCategory` | Your own rows in the item's tooltip; its group in the debug menu's item picker (`VehicleComponents.AddPickerCategories`). |

## A slot's fields
| Field | What it does |
|---|---|
| `Kind`, `Width`, `Height`, `Smaller` | What fits: the same kind and exactly this size, or one of the smaller ones listed. |
| `Refuses` | A rule of your own: the reason why a component doesn't fit, or null. |
| `Required` | Without a component here the vehicle doesn't move. |
| `Stock` | What a new vehicle has in it. |
| `Mount`, `Rotation`, `Draws` | Where the component's mesh is drawn, or that it isn't. |
| `Adapt`, `AdaptBeside` | The component as this vehicle has it: its look, seats and weapon mounts here. |
| `Fit`, `Empty` | What this vehicle is like with the component, and with the slot empty. |
| `Point`, `Box` | Where the slot stands in [the vehicle window](https://helix-dev0.github.io/meitou-mods/api/vehicle-window/). |

What a part does everywhere goes into the component's `Apply`; what it does on this chassis goes into the slot's `Fit` and `Adapt`.

## Slots of a component
A component's `Slots` become the vehicle's while it is installed, with the id `<slot>/<its slot>`. What is fitted there gives the vehicle its `Apply` only. To let upgrades change the engine itself, give the engine a `Tune`:

```csharp
static readonly ComponentDefinition Turbo = new("mycars-turbo")
{
    Name = "Turbo", Kind = "engine-upgrade", Width = 2, Height = 2, Weight = 12, Value = 2000, Mesh = "mycars_turbo.mesh",
};

static readonly ComponentDefinition V8 = new("mycars-engine-v8")
{
    Name = "V8", Kind = "engine", Width = 4, Height = 4, Weight = 220, Value = 6000, Mesh = "mycars_engine_v8.mesh",
    Watts = 90000,
    Sound = new EngineSoundDefinition(700, 5500) { Kind = EngineKind.V8 },
    Slots = [new SlotDefinition("upgrade") { Name = "Upgrade", Kind = "engine-upgrade", Width = 2, Height = 2 }],
    Tune = (engine, fitted) => engine with
    {
        Weight = engine.Weight + fitted.Sum(f => f.Weight),
        Watts = engine.Watts * (fitted.Any(f => f.Id == Turbo.Id) ? 1.3f : 1),
    },
};
```

## Templates
`Templates` are named fits for testing: `vehicle-spawn buggy:racer` spawns one, `vehicle-template racer` refits the selected vehicle. Every vehicle also has `stock`, and `bare` when it has slots.

```csharp
static readonly VehicleTemplate Racer = new("racer")
{
    Components = new Dictionary<string, ComponentDefinition> { ["engine"] = V8, ["engine/upgrade"] = Turbo, ["tyres"] = Paddles },
};
```

A template is the whole fit: a slot it doesn't name is empty. Its `Cargo` (item record ids and counts) is loaded into a vehicle spawned with it.

## Where parts may be changed
`WorkshopRule` on the framework limits where players change parts, say to a garage of your mod's. It is asked for every part put into a vehicle or taken out of it by hand, in single player and multiplayer, after the owner, the reach and the vehicle standing still.

```csharp
vehicles.WorkshopRule = ask => AtGarage(ask.World, ask.Position) ? null : context.Tr("Parts can only be changed at a garage.");
```

Return null to allow the move, else the reason in the player's language. `ask` has the `Vehicle`, its `Definition` id and `Position`, the `Actor` moving the part, the `Slot` and `TakesOut`. The rule runs in the simulation: read only the world. One that throws refuses the move and is logged once. There is one rule for all vehicles, so a mod that sets it should keep the one already there for the vehicles that are not its own.

It is asked of a drag, of a click that takes an item and of `InstallComponent` and `RemoveComponent` that name a `Character` (a swap: once for the part that goes in, once for the one that comes out). It is not asked for a part taken out of a wreck.

## Wrecks and stolen vehicles
A part with a `DamagedItem` becomes that item, in its slot, when its vehicle is destroyed, and can be taken out of the wreck anywhere. Make it an item record of your own with the part's footprint or a smaller one; do not register it as a component, so that no slot takes it. A part without one is gone with the wreck. The wreck stays fitted and drawn as it was destroyed.

`WreckItem` and `WreckCount` on `VehicleDefinition` are what an emptied wreck is picked up as (the menu's **Pick up**), by the clan that owns it or, owned by nobody, by anybody; a stolen one not until it is the thief's or back with its owner. The records are your mod's to add, as for `PackedItem`.

In multiplayer the clan that holds a stolen vehicle takes one part out for every so many game hours it has held it (a server setting, 24), counted only while a player of the owners is connected. Installing into an empty slot is free; a swap takes a part out. Your mod strips one by the same rule with `Strip` ([extending](https://helix-dev0.github.io/meitou-mods/api/extending/#whose-a-vehicle-is-on-a-server)): slots the vehicle moves without come first, then the `Required` ones, each by slot id.

## Pitfalls
- **The definition must hold up in every state.** `AddVehicle` checks it with its stock parts, with each slot empty and with every template, and refuses it when one of these can't be built.
- **A part's code may not throw.** When `Apply`, `Tune`, a slot's rule or the like throws for a combination, the part goes out beside the vehicle (a vehicle asked for with it gets its stock parts) and the log says why.
- **A part can't change** the vehicle's `Medium`, its `Size` or its number of seats through `Apply` or `Fit`. Extra seats go into the component's `Seats`.
- **Sizes must match exactly**, so agree on a few sizes for each kind and use them for all your vehicles.
- **Prefix the `Kind`** when your parts should not fit other mods' vehicles; share a plain one when they should.
