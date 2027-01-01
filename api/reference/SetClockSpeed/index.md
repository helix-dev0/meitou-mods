# SetClockSpeed

Record in `VehicleFramework.Vehicles`, a `SimCommand`, `IPausedCommand`

Tells how many seconds of game time pass in one of the player's (the game's speed, 1 the default): a held button is told from a click by the player's time. Taken while paused too.

## Constructor

```csharp
SetClockSpeed(float Speed)
```

## Properties

### Speed

```csharp
float Speed { get; init; }
```
