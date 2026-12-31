using System.Collections;
using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;

namespace ClaimRuins;

/// <summary>
/// The Claim button on a building of an unclaimed ruin. It is the game's own "Abandoned: Claim" line, which it shows for what a dissolved clan left:
/// the server publishes a ruin as claimable the same way (PropertyTransfers.ClaimListingOf) and answers the same command (PropertyTransfers.Claim).
/// The client only gets a tooltip of its own and a Yes/No box, which the game asks for Buy but not for Claim.
/// </summary>
static class Button
{
    /// <summary>
    /// Marks a ruin's claim among the game's property references: an outpost's number is above 0 and a house's is 0 (PropertyRef.IsHouse).
    /// </summary>
    const int RuinMark = -1;

    /// <summary>
    /// The same for a ruin the server's rules keep from being claimed: a press asks nothing and says why.
    /// </summary>
    const int ForbiddenMark = -2;

    static readonly Type Panel = AccessTools.TypeByName("Meitou.Game.Building.PropertyGifts") ?? throw new TypeLoadException("PropertyGifts");
    static readonly Type Interface = AccessTools.TypeByName("Meitou.Game.PlayerInterface") ?? throw new TypeLoadException("PlayerInterface");
    static readonly Type Line = AccessTools.Inner(Interface, "HudLine") ?? throw new TypeLoadException("PlayerInterface.HudLine");
    static readonly PropertyInfo Tooltip = AccessTools.Property(Line, "Tooltip") ?? throw new MissingMemberException("HudLine", "Tooltip");
    static readonly FieldInfo Player = AccessTools.Field(Panel, "<player>P") ?? throw new MissingFieldException("PropertyGifts", "player");
    static readonly MethodInfo PressClaim = Engine.Method(Panel, "PressClaim", typeof(string));
    static readonly MethodInfo Confirm = Engine.Method(Interface, "Confirm", typeof(string), typeof(string), typeof(Action), typeof(string),
        typeof((string, Action)?), typeof(string), typeof(bool), typeof(long));

    public static void Apply(Harmony harmony)
    {
        var transfers = AccessTools.TypeByName("Meitou.Simulation.Construction.PropertyTransfers") ?? throw new TypeLoadException("PropertyTransfers");
        harmony.Patch(Engine.Method(transfers, "ClaimListingOf", typeof(World), typeof(string), typeof(int)), postfix: Mine(nameof(OfferRuin)));
        harmony.Patch(Engine.Method(transfers, "Claim", typeof(World), typeof(PlayerSeat), typeof(PropertyClaimCommand)), prefix: Mine(nameof(ClaimRuin)));
        harmony.Patch(Engine.Method(Panel, "AddClaimLine", typeof(PropertyListing), typeof(List<>).MakeGenericType(Line)), postfix: Mine(nameof(Describe)));
        harmony.Patch(PressClaim, prefix: Mine(nameof(AskFirst)));
    }

    static HarmonyMethod Mine(string name) => new(typeof(Button), name);

    #region Server

    /// <summary>
    /// Publishes an unclaimed ruin as claimable to a seat whose panel shows one of its buildings. Runs at every publish while one is shown.
    /// </summary>
    static void OfferRuin(World world, string? building, int faction, ref PropertyListing? __result)
    {
        if (__result is not null || building is null || world.Players.Of(faction) is not { Exists: true, Dissolved: false }) return;
        if (world.SystemOf<PopulationSystem>()?.Data is not { } data || Commands.UnclaimedRuinOf(data, building) is not { } site) return;

        int unfinished = 0;
        foreach (var b in site.Buildings)
            if (world.Fixtures.IsDestroyed(b)) unfinished++;

        __result = new(building, new PropertyRef(Commands.Forbidden(data, site, faction) is null ? RuinMark : ForbiddenMark, building), site.Town.Name, new PropertyPreview(site.Buildings.Count, unfinished, 0, 0, 0, 0));
    }

    /// <summary>
    /// A press of Claim on a ruin, checked again here: whatever the client sent, the ruin must be free and the player's character near.
    /// </summary>
    static bool ClaimRuin(World world, PlayerSeat seat, PropertyClaimCommand command)
    {
        if (command.Property.Town is not (RuinMark or ForbiddenMark)) return true;

        world.Post(command, ClaimText(world, seat, command.Property.Building));
        return false;
    }

    /// <summary>
    /// Claims the ruin for the seat's faction when it may; what to tell the faction either way.
    /// </summary>
    static string ClaimText(World world, PlayerSeat seat, string building)
    {
        if (seat.Faction is not { Exists: true, Dissolved: false } faction || world.SystemOf<PopulationSystem>()?.Data is not { } data
            || Commands.RuinOf(data, building) is not { } site) return "Nobody can claim that.";

        string name = site.Town.Name;
        if (Commands.Forbidden(data, site, faction.Index) is { } rule) return $"Can't claim {name}: {rule}.";
        if (!Near(world, faction.Index, site)) return $"A character of your faction must be near {name} to claim it.";

        return Commands.ClaimFor(world, data, site, faction.Index, $"{seat.Name} pressed Claim on {building}") is { } why ? $"Can't claim {name}: {why}." : $"{seat.Name} claimed {name}.";
    }

    /// <summary>
    /// The game's own rule for a claim (PropertyTransfers.Near, ClaimReach): a living character within 1000 of one of the buildings.
    /// </summary>
    static bool Near(World world, int faction, TownSite site)
    {
        const float reach = 1000;
        var table = world.Characters;
        for (int slot = 0; slot < table.HighWater; slot++)
        {
            if (!table.Next[slot].Alive || table.Cold(slot) is not { DiedTick: < 0 } cold || cold.Faction != faction) continue;

            var at = table.Next[slot].Position;
            if (site.Buildings.Any(b => Vector2.DistanceSquared(new(b.Position.X, b.Position.Z), new(at.X, at.Z)) <= reach * reach)) return true;
        }

        return false;
    }

    #endregion

    #region Client

    /// <summary>
    /// The claim the panel showed last (the press names only the building), and whether its Yes was pressed.
    /// </summary>
    static PropertyListing? s_shown;
    static bool s_confirmed;

    static void Describe(PropertyListing listing, object stats)
    {
        s_shown = listing;
        if (listing.Property.Town is not (RuinMark or ForbiddenMark)) return;

        var lines = (IList)stats;
        object line = lines[^1]!;
        var p = listing.Preview;
        Tooltip.SetValue(line, listing.Property.Town == ForbiddenMark ? $"{listing.Name} is abandoned, but this server's rules keep you from claiming it. Press to see why."
            : $"{listing.Name} is abandoned. Claim it for your faction, free: a character of yours must be near it and nobody else in it.\n\n"
            + $"Included: all {p.Buildings} buildings, walls and gate too. {p.Unfinished} destroyed: repair with Build and materials. Its chests don't refill once it is yours.");
        lines[^1] = line;
    }

    static bool AskFirst(object __instance, string instance, ref bool __result)
    {
        if (s_confirmed || s_shown is not { } shown || shown.Building != instance || shown.Property.Town != RuinMark) return true;

        Action yes = () =>
        {
            s_confirmed = true;
            try
            {
                PressClaim.Invoke(__instance, [instance]);
            }
            finally
            {
                s_confirmed = false;
            }
        };
        // Two lines are what the box shows without scrolling; the tooltip says what is included.
        Confirm.Invoke(Player.GetValue(__instance), [shown.Name, "Claim this ruin? Its chests won't refill, and raids can come to it.", yes, "Yes", null, "No", false, 0L]);
        __result = true;
        return false;
    }

    #endregion
}
