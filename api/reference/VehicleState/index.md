# VehicleState

Static class in `VehicleFramework.Vehicles`

The vehicles in the engine's terms (docs/modding.md "Carriers"): a vehicle's carrier id, and the framework's own state of a character read off it (its seat and its siege in the character's mod state, its deck place as the engine's carrier place).

## Methods

### Vehicle

```csharp
static VehicleId? Vehicle(CarrierId carrier)
```

The vehicle a carrier id names; null for another mod's carrier or none.

### get_Carrier

```csharp
static CarrierId get_Carrier(VehicleId id)
```

### get_Riding

```csharp
static VehicleSeat? get_Riding(CharacterCold cold)
```

### get_Deck

```csharp
static DeckPlace? get_Deck(CharacterCold cold)
```

### get_Besieging

```csharp
static VehicleId? get_Besieging(CharacterCold cold)
```
