using System.Numerics;
using HarmonyLib;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Replication;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Display;

/// <summary>
/// Keeps a joined player's riders in their seats' clips while their vehicle moves. A dedicated server sends no animation layers, so the
/// joined game picks them itself (<see cref="ReplicaAnimations"/>), taking a character's gait speed from how its position changes. It
/// does not know a seat's hold (the engine's own exception is for its sleigh alone), so a rider carried along ran on the spot through
/// the roof. Every seated rider is given a drawn velocity of zero, as the server's animation gives it. A walking seat (a puller, a
/// draught animal) keeps the velocity it is measured moving at. Display only.
/// </summary>
internal static class SeatedReplicas
{
    /// <summary>
    /// The riders of seats one sits in, in the frame being animated.
    /// </summary>
    static readonly HashSet<CharacterId> _seated = [];

    /// <summary>
    /// The engine's own drawn velocities for that frame, asked for everybody else.
    /// </summary>
    static Func<CharacterId, Vector3?>? _others;

    static readonly Func<CharacterId, Vector3?> _drawn = id => _seated.Contains(id) ? Vector3.Zero : _others!(id);

    static ModContext? _log;
    static bool _tried, _ran, _failed;

    /// <summary>
    /// Patches the engine's replica animations, once; only a joined player's game runs them. Refused, it is logged with its reason.
    /// </summary>
    internal static void Install(ModContext mod)
    {
        if (_tried) return;
        _tried = true;
        _log = mod;
        if (Patch(mod.Harmony) is { } reason) mod.LogError($"a joined player's riders run on the spot in a moving vehicle: {reason}");
    }

    /// <summary>
    /// The patch itself; null once it is in, else why it is not.
    /// </summary>
    internal static string? Patch(Harmony harmony)
    {
        try
        {
            var take = AccessTools.DeclaredMethod(typeof(ReplicaAnimations), nameof(ReplicaAnimations.Take),
                [typeof(WorldSnapshot), typeof(WorldSnapshot), typeof(Func<CharacterId, Vector3?>)]);
            if (take?.GetParameters() is not [{ Name: "current" }, _, { Name: "drawn" }])
                return "the engine's replica animations are not what they were";

            harmony.Patch(take, prefix: new HarmonyMethod(typeof(SeatedReplicas), nameof(BeforeTake)));
            return null;
        }
        catch (Exception e)
        {
            return $"{e.GetType().Name}: {e.Message}";
        }
    }

    /// <summary>
    /// The prefix, once a frame received: with anybody in a seat, the drawn velocities are asked through <see cref="_drawn"/>.
    /// </summary>
    static void BeforeTake(WorldSnapshot current, ref Func<CharacterId, Vector3?> drawn)
    {
        if (_failed) return;

        try
        {
            if (current.Extra<VehicleViews>() is not { } views) return;

            _seated.Clear();
            var vehicles = views.All;
            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                for (int s = 0; s < v.Riders.Length; s++)
                    if (!v.Riders[s].IsNone && !v.Definition.Seats[s].Walks) _seated.Add(v.Riders[s]);
            }

            if (_seated.Count == 0) return;

            (_others, drawn) = (drawn, _drawn);
            if (!_ran)
            {
                _ran = true;
                _log?.Log("the seated riders patch runs.");
            }
        }
        catch (Exception e)
        {
            _failed = true;
            _log?.LogError($"the seated riders patch failed and is off: {e}");
        }
    }
}
