using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Core;

/// <summary>
/// Who is managed now. Keeps a person's own job list from the moment Foreman takes them until it lets them go, whatever the reason: unticked, excluded, moved
/// to another squad or clan, their squad handed to the AI, everyone released. Someone who is away then gets it back when they return; who settles in another mod's town does not.
/// </summary>
sealed class Roster(string mod, PopulationData data, ForemanState state, IWork work, IGear gear, IClean clean)
{
    public const CharacterOrders Switches = CharacterOrders.Jobs | CharacterOrders.AllJobsOff;

    /// <summary>The clans with a ticked squad, in the clans' order. Made anew by every <see cref="Sync"/>.</summary>
    public IReadOnlyList<Crew> Crews { get; private set; } = [];

    public string KeyOf(PlayerFaction faction) => data.FactionRecord(faction.Index).Id;

    /// <summary>
    /// Looks at everyone: gives back who left, takes over who came. Serial phases and the paused command step; nobody's list is written here except to give
    /// back their own.
    /// </summary>
    public void Sync(World world)
    {
        var squads = new List<Squad>();
        foreach (var squad in world.Squads.All)
        {
            if (Ticks.Of(squad, mod) is null) continue;

            // The game keeps an empty squad for as long as it has a mod's tag (Squad.InUse).
            if (squad.Members.Count == 0) Ticks.Set(squad, mod, null);
            else if (!squad.Autonomous) squads.Add(squad);
        }

        GiveBack(world, squads);

        var crews = new List<Crew>();
        foreach (var faction in world.Players.Factions)
        {
            if (!faction.Exists || faction.Dissolved || !squads.Any(s => s.Faction == faction.Index)) continue;

            var clan = state.Of(KeyOf(faction));
            var workers = new List<Worker>();
            foreach (var squad in squads)
            {
                if (squad.Faction != faction.Index) continue;
                foreach (var id in squad.Members)
                    if (Take(world, clan, id) is { } worker) workers.Add(worker);
            }
            crews.Add(new Crew(KeyOf(faction), faction, clan, [.. workers.OrderBy(w => w.Lasting)]));
        }
        Crews = crews;
    }

    /// <summary>In the world, alive and with their player: only then may their jobs be read or written. No animals.</summary>
    static bool Here(World world, CharacterId id, out int slot, out CharacterCold cold)
    {
        cold = null!;
        if (!world.Characters.TryResolveNext(id, out slot) || world.Characters.Cold(slot) is not { IsPlayer: true, Departed: false } found) return false;

        cold = found;
        return found.Medical is not { Dead: true } && !world.Offline.Frozen(found.Faction) && !SquadRegistry.IsAnimal(found);
    }

    Worker? Take(World world, ClanState clan, CharacterId id)
    {
        // A slave or a prisoner is not anybody's worker until they are free again.
        if (!Here(world, id, out int slot, out var cold) || cold.SlaveState == 1 || cold.IsImprisoned
            || world.LastingIds.GetOrGive(id) is not { IsNone: false } lasting) return null;

        var person = clan.Of(lasting.Value);
        if (person.Excluded) return null;

        var worker = new Worker(slot, id, cold, lasting.Value, person);
        person.Priorities ??= work.FirstFill(world, worker);
        if (person.Original is null)
        {
            person.Original = new Original { Jobs = [.. cold.Jobs.Select(j => new SavedJob(j, j.Character.IsNone ? LastingId.None : world.LastingIds.GetOrGive(j.Character)))] };
            clan.WorkDue = clan.GearDue = true;

            // Who was a gunner already stays one, on their turret: all day if that came first in their list.
            if (cold.Jobs.FindIndex(j => j.Type == TaskType.ManATurretPlayerJob && j.Site is not null) is >= 0 and var k)
            {
                person.Priorities = [.. person.Priorities];
                person.Priorities[(int)Category.Guard] = k == 0 ? Priority.First : Priority.Last;
                person.Turret = cold.Jobs[k].Site!;
            }
        }
        return worker;
    }

    void GiveBack(World world, List<Squad> squads)
    {
        foreach (var (key, clan) in state.Clans)
        {
            foreach (var (id, person) in clan.People.ToArray())
            {
                if (person.Original is not { } original || !Here(world, world.LastingIds.Find(new LastingId(id)), out int slot, out var cold)) continue;

                bool sameClan = data.FactionRecord(cold.Faction).Id == key;
                if (sameClan && !person.Excluded && squads.Any(s => s.Id == cold.SquadId)) continue;
                // The game took a slave's jobs; theirs come back once they are free.
                if (cold.SlaveState == 1) continue;

                var leaving = new Worker(slot, world.Characters.IdOf(slot), cold, id, person);
                gear.Abandon(world, leaving);
                clean.Abandon(world, leaving);
                person.ClaimedUntil = 0;
                if (!Settled(world, cold))
                {
                    JobWriter.Write(world, slot, cold, JobWriter.GiveBack(original.Jobs.Select(j => Found(world, j)), cold.Jobs));
                    if (original.SwitchedOn) cold.Orders = cold.Orders & ~Switches | original.SwitchBefore;
                }
                person.Original = null;
                person.Turret = person.Posted = "";
                clan.WorkDue = true;
                if (!sameClan) clan.People.Remove(id);
            }
        }
    }

    /// <summary>
    /// Whether another mod took them out of their squad into one nobody leads, such as a townsman of Fiefdom's: it has taken their jobs off them and gives
    /// them its own. A ticked squad that such a mod borrows whole still has the lists from here, and gets its own back.
    /// </summary>
    bool Settled(World world, CharacterCold cold) => world.Squads.Find(cold.SquadId) is { Independent: true } squad && Ticks.Of(squad, mod) is null;

    /// <summary>A bodyguard job read from a save knows its character by lasting id only.</summary>
    static PermaJob Found(World world, SavedJob saved) =>
        saved.Job.Character.IsNone && world.LastingIds.Find(saved.Follows) is { IsNone: false } follows ? saved.Job with { Character = follows } : saved.Job;

    /// <summary>Forgets the clans that are no more and the people who are gone for good. A scan of the world: now and then.</summary>
    public void Prune(World world)
    {
        foreach (var faction in world.Players.Factions)
            if (faction is { Exists: true, Dissolved: true }) state.Clans.Remove(KeyOf(faction));
        if (state.Clans.Count == 0) return;

        var kept = world.LastingIds.KeptIds();
        foreach (var clan in state.Clans.Values)
            foreach (ulong id in clan.People.Keys.ToArray())
                if (!kept.Contains(new LastingId(id))) clan.People.Remove(id);
    }
}
