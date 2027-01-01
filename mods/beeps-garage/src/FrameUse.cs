using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Movement;
using VehicleFramework.Vehicles;

namespace BeepsGarage;

/// <summary>
/// Setting a vehicle's frame down: a right click on the item in a player character's inventory, at a garage of that character's clan (the
/// wagon's anywhere). The engine runs it in the serial step of whoever runs the world (the server, for a joined player), and only for a character of the clicking
/// player's own. What appears has no parts yet.
/// </summary>
static class FrameUse
{
    /// <summary>The frames and what each becomes.</summary>
    public static (PartRow Frame, string Vehicle)[] Rows =>
    [
        (Parts.RatFrame, Vehicles.RatId), (Parts.BonesFrame, Vehicles.BonesId), (Parts.PumaFrame, Vehicles.PumaId),
        (Parts.HaloFrame, Vehicles.HaloId), (Parts.WagonFrame, Vehicles.WagonId), (Parts.SpeederFrame, Vehicles.SpeederId),
    ];

    static readonly IReadOnlyDictionary<string, string> NoParts = new Dictionary<string, string>();

    public static void Register(ModContext context)
    {
        foreach (var (frame, vehicle) in Rows)
        {
            var ground = Placement.Ground.Of(Vehicles.All.First(v => v.Id == vehicle).Stocked);
            context.AddItemUse(frame.Id, use => SetDown(context, use, vehicle, frame, ground));
        }
    }

    /// <summary>Always true: the click is used, so a refused frame stays where it was.</summary>
    static bool SetDown(ModContext context, ItemUse use, string vehicle, PartRow frame, Placement.Ground ground)
    {
        var world = use.World;
        if (!world.Characters.TryResolveNext(use.User, out int slot)) return true;
        var vehicles = world.SystemOf<VehicleSystem>();
        if (world.Characters.Cold(slot) is not { } cold || vehicles is null) return true;

        ref readonly var hot = ref world.Characters.Next[slot];
        var from = hot.Position;
        float yaw = hot.Yaw;
        string item = context.Tr(frame.Name);
        if (State(cold, hot) is { } state)
        {
            world.PostAbout(cold, context.Tr(state, cold.Name, item));
            return true;
        }

        if (!frame.Anywhere && Garage.At(world, from, cold.Faction) is null)
        {
            world.PostAbout(cold, context.Tr("{1} can set a {2} down only at a finished garage of your clan.", cold.Name, item));
            return true;
        }

        Vector3 spot = default;
        var blocked = world.Sight.InsideRealInterior(from + Vector3.UnitY)
            ? Placement.Blocked.Indoors
            : Placement.Find(world.Walkability, from, yaw, ground, Standing(world, vehicles), world.Sight.InsideRealInterior, out spot);
        // Never where its parts could not be fitted afterwards.
        if (blocked == Placement.Blocked.None && !frame.Anywhere && Garage.At(world, spot, cold.Faction) is null)
            blocked = Placement.Blocked.Outside;
        if (blocked != Placement.Blocked.None)
        {
            world.PostAbout(cold, context.Tr(blocked switch
            {
                Placement.Blocked.Water => "{1} cannot set down a {2} in water.",
                Placement.Blocked.Indoors => "{1} cannot set down a {2} indoors.",
                Placement.Blocked.Outside => "{1} must face into the garage to set down a {2}.",
                _ => "There is no room for the {2} in front of {1}.",
            }, cold.Name, item));
            return true;
        }

        // An empty list of parts: none at all, not each slot's stock one.
        var id = vehicles.Spawn(world, vehicle, spot, yaw, NoParts);
        if (id.IsNone)
        {
            world.PostAbout(cold, context.Tr("{1} cannot set down a {2} here.", cold.Name, item));
            return true;
        }

        // On a server it belongs to the clan of whoever set it down.
        vehicles.SetOwner(world, id, cold.Faction);
        // The item goes only for a vehicle that is really there; if it cannot be taken, the vehicle goes again, so there is never both.
        if (!use.Inventory.RemoveOne(use.Item)) vehicles.Remove(world, id);
        return true;
    }

    /// <summary>Why this character cannot set a frame down as they are ({1} their name, {2} the frame), or null.</summary>
    static string? State(CharacterCold cold, in CharacterHot hot)
    {
        if (!cold.CarriedBy.IsNone) return "{1} is being carried and cannot set down a {2}.";
        if (!hot.Alive || CharacterFacts.Down(cold) || cold.Medical is { Crawling: true }) return "{1} is in no state to set down a {2}.";
        if (cold.IsImprisoned) return "{1} is locked up and cannot set down a {2}.";
        if (cold.Riding is not null || cold.Deck is not null) return "{1} must get off the vehicle first.";
        if (cold.InSomething != Meitou.Simulation.Locks.HeldState.None || Seated(hot, cold)) return "{1} must get up first.";
        if (cold.WaterState != 0) return "{1} cannot set down a {2} in water.";
        return null;
    }

    /// <summary>The movement system's rule for a character sitting or resting where they are.</summary>
    static bool Seated(in CharacterHot hot, CharacterCold cold) => ((MoveFlags)hot.Flags & MoveFlags.HasPath) == 0
        && (hot.Task == (byte)CharacterTask.Rest
            || hot.Task == (byte)CharacterTask.Operate && cold.Running is { Implicit: true, Row: TaskType.SitAround } run
            && run.Runs(CharacterTask.Operate));

    static List<Placement.Plan> Standing(World world, VehicleSystem vehicles)
    {
        var plans = new List<Placement.Plan>();
        if (vehicles.Publish(world) is not VehicleViews views) return plans;
        foreach (var v in views.All) plans.Add(new(v.Position, v.Rotation, Placement.Ground.Of(v.Definition)));
        return plans;
    }
}
