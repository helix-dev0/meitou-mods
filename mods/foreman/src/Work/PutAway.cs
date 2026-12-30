using Foreman.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>
/// Takes left-over materials out of people's packs. The game does this itself (the squad AI's "Ditch items", 242), but only for someone with nothing to
/// do, and a managed worker always has something: what a machine did not need stays in the pack and leaves no room for the next load. The trip is the
/// game's own, run as a step of the job they are at, as its builders make room (<c>ProductionSystem.MakeRoom</c>), so they go on with it after.
/// </summary>
static class PutAway
{
    /// <summary>How many game hours they carry something first: it is often for the next machine on the round.</summary>
    const double Patience = 0.5;

    /// <param name="laden">By person: since when they carry leftovers, and how many units at the last trip (0: none yet).</param>
    /// <param name="stores">The storages open to this person.</param>
    public static void Step(World world, Worker worker, SortedDictionary<ulong, (double Since, int Units)> laden, IEnumerable<string> stores)
    {
        var cold = worker.Cold;
        if (cold.Running is { Row: TaskType.DitchAllResources }) return;

        var left = cold.Inventory is { } inv && (SquadAiRules.For(world, cold) & SquadAi.Ditch) != 0 ? Leftovers(world, worker, inv) : [];
        var here = world.Characters.Next[worker.Slot].Position;
        string? to = left.Count == 0 ? null : stores.Select(world.Machines.Find).OfType<Machine>()
            .Where(m => left.Exists(i => ProductionSystem.DitchesInto(m, i)))
            .OrderBy(m => System.Numerics.Vector3.DistanceSquared(m.Position, here)).ThenBy(m => m.Site, StringComparer.Ordinal).FirstOrDefault()?.Site;
        if (to is null)
        {
            laden.Remove(worker.Lasting);
            return;
        }

        int units = left.Sum(i => i.Quantity);
        // Not carried for long yet, or the last trip put nothing away: later.
        if (!laden.TryGetValue(worker.Lasting, out var was) || was.Units > 0 && units >= was.Units) laden[worker.Lasting] = was = (world.GameHours, 0);
        if (world.GameHours - was.Since < Patience || cold.InCombat || cold.OrderQueue.Count > 0) return;
        if (PermaJobs.ListJob(cold, (CharacterTask)world.Characters.Next[worker.Slot].Task) is not { Implicit: false } job || job.Row is not
            (TaskType.OperateMachinery or TaskType.OperateStorage or TaskType.OperateAutomaticMachinery or TaskType.UseTrainingDummy)) return;

        if (TaskStart.Start(world, worker.Slot, new TaskRequest(CharacterTask.Haul, TaskType.DitchAllResources, TaskSource.Job) { Site = to, Job = job.Job })
            == StartResult.Started) laden[worker.Lasting] = was with { Units = units };
    }

    /// <summary>
    /// Materials they carry that nothing they are doing needs: not what the machine they are at takes or makes, nor what the storage of their trip takes.
    /// Food stays: it is their own.
    /// </summary>
    static List<ItemInstance> Leftovers(World world, Worker worker, Inventory inv)
    {
        var at = worker.Cold.OperateSite is { } site ? world.Machines.Find(site) : null;
        var trip = worker.Cold.HaulTo is { } to ? world.Machines.Find(to) : null;
        return [.. ProductionSystem.Ditchable(world, worker.Cold, inv).Where(i => i.ItemFunction != FeedSystem.FoodFunction
            && !(at is not null && (at.Inputs.Any(n => n.Item == i.Record) || ProductionSystem.Makes(at, i.Record)))
            && !(trip is not null && ProductionSystem.DitchesInto(trip, i)) && !ProductionSystem.ForBuilding(world, worker.Slot, i))];
    }
}
