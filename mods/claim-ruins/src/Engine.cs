using System.Collections;
using System.Reflection;
using HarmonyLib;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace ClaimRuins;

/// <summary>
/// The engine's non-public members the mod uses (read at v0.56.0 and v0.57.0), all looked up at start.
/// </summary>
static class Engine
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    static readonly Type Fixtures = typeof(FixtureRegistry);

    static Type s_property = null!;
    static ConstructorInfo s_newProperty = null!;
    static FieldInfo s_properties = null!, s_byBuilding = null!, s_scope = null!;
    static PropertyInfo s_construction = null!, s_owner = null!, s_importedTowns = null!;
    static MethodInfo s_dropOwned = null!, s_dropDerived = null!, s_registerConstruction = null!, s_purchase = null!, s_takeOver = null!, s_indexBuilding = null!,
        s_giveHouse = null!, s_giveFixtures = null!, s_removeBuilding = null!, s_resetState = null!, s_registerBuilding = null!, s_bind = null!,
        s_isHuman = null!, s_operatorStep = null!, s_removeTown = null!, s_placeBuilding = null!, s_findFaction = null!;

    public static Type RconWorldEdits { get; private set; } = null!;

    public static void Resolve()
    {
        s_property = Fixtures.GetNestedType("Property", Any) ?? throw new MissingMemberException(nameof(FixtureRegistry), "Property");
        s_newProperty = s_property.GetConstructor([typeof(PopulationData), typeof(int), typeof(TownBuilding), typeof(int)])
            ?? throw new MissingMethodException("FixtureRegistry.Property", ".ctor");
        s_construction = s_property.GetProperty("Construction") ?? throw new MissingMemberException("FixtureRegistry.Property", "Construction");
        s_owner = s_property.GetProperty("Owner") ?? throw new MissingMemberException("FixtureRegistry.Property", "Owner");
        s_properties = Field(Fixtures, "_properties");
        s_byBuilding = Field(Fixtures, "_byBuilding");

        s_dropOwned = Method(Fixtures, "DropOwnedLists");
        s_dropDerived = Method(Fixtures, "DropDerivedLists");
        s_registerConstruction = Method(Fixtures, "RegisterTownConstruction", typeof(World), s_property, typeof(bool?));
        s_purchase = Method(Fixtures, "Purchase", typeof(World), s_property, typeof(int));
        s_takeOver = Method(Fixtures, "TakeOver", typeof(World), s_property, typeof(int));
        s_indexBuilding = Method(Fixtures, "IndexBuilding", typeof(string), typeof(List<Fixture>));
        s_giveHouse = Method(Fixtures, "GiveHouse", typeof(World), typeof(string), typeof(int));
        s_giveFixtures = Method(Fixtures, "GiveFixtures", typeof(string), typeof(int));
        s_removeBuilding = Method(Fixtures, "RemoveBuilding", typeof(World), typeof(string));
        s_resetState = Method(Fixtures, "ResetState", typeof(PopulationData), typeof(int), typeof(HashSet<string>));
        s_registerBuilding = Method(Fixtures, "RegisterBuilding", typeof(World), typeof(PopulationData), typeof(int), typeof(TownBuilding), typeof(int));
        s_bind = Method(Fixtures, "Bind", typeof(World), typeof(bool), typeof(bool));

        s_isHuman = Method(typeof(PlayerRoster), "IsHuman", typeof(int));
        s_operatorStep = Method(typeof(World), "RunOperatorStep", typeof(Action));
        s_removeTown = Method(typeof(BuildingRegistry), "RemoveTown", typeof(PlayerTown));
        s_placeBuilding = Method(typeof(ItemSlots), "PlaceBuilding", typeof(World), typeof(PopulationData), typeof(int), typeof(TownBuilding));

        s_importedTowns = typeof(BuildingRegistry).GetProperty("ImportedTownInstances", Any)
            ?? throw new MissingMemberException(nameof(BuildingRegistry), "ImportedTownInstances");

        RconWorldEdits = GameType("RconWorldEdits");
        s_scope = Field(RconWorldEdits, "<scope>P");   // the primary constructor's parameter
        s_findFaction = Method(GameType("RconTargets"), "Faction", typeof(World), typeof(PopulationData), typeof(string),
            typeof(PlayerFaction).MakeByRefType(), typeof(string).MakeByRefType());
    }

    public static MethodInfo Method(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, Any, parameters) ?? throw new MissingMethodException(type.Name, name);

    static FieldInfo Field(Type type, string name) => type.GetField(name, Any) ?? throw new MissingFieldException(type.Name, name);

    static Type GameType(string name) =>
        AccessTools.TypeByName("Meitou.Game.Multiplayer." + name) ?? throw new TypeLoadException("Meitou.Game.Multiplayer." + name);

    static object? Call(MethodInfo method, object? on, params object?[] args) =>
        method.Invoke(on, BindingFlags.DoNotWrapExceptions, null, args, null);

    #region World and console

    /// <summary>The loaded world behind the server console; null while there is none.</summary>
    public static (World World, PopulationData Data)? Scope(object edits) => ((Func<(World, PopulationData)?>)s_scope.GetValue(edits)!)();

    /// <summary>Runs a change at a tick boundary, as the engine's own operator commands do.</summary>
    public static void OperatorStep(World world, Action action) => Call(s_operatorStep, world, action);

    public static PlayerFaction? FindFaction(World world, PopulationData data, string query, out string error)
    {
        object?[] args = [world, data, query, null, null];
        bool found = (bool)Call(s_findFaction, null, args)!;
        error = args[4] as string ?? "";
        return found ? (PlayerFaction)args[3]! : null;
    }

    public static bool IsHuman(World world, int faction) => (bool)Call(s_isHuman, world.Players, faction)!;

    public static void RemoveTown(World world, PlayerTown town) => Call(s_removeTown, world.Buildings, town);

    /// <summary>The instance ids of the player's towns the save holds, of which the engine takes the gone ones out at its next save.</summary>
    public static HashSet<string> ImportedTowns(World world) => (HashSet<string>)s_importedTowns.GetValue(world.Buildings)!;

    #endregion

    #region Town buildings

    static IDictionary Properties(FixtureRegistry f) => (IDictionary)s_properties.GetValue(f)!;

    /// <summary>The engine's ownership record of a town building; null for one it keeps none for (a wall, a gate, a turret).</summary>
    public static object? PropertyOf(FixtureRegistry f, string key) => Properties(f)[key];

    public static BuildSite? RepairSite(object property) => (BuildSite?)s_construction.GetValue(property);

    public static void DropRepairSite(object property) => s_construction.SetValue(property, null);

    /// <summary>
    /// An ownership record for a building the engine keeps none for (RegisterProperty leaves out gates, walls and whatever is no house), indexed so
    /// that a save writes it and a repair hangs its doors.
    /// </summary>
    public static object AddProperty(FixtureRegistry f, PopulationData data, int site, TownBuilding b, int owner)
    {
        object property = s_newProperty.Invoke([data, site, b, owner]);
        Properties(f)[b.Key] = property;
        Call(s_dropOwned, f);
        return property;
    }

    public static void Index(FixtureRegistry f, string key)
    {
        if (!((IDictionary)s_byBuilding.GetValue(f)!).Contains(key)) Call(s_indexBuilding, f, key, new List<Fixture>());
    }

    public static void AddRepairSite(FixtureRegistry f, World world, object property) => Call(s_registerConstruction, f, world, property, null);

    public static void Purchase(FixtureRegistry f, World world, object property, int faction) => Call(s_purchase, f, world, property, faction);

    public static void TakeOver(FixtureRegistry f, World world, object property, int faction) => Call(s_takeOver, f, world, property, faction);

    /// <summary>Gives a standing building, its doors, containers and items to a faction.</summary>
    public static void Give(FixtureRegistry f, World world, TownBuilding b, int faction)
    {
        if (PropertyOf(f, b.Key) is not null)
        {
            Call(s_giveHouse, f, world, b.Key, faction);
            return;
        }

        Call(s_giveFixtures, f, b.Key, faction);
        world.ItemSlots.TransferBuilding(world, b, faction);
    }

    /// <summary>Forgets a building's state in this world, as the level editor's removal does.</summary>
    public static void Forget(FixtureRegistry f, World world, string key) => Call(s_removeBuilding, f, world, key);

    /// <summary>Drops the saved states of the buildings and marks them to be saved as the town's again.</summary>
    public static void ResetState(FixtureRegistry f, PopulationData data, int site, HashSet<string> keys) => Call(s_resetState, f, data, site, keys);

    public static void Register(FixtureRegistry f, World world, PopulationData data, int site, TownBuilding b)
    {
        Call(s_registerBuilding, f, world, data, site, b, data.FactionOfSite(site));
        Call(s_placeBuilding, world.ItemSlots, world, data, site, b);
    }

    public static void Refresh(FixtureRegistry f, World world)
    {
        Call(s_bind, f, world, false, true);   // returned, wholeCamp: the engine's own defaults
        Call(s_dropDerived, f);
        Call(s_dropOwned, f);
    }

    #endregion
}
