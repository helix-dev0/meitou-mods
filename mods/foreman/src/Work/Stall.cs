using Foreman.Core;
using Meitou.Simulation;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>
/// Calls someone off a listed job that goes nowhere: the game holds them on it for as long as it says it can run, whether or not it can be done (a trip
/// whose walk never starts, a machine they have no room to empty). Watched at every step, from what is saved (<see cref="ClanMemory.Still"/>) and the
/// world alone.
/// </summary>
static class Stall
{
    /// <returns>True when someone was: their list is to be written anew, without the job (<see cref="ClanMemory.Barred"/>).</returns>
    public static bool Step(World world, Crew crew, ClanMemory memory)
    {
        bool called = false;
        foreach (var worker in crew.Workers)
        {
            var cold = worker.Cold;
            var task = (CharacterTask)world.Characters.Next[worker.Slot].Task;
            // Working, on an errand or an order, down, fighting, doing something else, or waiting for a crew (the game ends that itself).
            if (worker.Data.Original is not { Written: true } || cold.Operating || cold.CoworkersSince is not null || cold.InCombat
                || cold.OrderQueue.Count > 0 || BaseReader.StateOf(world, worker) != PersonState.Free
                || task is not (CharacterTask.Idle or CharacterTask.Operate or CharacterTask.Haul))
            {
                memory.Still.Remove(worker.Lasting);
                continue;
            }
            // Between two starts of a job they stand with no task, which does not end the watch.
            if (PermaJobs.ListJob(cold, task) is not { Implicit: false } run || run.Job >= cold.Jobs.Count) continue;
            var job = cold.Jobs[run.Job];
            if (Recall.KindOf(job.Type) is not { } kind || kind is not (JobKind.Operate or JobKind.Auto or JobKind.Haul or JobKind.Train))
            {
                memory.Still.Remove(worker.Lasting);
                continue;
            }

            // A power cut is waited out; the plan closes a station that stays without.
            if (kind == JobKind.Operate && job.Site is { } site && world.Machines.Find(site) is { } machine
                && !world.SystemOf<ProductionSystem>()!.MachinePowered(world, machine))
            {
                memory.Still.Remove(worker.Lasting);
                continue;
            }

            var at = world.Characters.Next[worker.Slot].Position;
            var still = Planner.Watch(memory.Still.TryGetValue(worker.Lasting, out var was) ? was : null, job.Site ?? "", at.X, at.Z, world.GameHours);
            if (!Planner.Stalled(still))
            {
                memory.Still[worker.Lasting] = still;
                continue;
            }

            memory.Still.Remove(worker.Lasting);
            memory.Barred[new Bar(worker.Lasting, kind, job.Site ?? "")] = world.GameHours + Planner.BarHours;
            called = true;
        }
        return called;
    }
}
