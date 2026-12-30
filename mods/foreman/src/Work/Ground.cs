using System.Numerics;
using Foreman.Core;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace Foreman.Work;

/// <summary>What cleaning up needs to know of a clan's base, as it is now: whose outpost is which, its storages and its furnaces. What lies outside the walls
/// is only for those who may leave them (<see cref="Worker.Leaves"/>): every question is asked for one person.</summary>
sealed class Ground
{
    /// <summary>How far outside a gate bodies are fetched; from the stations and storages where there are no walls.</summary>
    const float Reach = 1000;
    /// <summary>A furnace this near an outpost's work is that outpost's.</summary>
    const float FurnaceNear = 4000;

    readonly World _world;
    readonly Base _base;
    readonly Func<Worker, int> _home;
    readonly List<(Machine Machine, int Outpost, bool Outside)> _corpse = [], _item = [];

    public Ground(World world, Crew crew, Base at, Func<Worker, int> home)
    {
        (_world, _base, _home) = (world, at, home);
        foreach (var machine in world.Machines.All.OrderBy(m => m.Site, StringComparer.Ordinal))
        {
            bool corpse = machine.Data.Function == TownBuildings.CorpseDisposalFunction;
            if (!corpse && !machine.Data.IsFurnace) continue;
            if (world.Buildings.Find(machine.Site) is not { Complete: true, Destroyed: false, Stowed: false, Hibernated: false } site || site.Owner != crew.Faction.Index
                || world.Players.InnRentals.IsBlockedFor(site.Id, crew.Faction.Index)) continue;
            if (at.Outposts.Nearest(site.Position, FurnaceNear).Outpost is not (>= 0 and var outpost)) continue;
            (corpse ? _corpse : _item).Add((machine, outpost, at.Outposts.Outside(site.Id, site.Position, outpost, rock: false)));
        }
    }

    /// <summary>The outpost someone belongs to; -1: none.</summary>
    public int Home(Worker worker) => _home(worker);

    /// <summary>Whether what lies there is that outpost's to clear away; for someone who stays inside the walls, only what lies inside.</summary>
    public bool Clears(Vector3 at, int outpost, bool leaves) => _base.Outposts.Clears(_world, at, outpost, Reach, leaves);

    /// <summary>That outpost's storages, those that take only some things first.</summary>
    public IEnumerable<Machine> Stores(int outpost, bool leaves) =>
        _base.Stores.Where(s => s.Outpost == outpost && (leaves || !s.Outside)).Select(s => _world.Machines.Find(s.Site)).OfType<Machine>().Where(m => m.Data.IsStorage && m.Storage is not null);

    public Machine? CorpseFurnace(int outpost, Vector3 near, bool leaves) => Of(_corpse, outpost, near, leaves).FirstOrDefault();
    public IEnumerable<Machine> ItemFurnaces(int outpost, Vector3 near, bool leaves) => Of(_item, outpost, near, leaves);

    /// <summary>The nearest first.</summary>
    static IEnumerable<Machine> Of(List<(Machine Machine, int Outpost, bool Outside)> all, int outpost, Vector3 near, bool leaves) =>
        all.Where(f => f.Outpost == outpost && (leaves || !f.Outside)).OrderBy(f => Vector3.DistanceSquared(f.Machine.Position, near)).ThenBy(f => f.Machine.Site, StringComparer.Ordinal)
            .Select(f => f.Machine);
}
