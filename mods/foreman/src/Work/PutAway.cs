using System.Numerics;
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
/// (<c>ProductionSystem.MakeRoom</c>), so they go on with it after. A mine or station far off or outside the walls is different: what they carry goes to a
/// storage before they set out, and once out there they do not walk back for it.
/// </summary>
static class PutAway
{
    /// <summary>How many game hours they carry something first: it is often for the next machine on the round.</summary>
    const double Patience = 0.5;

    /// <summary>How much further a storage that takes the whole load may be than one that takes a part.</summary>
    const float Detour = 1000;

    /// <param name="laden">By person: since when they carry leftovers, and how many units at the last trip (0: none yet, -1: it put nothing away).</param>
    /// <param name="stores">The storages open to this person.</param>
    /// <param name="base">The base as last read, for where their station lies; null: it is not asked.</param>
    public static void Step(World world, Worker worker, SortedDictionary<ulong, (double Since, int Units)> laden, IEnumerable<string> stores, Base? @base)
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
        // The nearest storage that takes some of it; rather one that takes all it accepts of the load, when that is not much further.
        Machine? near = null, whole = null;
        foreach (var m in stores.Select(world.Machines.Find).OfType<Machine>()
            .OrderBy(m => Vector3.DistanceSquared(m.Position, here)).ThenBy(m => m.Site, StringComparer.Ordinal))
        {
            if (left.Count == 0) break;
            // Their machine's goods only where a full output fits: nobody walks from the mine for one free place.
            var takes = left.Where(i => ProductionSystem.DitchesInto(m, i) && (i.Record != made?.Item || Fits(world, m, i.Record, made!.Value.Capacity))
                && world.StorageRank(worker.Id, m.Site, StorageUse.Put, i.Record) != StoragePriority.Forbidden).ToList();
            if (takes.Count == 0) continue;
            near ??= m;
            if (Vector3.Distance(m.Position, here) > Vector3.Distance(near.Position, here) + Detour) break;
            if (!Holds(m, takes)) continue;
            whole = m;
            break;
        }
        if ((whole ?? near) is not { } to)
        {
            // What is kept back only for the machine they are at is a leftover again at the next one: the half hour goes on.
            if (made is null || cold.Inventory?.All().Any(i => i.Record == made.Value.Item) != true) laden.Remove(worker.Lasting);
            return;
        }

        int units = left.Sum(i => i.Quantity);
        if (!laden.TryGetValue(worker.Lasting, out var was)) was = (world.GameHours, 0);
        // The last trip put nothing away: later.
        else if (was.Units > 0 && units >= was.Units) was = (world.GameHours, -1);
        laden[worker.Lasting] = was;
        if (cold.InCombat || cold.OrderQueue.Count > 0) return;

        // A rock or a station beyond the walls (a rock by one hut can still be far from every storage), not for the station's own goods: a full
        // load of those goes as anywhere.
        bool first = false;
        if (@base?.Stations.FirstOrDefault(s => s.Site == cold.OperateSite) is { } spot && (spot.Outside || spot.Walk > 0)
            && !left.Exists(i => i.Record == made?.Item))
        {
            float there = Vector3.Distance(here, spot.At), store = Vector3.Distance(here, to.Position);
            // About to walk there, past a storage or close by one: put it away now.
            first = was.Units >= 0 && there > BaseReader.Beside && 2 * store <= there && !@base.Outposts.Beyond(here, spot.Outpost);
            // Out there, and the storage is no step away: they keep it while the pack still takes what they came for.
            if (!first && store > BaseReader.Beside && (made is not { } output || cold.Inventory is { } pack
                && world.SystemOf<ProductionSystem>()!.Items.Create(output.Item, 1) is { } unit && pack.HasRoomFor(unit))) return;
        }
        if (!first && world.GameHours - was.Since < Patience) return;
        if (PermaJobs.ListJob(cold, (CharacterTask)world.Characters.Next[worker.Slot].Task) is not { Implicit: false } job || job.Row is not
            (TaskType.OperateMachinery or TaskType.OperateStorage or TaskType.OperateAutomaticMachinery or TaskType.UseTrainingDummy)) return;

        if (TaskStart.Start(world, worker.Slot, new TaskRequest(CharacterTask.Haul, TaskType.DitchAllResources, TaskSource.Job) { Site = to.Site, Job = job.Job })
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

    static bool Holds(Machine store, List<ItemInstance> load)
    {
        var grid = store.Storage!.Copy();
        return load.TrueForAll(i => grid.Add(i.Copy()));
    }
}
