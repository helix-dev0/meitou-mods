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
/// do, and a managed worker always has something: what a machine did not need stays in the pack and leaves no room for the next load. So the clan's
/// option does not matter for them. The trip is the game's own, run as a step of the job they are at, as its builders make room
/// (<c>ProductionSystem.MakeRoom</c>), so they go on with it after.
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
        // The game has them on the way to a storage with their machine's output already: that trip stays, and the half hour goes on.
        if (cold is { HaulSite: not null, HaulFetch: null, HaulTo: null }) return;

        var at = cold.OperateSite is { } site ? world.Machines.Find(site) : null;
        // What their machine makes (a bench's product aside), which they are only now and then to walk off with.
        var made = at is { Craft: null } ? at.Output?.Recipe : null;
        var left = cold.Inventory is { } inv ? Leftovers(world, worker, inv, at) : [];
        var here = world.Characters.Next[worker.Slot].Position;
        string? to = left.Count == 0 ? null : stores.Select(world.Machines.Find).OfType<Machine>()
            // Their machine's goods only where a full output fits: nobody walks from the mine for one free place.
            .Where(m => left.Exists(i => ProductionSystem.DitchesInto(m, i) && (i.Record != made?.Item || Fits(world, m, i.Record, made!.Value.Capacity))))
            .OrderBy(m => System.Numerics.Vector3.DistanceSquared(m.Position, here)).ThenBy(m => m.Site, StringComparer.Ordinal).FirstOrDefault()?.Site;
        if (to is null)
        {
            // What is kept back only for the machine they are at is a leftover again at the next one: the half hour goes on.
            if (made is null || cold.Inventory?.All().Any(i => i.Record == made.Value.Item) != true) laden.Remove(worker.Lasting);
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
    /// What it makes is left over all the same once they carry a full output of it (a bench's product never is). Food stays: it is their own.
    /// </summary>
    static List<ItemInstance> Leftovers(World world, Worker worker, Inventory inv, Machine? at)
    {
        var trip = worker.Cold.HaulTo is { } to ? world.Machines.Find(to) : null;
        var spare = ProductionSystem.Ditchable(world, worker.Cold, inv).ToList();
        bool Loaded(string record) => at is { Craft: null, Output.Recipe: var made } && made.Item == record
            && spare.Where(i => i.Record == record).Sum(i => i.Quantity) >= made.Capacity;
        return [.. spare.Where(i => i.ItemFunction != FeedSystem.FoodFunction
            && !(at is not null && (at.Inputs.Any(n => n.Item == i.Record) || ProductionSystem.Makes(at, i.Record) && !Loaded(i.Record)))
            && !(trip is not null && ProductionSystem.DitchesInto(trip, i)) && !ProductionSystem.ForBuilding(world, worker.Slot, i))];
    }

    static bool Fits(World world, Machine store, string record, int units) => store.Storage is { } grid
        && world.SystemOf<ProductionSystem>()!.Items.Create(record, units) is { } load && grid.Copy().Add(load);
}
