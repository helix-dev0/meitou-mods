# API reference

The public types of Vehicle Framework MP 0.2.0. Start with `VehicleFrameworkMod`, which registers your vehicles, and `VehicleDefinition`, which describes one.

## VehicleFramework

| Type | Kind | What it is |
|---|---|---|
| [`VehicleFrameworkMod`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleFrameworkMod/) | class | Meitou's vehicle framework, a code mod. |

## VehicleFramework.Audio

| Type | Kind | What it is |
|---|---|---|
| [`EngineCycle`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineCycle/) | record struct | An engine's working cycle as `EngineCylinder` runs it. |
| [`EngineCylinderTone`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineCylinderTone/) | record struct | One cylinder of an `EngineTone`. |
| [`EngineRecording`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineRecording/) | record struct | A recording of an engine running steadily at one speed. |
| [`EngineTone`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineTone/) | record | What makes `EngineSynth` sound like one engine or another. |
| [`IEngineVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/IEngineVoice/) | interface | An engine's sound a mod makes itself (`EngineSoundDefinition.Voice`). |
| [`IOneShot`](https://helix-dev0.github.io/meitou-mods/api/reference/IOneShot/) | interface | A sound a mod makes itself that is played once (a horn's beep, a breakdown, an explosion). |
| [`IRotorVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/IRotorVoice/) | interface | A rotor's sound a mod makes itself (`RotorSoundDefinition.Voice`); threads as `IEngineVoice`. |
| [`ISpinVoice`](https://helix-dev0.github.io/meitou-mods/api/reference/ISpinVoice/) | interface | A spinning weapon's sound a mod makes itself (`SpinSoundDefinition.Voice`); threads as `IEngineVoice`. |
| [`RotorTone`](https://helix-dev0.github.io/meitou-mods/api/reference/RotorTone/) | record | What a rotor's beat is made of. |
| [`SampledEngine`](https://helix-dev0.github.io/meitou-mods/api/reference/SampledEngine/) | class | An engine voice (`EngineSoundDefinition.Voice`) that loops recordings of the engine. |
| [`Samples`](https://helix-dev0.github.io/meitou-mods/api/reference/Samples/) | static class | Recorded sounds for a mod's own voices. |

## VehicleFramework.Display

| Type | Kind | What it is |
|---|---|---|
| [`BlastEffect`](https://helix-dev0.github.io/meitou-mods/api/reference/BlastEffect/) | record struct | A blast the display is about to show (`VehicleFrameworkMod.AddBlastEffect`). |

## VehicleFramework.Vehicles

| Type | Kind | What it is |
|---|---|---|
| [`AmmoStoreDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/AmmoStoreDefinition/) | record | The room for ammunition a weapon attachment brings to its vehicle (`ComponentDefinition.AmmoStore`; a chassis' own stations', `VehicleDefinition.AmmoStore`). |
| [`AnchorGear`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorGear/) | record | A hull's anchors (`WaterHull.Anchors`, `VehicleAnchors`), all alike. |
| [`AnchorOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorOrder/) | record | The driver's Drop anchor / Weigh anchor. |
| [`AnchorPhase`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorPhase/) | enum | Where one of a hull's anchors is (`VehicleAnchors`). |
| [`AnchorPlace`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorPlace/) | record | Where one of a hull's anchors is (`AnchorGear.Places`). |
| [`AnchorView`](https://helix-dev0.github.io/meitou-mods/api/reference/AnchorView/) | record struct | One of a hull's anchors as the display draws it (`AnchorGear`), all in the world (units). |
| [`BalanceDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/BalanceDefinition/) | record | A ground vehicle on wheels in one line (a motorcycle, a bicycle), which nothing but its rider keeps upright. |
| [`BlastDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/BlastDefinition/) | record | A destroyed vehicle's explosion, or a shell's burst (`VehicleBlasts`, `ShellDefinition.Blast`). |
| [`BlastFloor`](https://helix-dev0.github.io/meitou-mods/api/reference/BlastFloor/) | class | The terrain's heights round a blast (the bed under water), sampled once on a square grid. |
| [`BlownSite`](https://helix-dev0.github.io/meitou-mods/api/reference/BlownSite/) | record struct | A deck building destroyed with its vehicle. |
| [`BoardCrewsOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/BoardCrewsOrder/) | record | Everybody who has a seat of `Vehicles` as a job (`SeatJobOrder`) goes to it, whether their Jobs switch is on or off; one in another vehicle stays there. |
| [`BoardOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/BoardOrder/) | record | The right click on a vehicle: each character (the selection when none named) walks to it and takes a free seat in the seats' order; the first takes `SeatIndex` when it is free. |
| [`BodyBox`](https://helix-dev0.github.io/meitou-mods/api/reference/BodyBox/) | record | A solid box of the body besides its main one (`VehicleDefinition.Size`). |
| [`BreakInOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/BreakInOrder/) | record | On a server: the first of the characters (the selection when none named) that can walks to another faction's vehicle and breaks into it, which takes it (`VehicleBreakIns`). |
| [`BuiltInTank`](https://helix-dev0.github.io/meitou-mods/api/reference/BuiltInTank/) | record | One of the tanks a chassis' own regular fuel is split into (`VehicleDefinition.BuiltInTanks`). |
| [`BurstView`](https://helix-dev0.github.io/meitou-mods/api/reference/BurstView/) | record | A shell's burst as the display gets it (`VehicleViews.Bursts`, for a second after it). |
| [`CarriageDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/CarriageDefinition/) | record | A mount that aims, as data: a turret of two joints, each within its limits and no faster than `TurnRate`. |
| [`CharacterImpacts`](https://helix-dev0.github.io/meitou-mods/api/reference/CharacterImpacts/) | record | How a vehicle's body meets characters. |
| [`ClaimEnd`](https://helix-dev0.github.io/meitou-mods/api/reference/ClaimEnd/) | enum | Why a mod no longer has a vehicle (`VehicleClaim.Ended`). |
| [`CombatStance`](https://helix-dev0.github.io/meitou-mods/api/reference/CombatStance/) | enum | What the player lets the combat AI do with a vehicle (`CombatStance`, `SetCombatStance`). |
| [`ComponentDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDefinition/) | record | A component: a real item of the game (an ITEM record of the id `Id`, made from this definition by `VehicleComponents.AddRecords` in its mod's data phase) that is installed into a vehicle's `SlotDefinition` of its `Kind` and footprint. |
| [`ComponentDetail`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentDetail/) | record | A row of a component's tooltip (`ComponentDefinition.Details`). |
| [`ComponentIcon`](https://helix-dev0.github.io/meitou-mods/api/reference/ComponentIcon/) | record | How a component's icon is rendered from its mesh, as the game's item records say it (`icon zoom`, `icon offset H` and so on). |
| [`CrashDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/CrashDefinition/) | record | How a vehicle takes its own crashes. |
| [`DamageCause`](https://helix-dev0.github.io/meitou-mods/api/reference/DamageCause/) | enum | What takes health from a vehicle (`PendingDamage.Cause`). |
| [`DamageVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/DamageVehicle/) | record | Damage dealt to a vehicle (a mod's explosion, the agent's test). |
| [`DeckArea`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckArea/) | record | A rectangle of a vehicle's space in x and z (`DeckDefinition.Pockets`). |
| [`DeckDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckDefinition/) | record | The deck characters stand and walk on. |
| [`DeckLevel`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckLevel/) | record | A raised part of a deck (`DeckDefinition.Levels`). |
| [`DeckMount`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckMount/) | record | Where a building carried on a vehicle's deck stands there (`Mount`). |
| [`DeckPlace`](https://helix-dev0.github.io/meitou-mods/api/reference/DeckPlace/) | class | Where a deck passenger stands on its vehicle's deck (`Aboard`, `VehicleDecks`). |
| [`DraughtDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/DraughtDefinition/) | record | The shafts of an animal-drawn vehicle (`VehicleDefinition.Draught`). |
| [`DrawnWaves`](https://helix-dev0.github.io/meitou-mods/api/reference/DrawnWaves/) | class | The drawn water under each hull, sampled by the display every frame (`Display/WaveSampler`) and read by the tick. |
| [`DrivetrainDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/DrivetrainDefinition/) | record | A ground vehicle's drive axles, drawn only. |
| [`EngineKind`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineKind/) | enum | The engines the framework's synthesizer can sound like (`EngineSoundDefinition.Kind`). |
| [`EngineSoundDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineSoundDefinition/) | record | How a vehicle's engine sounds: the engine's speed at idle and flat out (rpm), which the host's engine synthesizer runs between by the throttle and the speed, which engine it sounds like, whether a turbocharger is heard over it, how much louder or softer than the synthesizer's level it is heard (dB) and how far. |
| [`EngineerJobOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/EngineerJobOrder/) | record | The game's Engineer job given to each of the player's characters named (the selection when none named), as Shift with a build or a repair order gives it (the vehicle menu's Repair chosen with Shift held). |
| [`ExhaustPipe`](https://helix-dev0.github.io/meitou-mods/api/reference/ExhaustPipe/) | record | An exhaust outlet: where its pipe ends in the vehicle's space and the way it points there (any length). |
| [`ExhaustSmoke`](https://helix-dev0.github.io/meitou-mods/api/reference/ExhaustSmoke/) | record | How an engine's exhaust smokes. |
| [`FlightDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightDefinition/) | record | How an air vehicle flies. What lifts it is a rotor, unless it has `Gas`. |
| [`FlightHeights`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightHeights/) | static class | The heights over the ground an air vehicle may be set to fly at (`SetFlightHeight`, `CruiseHeight`); until it is set, it flies at its definition's (`FlightDefinition.CruiseHeight`). |
| [`FlightMode`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightMode/) | enum | What an air vehicle does once it is where it was sent. |
| [`FlightModeOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightModeOrder/) | record | Sets what an air vehicle does where it is sent. |
| [`FlightPhase`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightPhase/) | enum | Where an air vehicle is in its flight. |
| [`FlightSteerOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightSteerOrder/) | record | Direct 3D steering for an air vehicle (a mod's keyboard or stick flight). |
| [`FlightView`](https://helix-dev0.github.io/meitou-mods/api/reference/FlightView/) | record | An air vehicle's flight as published. |
| [`FuelSlot`](https://helix-dev0.github.io/meitou-mods/api/reference/FuelSlot/) | record | A slot whose installed component is a tank (`VehicleDefinition.FuelSlots`). |
| [`FuelSwitch`](https://helix-dev0.github.io/meitou-mods/api/reference/FuelSwitch/) | enum | One of a tank's three switches (`FuelTap`). |
| [`FuelTap`](https://helix-dev0.github.io/meitou-mods/api/reference/FuelTap/) | record struct | A tank's three switches, set by the player per vehicle (`Taps`). |
| [`GasLift`](https://helix-dev0.github.io/meitou-mods/api/reference/GasLift/) | record | Gas that lifts an air vehicle in place of a rotor. |
| [`Gearing`](https://helix-dev0.github.io/meitou-mods/api/reference/Gearing/) | record | A ground vehicle's gearing (a gearbox's). |
| [`GroundGrip`](https://helix-dev0.github.io/meitou-mods/api/reference/GroundGrip/) | record struct | How a wheel fares on one ground type. |
| [`GroundLimits`](https://helix-dev0.github.io/meitou-mods/api/reference/GroundLimits/) | record | What a ground vehicle's top speed is made of (`TopSpeeds.Limits`). |
| [`GroundResponse`](https://helix-dev0.github.io/meitou-mods/api/reference/GroundResponse/) | class | How each ground type slows and holds a vehicle's wheels. |
| [`GunDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/GunDefinition/) | record | A gun that shoots the game's bolts (`GunWeapon`), as data. |
| [`GunWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/GunWeapon/) | class | The framework's gun (`GunDefinition`). |
| [`HornDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/HornDefinition/) | record | How a vehicle's horn sounds: a beep of two buzzing notes, `Pitch` and `Pitch` times `Interval`, each with `Harmonics` harmonics; its loudness and how far it is heard. |
| [`HoverDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/HoverDefinition/) | record | A ground vehicle that floats (`VehicleDefinition.Hover`). |
| [`HullClass`](https://helix-dev0.github.io/meitou-mods/api/reference/HullClass/) | enum | A water vehicle's class: what it is in a convoy, whatever its size. |
| [`HullForm`](https://helix-dev0.github.io/meitou-mods/api/reference/HullForm/) | record | The shape of a hull as the water sees it (`HullShape`). |
| [`HullRoom`](https://helix-dev0.github.io/meitou-mods/api/reference/HullRoom/) | static class | How much room a hull has round it (`Room`). |
| [`HullScrew`](https://helix-dev0.github.io/meitou-mods/api/reference/HullScrew/) | static class | A hull's screw as an actuator disc (momentum theory). |
| [`HullThrust`](https://helix-dev0.github.io/meitou-mods/api/reference/HullThrust/) | static class | A hull's side (tunnel) thrusters (`HullThrusters`). |
| [`HullThrusters`](https://helix-dev0.github.io/meitou-mods/api/reference/HullThrusters/) | record | A hull's side (tunnel) thrusters (`WaterHull.Thrusters`). |
| [`IHullWaves`](https://helix-dev0.github.io/meitou-mods/api/reference/IHullWaves/) | interface | The waves the hulls float on, as the simulation reads them (`Water`). |
| [`IVehicleListener`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleListener/) | interface | What a mod is told about the vehicles (`VehicleFrameworkMod.AddListener`). |
| [`IVehicleWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/IVehicleWeapon/) | interface | What a weapon does. One object serves every weapon of its definition. |
| [`IWeaponPose`](https://helix-dev0.github.io/meitou-mods/api/reference/IWeaponPose/) | interface | A weapon's own way of being drawn (`WeaponDefinition.Pose`). |
| [`IWeaponTargeting`](https://helix-dev0.github.io/meitou-mods/api/reference/IWeaponTargeting/) | interface | A station's choice of target (`WeaponStationDefinition.Targeting`). |
| [`InstallComponent`](https://helix-dev0.github.io/meitou-mods/api/reference/InstallComponent/) | record | Installs a component into `Slot` of a vehicle. |
| [`InventoryDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/InventoryDefinition/) | record | A vehicle's own item storage: a grid of `Width` by `Height` cells, or `Count` such grids, each opened on its own; without `Stacks` every item takes a cell of its own. |
| [`KneeBend`](https://helix-dev0.github.io/meitou-mods/api/reference/KneeBend/) | enum | Which way a leg's knee bends: forward as a person's, backward as a bird's, or up and out from the body as a spider's (for a leg that stands splayed, `LegDefinition.Splay`). |
| [`LaunchError`](https://helix-dev0.github.io/meitou-mods/api/reference/LaunchError/) | record struct | How far a shell leaves off the launch that lands it on its point (`ShellDefinition.Velocity`). |
| [`LeaveVehicleOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/LeaveVehicleOrder/) | record | Exit vehicle: each character (the selection when none named) in a seat gets out beside its vehicle. |
| [`LegDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/LegDefinition/) | record | One leg of a walker: a thigh from its hip to its knee, a shin from there to its ankle and a foot under it. |
| [`LegView`](https://helix-dev0.github.io/meitou-mods/api/reference/LegView/) | record struct | A walker's foot as drawn: its sole's middle (world), its heading, its sole's up and whether it stands on the ground. |
| [`MechanismSoundDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/MechanismSoundDefinition/) | record | A weapon's mechanism as it is heard (`WeaponDefinition.Mechanism`), the framework's synthesized sounds. |
| [`MountedWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/MountedWeapon/) | record | A weapon on a station (`WeaponStation.Weapons`). |
| [`NavigationLight`](https://helix-dev0.github.io/meitou-mods/api/reference/NavigationLight/) | record | A navigation light of a vehicle (a ship's red and green sidelights, its white masthead or stern light, an aircraft's wing lights). |
| [`PartInput`](https://helix-dev0.github.io/meitou-mods/api/reference/PartInput/) | enum | What moves a `VehiclePart`. |
| [`PartMotion`](https://helix-dev0.github.io/meitou-mods/api/reference/PartMotion/) | record | A part's motion, drawn only: the part turns about `Axis` through `Pivot` by `Turn` for each unit of its `Input` and is moved by `Slide` for each. |
| [`PendingDamage`](https://helix-dev0.github.io/meitou-mods/api/reference/PendingDamage/) | struct | Damage a vehicle is about to take (`IVehicleListener.Damaging`). |
| [`PickUpVehicleOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/PickUpVehicleOrder/) | record | Pick up: `Character` walks to the vehicle and packs it back into its item (`VehicleDefinition.PackedItem`), which goes into its inventory. |
| [`PlaceVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/PlaceVehicle/) | record | Puts a vehicle at `Position` (its origin) turned by `Rotation`, moving at `Velocity` (still by default; a mod's teleport; the agent's tip test). |
| [`PowerSource`](https://helix-dev0.github.io/meitou-mods/api/reference/PowerSource/) | enum | Where a vehicle's drive power comes from. |
| [`RampDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/RampDefinition/) | record | A ramp: a plate hinged along the deck's edge at `Hinge` (its `Side`. |
| [`RampExtension`](https://helix-dev0.github.io/meitou-mods/api/reference/RampExtension/) | record | A sliding plate's two telescoping sections as drawn (`RampDefinition.Extension`). |
| [`RampGate`](https://helix-dev0.github.io/meitou-mods/api/reference/RampGate/) | record | A ramp's gate: a wall across the ramp's whole width standing on its hinge line while the ramp is up, closing the deck's gap (a solid box the other vehicles meet); it sinks into the body before the plate moves and rises after it is stowed. |
| [`RampOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/RampOrder/) | record | The driver's Lower ramp / Raise ramp. |
| [`RampSide`](https://helix-dev0.github.io/meitou-mods/api/reference/RampSide/) | enum | The side of a vehicle's deck a ramp is hinged at and lowered from (`RampDefinition.Side`). |
| [`RampView`](https://helix-dev0.github.io/meitou-mods/api/reference/RampView/) | record struct | One of a vehicle's ramps as the display reads it. |
| [`ReadVehicleNotice`](https://helix-dev0.github.io/meitou-mods/api/reference/ReadVehicleNotice/) | record | The player has read the framework's notice number `Number` (the welcome window's button). |
| [`RecoilDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/RecoilDefinition/) | record | How a weapon's shots shake what carries it (`WeaponDefinition.Recoil`), as drawn only. |
| [`RecoverVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/RecoverVehicle/) | record | Recover on a flipped vehicle without a deck. |
| [`RefitVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/RefitVehicle/) | record | Fits a vehicle with `Components` (component id by slot id, as `SpawnVehicle.Components`) in place of all it has. |
| [`RefuelJobOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/RefuelJobOrder/) | record | The Refuelling job given to each of the player's characters named (the selection when none named; the vehicle menu's Refuel chosen with Shift held). |
| [`RefuelVehicleOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/RefuelVehicleOrder/) | record | Refuel on a vehicle whose tanks lack fuel they take (`VehicleRefuels`). |
| [`RemoveComponent`](https://helix-dev0.github.io/meitou-mods/api/reference/RemoveComponent/) | record | Takes the component out of `Slot` of a vehicle. |
| [`RemoveVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/RemoveVehicle/) | record | Takes a vehicle out of the world; its riders get out beside it. |
| [`RepairVehicleOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/RepairVehicleOrder/) | record | Repair on a damaged vehicle: each character (the selection when none named) not seated walks to the vehicle and mends it (`VehicleRepairs`). |
| [`RotorDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/RotorDefinition/) | record | A rotor drawn turning with an air vehicle. |
| [`RotorDrive`](https://helix-dev0.github.io/meitou-mods/api/reference/RotorDrive/) | enum | What turns a drawn rotor (`RotorDefinition.Drive`). |
| [`RotorSoundDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/RotorSoundDefinition/) | record | How an air vehicle's rotor sounds. |
| [`SceneHit`](https://helix-dev0.github.io/meitou-mods/api/reference/SceneHit/) | record struct | What a ray met first in the scene the vehicles collide with (`VehicleSystem.Raycast`), `Distance` units on. |
| [`ScrewDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/ScrewDefinition/) | record | A hull's screw beside its main one (`WaterHull.MoreScrews`). |
| [`SeatBodyOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatBodyOrder/) | record | A character carrying another (a person or an animal, awake or not) walks to the vehicle and puts it in `SeatIndex`. |
| [`SeatDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatDefinition/) | record | A place for a character: where its feet go in the vehicle's space, its name and the clip it holds there. |
| [`SeatJobOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/SeatJobOrder/) | record | A seat given as a job (a seat of the seat picker chosen with Shift held). |
| [`SetClockSpeed`](https://helix-dev0.github.io/meitou-mods/api/reference/SetClockSpeed/) | record | Tells how many seconds of game time pass in one of the player's (the game's speed, 1 the default). |
| [`SetCombatStance`](https://helix-dev0.github.io/meitou-mods/api/reference/SetCombatStance/) | record | Sets what the combat AI may do with a vehicle (`CombatStance`), in the middle of a fight too. |
| [`SetFlightHeight`](https://helix-dev0.github.io/meitou-mods/api/reference/SetFlightHeight/) | record | Sets the height an air vehicle flies at over the ground (`CruiseHeight`), `Metres` kept within `FlightHeights.Steps`; one in the air goes to it at once. |
| [`SetFuelTap`](https://helix-dev0.github.io/meitou-mods/api/reference/SetFuelTap/) | record | Switches one of a vehicle's fuel slot's tank's switches on or off (Use only on a regular tank) (`FuelTap`, `Taps`), or a built-in tank's (`Slot` its key, `built-in-0`..., `BuiltInTaps`). |
| [`SetSpeedControl`](https://helix-dev0.github.io/meitou-mods/api/reference/SetSpeedControl/) | record | Sets whose speed settings the world's vehicles go by. |
| [`SetSpeedLimit`](https://helix-dev0.github.io/meitou-mods/api/reference/SetSpeedLimit/) | record | Sets how fast a vehicle is taken by the player's move orders (`SpeedLimit`; not under direct control, nor by the combat AI). |
| [`SetVehicleCheat`](https://helix-dev0.github.io/meitou-mods/api/reference/SetVehicleCheat/) | record | Switches a cheat on or off (the console's `vehicle-nodamage` and the others, the debug menu). |
| [`SetVehicleCombat`](https://helix-dev0.github.io/meitou-mods/api/reference/SetVehicleCombat/) | record | The combat AI's setting for a vehicle (the dev console's test). |
| [`SetVehicleFuel`](https://helix-dev0.github.io/meitou-mods/api/reference/SetVehicleFuel/) | record | Sets a vehicle's fuel to `Litres`. |
| [`SetWeaponSwitch`](https://helix-dev0.github.io/meitou-mods/api/reference/SetWeaponSwitch/) | record | Sets one of the player's switches of a vehicle's weapon (`WeaponSwitch`). |
| [`ShellDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/ShellDefinition/) | record | A projectile of the framework's own that flies an arc and bursts (`VehicleShells`). |
| [`ShellView`](https://helix-dev0.github.io/meitou-mods/api/reference/ShellView/) | record | A shell in flight as the display gets it (`VehicleViews.Shells`). |
| [`ShotKind`](https://helix-dev0.github.io/meitou-mods/api/reference/ShotKind/) | enum | How a shot sounds (`ShotSoundDefinition.Kind`). |
| [`ShotSoundDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/ShotSoundDefinition/) | record | A shot's sound (`WeaponDefinition.Sound`). |
| [`ShoveVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/ShoveVehicle/) | record | A blow to a vehicle (a mod's blast or ram, the agent's shove test). |
| [`SkidSteering`](https://helix-dev0.github.io/meitou-mods/api/reference/SkidSteering/) | record | Steering by the two sides' drive instead of turning wheels (a tracked vehicle's, a skid loader's). |
| [`SlotDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotDefinition/) | record | A place on a vehicle that takes one component. |
| [`SlotView`](https://helix-dev0.github.io/meitou-mods/api/reference/SlotView/) | record struct | One of a vehicle's slots with the component installed in it (null. |
| [`SpawnVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/SpawnVehicle/) | record | Puts a vehicle of the registered definition `Definition` at `Position` facing `Yaw`. |
| [`SpeedLimit`](https://helix-dev0.github.io/meitou-mods/api/reference/SpeedLimit/) | enum | The player's limit on how fast a vehicle is taken by its orders (`SpeedLimit`, `SetSpeedLimit`). |
| [`SpinSoundDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/SpinSoundDefinition/) | record | A spinning weapon's continuous sound (`WeaponDefinition.SpinSound`). |
| [`StationGauge`](https://helix-dev0.github.io/meitou-mods/api/reference/StationGauge/) | record struct | A weapon station's figures (`StationView`). |
| [`StationTick`](https://helix-dev0.github.io/meitou-mods/api/reference/StationTick/) | class | A worked station in one tick, as its targeting and its weapons see it. |
| [`StationView`](https://helix-dev0.github.io/meitou-mods/api/reference/StationView/) | record | A weapon station as the display gets it (`VehicleSnapshot.Stations`). |
| [`SteeredCourse`](https://helix-dev0.github.io/meitou-mods/api/reference/SteeredCourse/) | record struct | The course of a vehicle under direct control, as its driver takes the point it is steered at (flat unit vectors in the world, X and Z). |
| [`StopVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/StopVehicle/) | record | Ends a vehicle's move order as a stop to its driver does (nothing without one under way, `VehicleSnapshot.Ordered`); an air vehicle then does where it stops what its mode says (`FlightModeOrder`). |
| [`StoreView`](https://helix-dev0.github.io/meitou-mods/api/reference/StoreView/) | record struct | An inventory of a vehicle as the display gets it (`VehicleSnapshot.Stores`). |
| [`StowVehicleItems`](https://helix-dev0.github.io/meitou-mods/api/reference/StowVehicleItems/) | record | Puts `Count` items of `Record` into a vehicle as a hand does. |
| [`TankView`](https://helix-dev0.github.io/meitou-mods/api/reference/TankView/) | record struct | One of a vehicle's tanks as the display reads it. |
| [`TiltVehicle`](https://helix-dev0.github.io/meitou-mods/api/reference/TiltVehicle/) | record | A test (the agent's `order launch`). |
| [`TopSpeeds`](https://helix-dev0.github.io/meitou-mods/api/reference/TopSpeeds/) | static class | The one place a vehicle's speeds come from. |
| [`TrackDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/TrackDefinition/) | record | A track unit: a belt of `Links` links running round its `Wheels` as far as the wheel it stands for rolls. |
| [`TrackWheel`](https://helix-dev0.github.io/meitou-mods/api/reference/TrackWheel/) | record | One of the wheels a track's belt runs round. |
| [`TurretWeapon`](https://helix-dev0.github.io/meitou-mods/api/reference/TurretWeapon/) | class | One of the game's turrets as a vehicle's weapon (`Of`). |
| [`VehicleAmmo`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleAmmo/) | static class | A vehicle's ammo store (`AmmoStore`, its size `VehicleDefinition.AmmoGrid`). |
| [`VehicleCheat`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleCheat/) | enum | The framework's cheats: switched for every vehicle of the world until it is left; not saved. |
| [`VehicleClaim`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleClaim/) | class | A mod's hold on a vehicle (`VehicleSystem.Claim`). |
| [`VehicleComponents`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleComponents/) | static class | A vehicle's installed components as the game has them. |
| [`VehicleDeckNav`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDeckNav/) | static class | A parked deck in the navmesh: a vehicle with a deck and ramps, one of them fully lowered, is a building anyone walks onto, its shape the boxes of `Shape`. |
| [`VehicleDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/) | record | A kind of vehicle a mod defines. |
| [`VehicleGauge`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleGauge/) | record | A vehicle's figures, as `VehicleSnapshot` has them. |
| [`VehicleGaugeSource`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleGaugeSource/) | class | Publishes the gauges of a server's vehicles (`VehicleGauges`). |
| [`VehicleGauges`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleGauges/) | record | The gauges, the third snapshot extra a server sends. |
| [`VehicleId`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleId/) | record struct | A vehicle in the world: a running number of the world, 0 for none. |
| [`VehicleInventories`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleInventories/) | static class | A vehicle's own item storage: the grids its definition gives (`InventoryDefinition`, one or `InventoryDefinition.Count`; without stacking every item a cell of its own, unless `InventoryDefinition.StackMult` gives a cell more; only the items of `InventoryDefinition.Only` where it names any), each opened as a container by its key (`Key`, resolved by `Find` as a ground bag's is. |
| [`VehicleLight`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleLight/) | record | A fixed lamp of a vehicle: a spot at `Position` of the vehicle's space shining along `Direction`, drawn as the game's outdoor lamps are (only at night), while the vehicle's lights are on auto and its driver sits in it. |
| [`VehicleLightsOrder`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleLightsOrder/) | record | Switches a vehicle's lights off, or back to auto. |
| [`VehicleMedium`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleMedium/) | enum | Where a vehicle moves: on the ground, on water or through the air. |
| [`VehicleMotion`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleMotion/) | record struct | What of a vehicle changes every tick it moves. |
| [`VehicleMotionSource`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleMotionSource/) | class | Publishes the motions of a server's vehicles (`VehicleMotions`). |
| [`VehicleMotions`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleMotions/) | record | The motions, the second snapshot extra a server sends beside the roster (`VehicleViews`). |
| [`VehicleMount`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleMount/) | record | A snap node on a vehicle's deck. |
| [`VehiclePart`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePart/) | record | A mesh drawn with the vehicle's body (the chassis, a seat). |
| [`VehiclePower`](https://helix-dev0.github.io/meitou-mods/api/reference/VehiclePower/) | record | A vehicle's drive power: an engine's watts, or the driver's by strength. |
| [`VehicleRole`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleRole/) | enum | Where a snapshot's vehicles come from. |
| [`VehicleSeat`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSeat/) | record | A character's place in a vehicle (the framework's state of the character, `Mod``1`). |
| [`VehicleSiege`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSiege/) | record | A besieger's vehicle (`VehicleSieges`), the framework's state of the character. |
| [`VehicleSnapshot`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshot/) | record | A vehicle as a tick publishes it. |
| [`VehicleSnapshots`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSnapshots/) | static class | The vehicles' part of the engine's snapshots, in the framework's terms. |
| [`VehicleState`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleState/) | static class | The vehicles in the engine's terms (docs/modding.md "Carriers"). |
| [`VehicleSystem`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleSystem/) | class | The vehicles: Meitou's own, the original has none. |
| [`VehicleTemplate`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTemplate/) | record | A named set of components a vehicle is fitted with all at once (`VehicleDefinition.Templates`). |
| [`VehicleTheft`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleTheft/) | enum | What another faction can do with a vehicle of a server's (`VehicleSnapshot.Theft`). |
| [`VehicleViews`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleViews/) | record | The vehicles as the snapshot has them (`Extras`, published by `VehicleSystem`). |
| [`VehicleWalkers`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleWalkers/) | class | The riders of walking seats (`SeatDefinition.Walks`) put at their places before the tick's animation, each in its own partition. |
| [`WalkerDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/WalkerDefinition/) | record | A ground vehicle that walks on legs instead of rolling on wheels (`VehicleDefinition.Walker`). |
| [`WaterHull`](https://helix-dev0.github.io/meitou-mods/api/reference/WaterHull/) | record | A water vehicle's hull: how deep it floats, how the water holds it and how fast it turns. |
| [`WeaponAiming`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponAiming/) | static class | The geometry of a carriage (`CarriageDefinition`). |
| [`WeaponDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponDefinition/) | record | What makes a component a weapon (`ComponentDefinition.Weapon`), or a weapon built into a station (`WeaponPlace.Weapon`). |
| [`WeaponFacts`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponFacts/) | record struct | What a weapon tells of itself each tick before its station aims (`IVehicleWeapon.Facts`). |
| [`WeaponGauge`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponGauge/) | record struct | A weapon's (`WeaponView`). |
| [`WeaponLook`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponLook/) | record struct | What the display shows of a weapon (`StationView.Looks`, from `IVehicleWeapon.Look`). |
| [`WeaponOperator`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponOperator/) | record struct | Who works a weapon station (`WeaponStationDefinition.Operator`). |
| [`WeaponPlace`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponPlace/) | record | A weapon's place on a station: in the frame of the station's carriage (its tilting frame's origin the elbow, +z the way it points), or in the station's space when the station has none (the weapon's own carriage stands there). |
| [`WeaponPosing`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponPosing/) | struct | What an `IWeaponPose` gets and may change of its station's carriage for a frame. |
| [`WeaponStation`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStation/) | record | A station as a vehicle has it (`VehicleDefinition.Stations`). |
| [`WeaponStationDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStationDefinition/) | record | Something that aims, on a vehicle or on a component (`VehicleDefinition.Stations`, `ComponentDefinition.Weapons`). |
| [`WeaponStatus`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponStatus/) | enum | Whether a weapon could fire now, else the first thing that keeps it from it (`WeaponView.Status`). |
| [`WeaponSwitch`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponSwitch/) | enum | The player's switches of a weapon (`SetWeaponSwitch`), both on by default. |
| [`WeaponTargeting`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTargeting/) | static class | The framework's choice of target for a station. |
| [`WeaponTick`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponTick/) | class | One weapon of a worked station in one tick (`IVehicleWeapon`). |
| [`WeaponView`](https://helix-dev0.github.io/meitou-mods/api/reference/WeaponView/) | record struct | A weapon of a station as the display gets it. |
| [`WheelDefinition`](https://helix-dev0.github.io/meitou-mods/api/reference/WheelDefinition/) | record | One wheel: a ray from its mount straight down the body holds the body up through a spring and a damper, and its tyre grips the ground it stands on. |
| [`WheelForces`](https://helix-dev0.github.io/meitou-mods/api/reference/WheelForces/) | record struct | A wheel's tyre at its last step, for the `vehicle wheels` diagnostics (world units. |
| [`WheelView`](https://helix-dev0.github.io/meitou-mods/api/reference/WheelView/) | record struct | A wheel as drawn: its steering turn (radians, positive toward the vehicle's +x), its roll about its axle (radians) and how far its centre sits below its mount (units). |
| [`WorkshopAsk`](https://helix-dev0.github.io/meitou-mods/api/reference/WorkshopAsk/) | record struct | A part about to be moved by hand, as a mod's `VehicleFrameworkMod.WorkshopRule` is asked about it. |
