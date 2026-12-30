using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Items;

namespace Foreman.Core;

/// <summary>
/// The gear side's observers. They must be on a system, so they are here; all they do is mark the clan so its outfits are looked at with the next step.
/// The flag is part of the saved and hashed state.
/// </summary>
sealed partial class ForemanSystem : IEquipObserver, ICharacterDeathObserver, ILimbObserver, IRecruitObserver
{
    public void EquipChanged(World world, in EquipChange change) => GearMayChange(world, change.Character);
    public void Died(World world, in CharacterDeath death) => GearMayChange(world, death.Victim);
    public void LimbChanged(World world, in LimbChange change) => GearMayChange(world, change.Character);
    public void RecruitChanged(World world, in RecruitChange change) => GearMayChange(world, change.Character);

    void GearMayChange(World world, CharacterId id)
    {
        if ((uint)id.Slot >= (uint)world.Characters.HighWater || world.Characters.IdOf(id.Slot) != id) return;
        if (world.Characters.Cold(id.Slot) is { IsPlayer: true } cold && world.Players.Of(cold.Faction) is { } faction
            && _state.Clans.TryGetValue(_roster.KeyOf(faction), out var clan))
            clan.GearDue = true;
    }
}
