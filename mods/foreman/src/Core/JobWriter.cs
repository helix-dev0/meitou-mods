using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Production;

namespace Foreman.Core;

/// <summary>
/// Rewrites a character's job list without disturbing the job they are on, as the game's own remove and move do
/// (ProductionSystem.Jobs.cs, RemoveJob and MoveJobTo): a kept job stays the same entry, the running job's index follows it, and only a running
/// job that is no longer wanted ends. The jobs switch is the player's and stays as it is.
/// </summary>
static class JobWriter
{
    /// <summary>
    /// Makes the list exactly <paramref name="wanted"/>, in that order. False: it was so already and nothing was touched, not even a replan.
    /// Serial phases and the paused command step only, and never for a suspended or departed character (<see cref="Roster"/> gives neither).
    /// </summary>
    public static bool Write(World world, int slot, CharacterCold cold, IReadOnlyList<PermaJob> wanted)
    {
        if (world.Characters.Phase == TablePhase.Parallel) throw new InvalidOperationException("Job lists are written in the serial phases only.");

        // Which entry of the list each wanted job is, and the other way round.
        var next = new PermaJob[wanted.Count];
        var to = new int[cold.Jobs.Count];
        Array.Fill(to, -1);
        for (int w = 0; w < next.Length; w++)
        {
            next[w] = wanted[w];
            int from = IndexOf(cold.Jobs, to, wanted[w]);
            if (from < 0) continue;

            to[from] = w;
            if (cold.Jobs[from].Equals(wanted[w])) next[w] = cold.Jobs[from];
        }
        if (Same(cold.Jobs, next)) return false;

        // The engine's own remove, which ends the task of a running job that goes and moves the index down.
        for (int k = to.Length - 1; k >= 0; k--)
            if (to[k] < 0) ProductionSystem.RemoveJob(world, slot, k);

        int[] kept = [.. to.Where(t => t >= 0)];
        cold.Jobs.Clear();
        cold.Jobs.AddRange(next);
        if (cold.Running is { Source: TaskSource.Job, Implicit: false, Job: >= 0 } run && run.Job < kept.Length && kept[run.Job] != run.Job)
            cold.Running = run with { Job = kept[run.Job] };
        DecisionSystem.Replan(cold);
        return true;
    }

    /// <summary>A job of a type that is not one of the game's: another mod's (or the player's through it). Foreman keeps it and never makes one.</summary>
    public static bool IsForeign(PermaJob job) => !Enum.IsDefined(job.Type);

    /// <summary>The job the game itself gives a slave and takes away (<see cref="Meitou.Simulation.Kidnap.ObedientSlave"/>): Foreman never makes one,
    /// keeps one that is there, and never gives back one from an old list.</summary>
    public static bool IsGames(PermaJob job) => job.Type == Meitou.Data.Gameplay.Ai.TaskType.SlaveObedience;

    /// <summary>Another mod's job or the game's own: it stays as it is whatever the plan.</summary>
    public static bool IsKept(PermaJob job) => IsForeign(job) || IsGames(job);

    /// <summary>
    /// What someone Foreman lets go gets back: <paramref name="own"/>, their list from before, with the other mods' jobs as they are <paramref
    /// name="now"/>. One taken off meanwhile stays off; one given meanwhile is kept, at the end, where the game puts a new job.
    /// </summary>
    public static List<PermaJob> GiveBack(IEnumerable<PermaJob> own, IReadOnlyList<PermaJob> now)
    {
        List<PermaJob> back = [], others = [.. now.Where(IsKept)];
        foreach (var job in own)
        {
            if (IsGames(job)) continue;
            if (!IsForeign(job)) back.Add(job);
            else if (others.FindIndex(o => SameJob(o, job)) is var k and >= 0)
            {
                back.Add(others[k]);
                others.RemoveAt(k);
            }
        }
        back.AddRange(others);
        return back;
    }

    /// <summary>Whether two entries are the same job: the type and what it is on.</summary>
    public static bool SameJob(PermaJob a, PermaJob b) => a.Type == b.Type && PermaJobs.SameTarget(a, b);

    static int IndexOf(List<PermaJob> jobs, int[] taken, PermaJob wanted)
    {
        for (int k = 0; k < jobs.Count; k++)
            if (taken[k] < 0 && SameJob(jobs[k], wanted)) return k;
        return -1;
    }

    static bool Same(List<PermaJob> now, PermaJob[] next)
    {
        if (now.Count != next.Length) return false;
        for (int k = 0; k < next.Length; k++)
            if (!ReferenceEquals(now[k], next[k])) return false;
        return true;
    }
}
