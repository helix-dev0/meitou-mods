# SeatDefinition

Record in `VehicleFramework.Vehicles`

A place for a character: where its feet go in the vehicle's space, its name and the clip it holds there. One seat of a vehicle is the driver's; a vehicle's seats are taken in their order.

## Constructor

```csharp
SeatDefinition(Vector3 Position)
```

## Properties

### Position

```csharp
Vector3 Position { get; init; }
```

### Name

```csharp
string Name { get; init; }
```

The seat's name the interface shows (English, translated through [`VehicleDefinition.Translate`](https://helix-dev0.github.io/meitou-mods/api/reference/VehicleDefinition/); empty: "Seat" and its number).

### Driver

```csharp
bool Driver { get; init; }
```

Whether the character here drives.

### Clip

```csharp
string Clip { get; init; }
```

The ANIMATION record the character holds while seated: one of the game's, or one the mod's data adds.

### MovingClip

```csharp
string? MovingClip { get; init; }
```

The clip held instead while the vehicle moves (null: `Clip` always): a driver's hands on the wheel, a paddler's stroke.

### Cushion

```csharp
float Cushion { get; init; }
```

How high over `Position` the cushion's top is (units; the game's chair pose sits 4.5 over its feet): where an animal with an `AnimalClip` sits.

### Yaw

```csharp
float Yaw { get; init; }
```

Which way its rider faces, turned from straight ahead about the vehicle's up (radians; a bench along a side: a quarter turn). A gunner's too: give it its station's yaw for one who faces along the gun.

### Pitch

```csharp
float Pitch { get; init; }
```

How far its rider leans forward, the way it faces (radians; a motorcycle's rider over the tank): the whole pose is tilted about the seat's point.

### Secured

```csharp
bool Secured { get; init; }
```

Whether its rider is held in, by a cabin or belts (an open seat: false, a buggy's): an open seat's rider is thrown out as a ragdoll once the vehicle rolls past its side, or by a hard jolt; a held one stays in until the vehicle stops. What holds it in shuts it in: attackers strike the vehicle and not a held seat's rider, who fights from its seat with a crossbow only (a driver not at all while it drives); an open seat's rider is struck over the side and strikes back.

### Sheltered

```csharp
bool Sheltered { get; init; }
```

Whether its rider is out of the weather (a closed cabin): no dust, acid rain, gas or fire reaches it while it sits here. As `Secured` unless set.

### Animals

```csharp
bool Animals { get; init; }
```

Whether an animal may have this seat: it gets in or is put in as anyone, but drives nothing and works no weapon from it. An open seat takes one and a held one does not (not `Secured`), unless set.

### LoadsWeapons

```csharp
bool LoadsWeapons { get; init; }
```

Whether its rider loads the weapons it works from here by hand (a gunner's seat at the gun): whatever they are, they take their ammunition from its own inventory first and only then from the vehicle's ammo store. Off (the default), as for a pilot who fires them from afar, they have the ammo store alone. It is the seat's to say, never the weapon's or its station's (decided by the user).

### Side

```csharp
int Side { get; init; }
```

The side a character gets in and out on: -1 the body's -x side (starboard, its right), 1 its +x side (port, its left).

### Exit

```csharp
Vector3? Exit { get; init; }
```

Where its rider gets out, in the vehicle's space (its feet; a deck beside a cabin), or null for beside the body on `Side`.

### Walks

```csharp
bool Walks { get; init; }
```

Whether its rider walks along on the ground at the seat's point instead of sitting: one who pushes a hand cart by its bar. It plays the game's gait for the vehicle's speed (no `Clip`: a mod's clip replaces the whole body's, so its arms can't be posed over the gait), stands upright and is not the vehicle's load.

### Grip

```csharp
Vector3? Grip { get; init; }
```

For a seat that `Walks`: the middle of the bar its rider holds, in the vehicle's space. Each hand reaches for it in line with its shoulder. Null (the default): the arms swing as the gait has them.

### OnlyDown

```csharp
bool OnlyDown { get; init; }
```

Whether it is only for one who can't walk (out cold or crippled), put there by whoever carries it: nobody boards it or has it as a job. Who comes to in it stays.

## Fields

### AnimalClip

```csharp
const string AnimalClip = "vehicle ride"
```

The ANIMAL_ANIMATION record an animal holds while seated, when its own `animations` list has one of this name: a clip a mod's data adds (docs/seats-and-cargo.md "Animals"), its origin on the cushion against the backrest. An animal without one stands in its idles, its feet at `Position`.
