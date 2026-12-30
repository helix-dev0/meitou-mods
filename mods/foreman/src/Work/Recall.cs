using System.Numerics;
using Foreman.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>
/// Calls someone who stays inside back from a job that takes them outside their outpost's walls: a building site, a body to rescue, a haul. The game
/// picks such targets itself, so it is watched at every step. Told from what is saved (<see cref="ClanMemory.Homes"/>, <see cref="ClanMemory.Walls"/>,
/// <see cref="ClanMemory.Inside"/>) and the world alone, so every player's game comes to the same answer.
/// </summary>
static class Recall
{
    /// <returns>True when someone was: their list is to be written anew (<see cref="ClanMemory.Barred"/>).</returns>
    public static bool Step(World world, Crew crew, ClanMemory memory)
    {
        if (world.SystemOf<LockSystem>()?.Regions is not { } regions || memory.Walls.Count == 0) return false;

        var production = world.SystemOf<ProductionSystem>()!;
        // A building, a door or gate of one, or a rock.
        Vector3? Site(string id) => world.Buildings.Find(id)?.Position ?? world.Fixtures.Find(id)?.Position ?? production.Site(world, id)?.Position;
        Vector3? Someone(CharacterId id) => world.Characters.TryResolveNext(id, out int other) ? world.Characters.Next[other].Position : null;
        long awhile = (long)Math.Ceiling(Planner.BarHours * World.SecondsPerGameHour / world.TickSeconds);
        bool called = false;
        foreach (var worker in crew.Workers)
        {
            if (worker.Data.Walls != WallRule.Stay || worker.Claimed(world) || !memory.Homes.TryGetValue(worker.Lasting, out string? home)
                || !memory.Walls.TryGetValue(home, out string[]? marks)) continue;
            var cold = worker.Cold;
            var task = (CharacterTask)world.Characters.Next[worker.Slot].Task;
            // Every listed job, those of the game's other systems too (PermaJobs.ListJob knows only the production ones). Who has someone on their
            // shoulder finishes: called back, they would carry them about with no job to put them down.
            if (cold.Running is not { Source: TaskSource.Job, Implicit: false, Job: >= 0 } run || run.Job >= cold.Jobs.Count || !run.Runs(task)
                || !cold.Carrying.IsNone) continue;
            var job = cold.Jobs[run.Job];
            if (KindOf(job.Type) is not { } kind) continue;

            var inside = new HashSet<int>(marks.SelectMany(m => Site(m) is { } at ? Outposts.Codes(regions, at) : []));
            if (inside.Count == 0) continue;
            bool Out(Vector3? at) => at is { } spot && !Outposts.Codes(regions, spot).Any(inside.Contains);
            bool Far(string? id) => id is not null && Out(Site(id));
            Vector3? Lying(int? item) => item is { } id ? world.GroundItems.Find(id)?.Position : null;

            bool patient = Out(Someone(run.Target)) || task == CharacterTask.Treat && Out(Someone(cold.TreatTarget))
                || task == CharacterTask.PickUp && Out(Someone(cold.CarryTarget));
            // Treating and lifting use no site; what an earlier job left in those fields says nothing of them.
            bool place = kind is not (JobKind.Medic or JobKind.RepairRobot or JobKind.Splint or JobKind.Rescue or JobKind.PutInBed)
                && (Far(cold.OperateSite) || Far(cold.HaulSite) || Far(cold.HaulTo) || Far(cold.BuildSite) || Far(cold.FetchSite) || Far(run.Site)
                    || Out(Lying(cold.HaulItem)) || Out(Lying(cold.FetchItem)));
            if (!patient && !place) continue;

            // Building is not one place: the builder's finder is told to pass this one over for a while, and the job stays.
            if (kind == JobKind.Build && cold.BuildSite is { } building) cold.NoteUnreachable(building, world.Tick + awhile);
            else memory.Barred[new Bar(worker.Lasting, kind, job.Site ?? "")] = world.GameHours + Planner.BarHours;
            // Operating and hauling end as their entry leaves the list; a treatment, a lift or a build would go on.
            if (kind is not (JobKind.Operate or JobKind.Train or JobKind.Auto or JobKind.Haul)) TaskStart.End(world, worker.Slot, TaskEnd.Done);
            called = true;
        }
        return called;
    }

    /// <summary>The planner's kind of a list job; null for one it never gives. "Hauling to" is <see cref="JobKind.Haul"/>, a filling one too.</summary>
    internal static JobKind? KindOf(TaskType type) => type switch
    {
        TaskType.JobMedic => JobKind.Medic,
        TaskType.JobRepairRobot => JobKind.RepairRobot,
        TaskType.SplintJob => JobKind.Splint,
        TaskType.FindAndRescueIfTheresBeds => JobKind.Rescue,
        TaskType.FindBedAndPutIn => JobKind.PutInBed,
        TaskType.JobBuilder => JobKind.Build,
        TaskType.OperateMachinery => JobKind.Operate,
        TaskType.UseTrainingDummy => JobKind.Train,
        TaskType.OperateAutomaticMachinery => JobKind.Auto,
        TaskType.OperateStorage => JobKind.Haul,
        _ => null,
    };
}
