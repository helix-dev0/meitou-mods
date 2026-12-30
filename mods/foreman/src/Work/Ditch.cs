using Foreman.Work;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Production;

namespace Foreman.Core;

/// <summary>
/// The work side's say in the game's own "Ditch items", which sends an idle person off to a storage with what they carry, beyond the walls too: someone
/// who stays inside keeps whatever a storage or machine out there would take. It has to sit on a system, so it is here. Asked from the game's parallel
/// phases: it only reads what is saved and what the last step left.
/// </summary>
sealed partial class ForemanSystem : IDitchItemFilter
{
    public bool Keeps(World world, in DitchItemAsk ask)
    {
        int slot = ask.Character.Slot;
        if (_work is not WorkPlanner work || (uint)slot >= (uint)world.Characters.HighWater || world.Characters.IdOf(slot) != ask.Character
            || world.Characters.Cold(slot) is not { IsPlayer: true } cold || world.Players.Of(cold.Faction) is not { } faction) return false;

        string clan = _roster.KeyOf(faction);
        if (!_state.Clans.TryGetValue(clan, out var state) || !state.People.TryGetValue(cold.LastingId.Value, out var person)
            || person is not { Original: not null, Walls: WallRule.Stay }) return false;

        foreach (string site in work.Beyond(clan))
            if (world.Machines.Find(site) is { IsPutTarget: true } target && ProductionSystem.DitchesInto(target, ask.Item)) return true;
        return false;
    }
}
