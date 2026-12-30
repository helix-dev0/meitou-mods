using System.Numerics;
using System.Runtime.CompilerServices;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace Meitou.DirectControl;

/// <summary>
/// What outlives a <see cref="Driver"/>, which is dropped when its seat lets go (MP fork; the original's one driver was never dropped): the weapons
/// put aside, the dodge cooldowns, and the steps still to be stopped on characters out of the tick. <see cref="ControlSystem"/> keeps one for the
/// world and its drivers share it. Read and written in the inputs phase only.
/// </summary>
sealed class Kept
{
    /// <summary>
    /// The back weapons put aside by the slot switch, by fighter.
    /// </summary>
    public readonly ConditionalWeakTable<Fighter, WeaponInstance> Aside = new();

    /// <summary>
    /// The first tick a dodge press may count again for a character nobody drives now, by slot (sorted for the hash) with its generation. Dropped
    /// once past.
    /// </summary>
    readonly SortedDictionary<int, (int Generation, long Ready)> _dodge = [];

    /// <summary>
    /// The steps let go while their character was suspended (a frozen offline faction, a player still loading), in the order they were let go. What
    /// is written on a suspended slot is lost when it is resumed, so the stop waits for the first tick the character is back.
    /// </summary>
    readonly List<(CharacterId Character, Vector3[] Point, Vector2 Goal)> _steps = [];

    /// <summary>
    /// Stops the step of <paramref name="id"/> once it is back in the tick.
    /// </summary>
    public void StopLater(CharacterId id, Vector3[] point, Vector2 goal) => _steps.Add((id, point, goal));

    public void KeepDodge(World world, CharacterId id, long ready)
    {
        if (ready > world.Tick) _dodge[id.Slot] = (id.Generation, ready);
    }

    /// <summary>
    /// The kept dodge cooldown of <paramref name="id"/>, taken over by its new driver; <paramref name="none"/> when there is none.
    /// </summary>
    public long TakeDodge(CharacterId id, long none) =>
        _dodge.TryGetValue(id.Slot, out var kept) && kept.Generation == id.Generation && _dodge.Remove(id.Slot) ? kept.Ready : none;

    /// <summary>
    /// Once a tick, before the commands (so a character is stopped before anybody can drive it again).
    /// </summary>
    public void Step(World world)
    {
        for (int k = 0; k < _steps.Count; k++)
        {
            var (id, point, goal) = _steps[k];
            if (world.Characters.TryResolveNext(id, out int slot)) Driver.StopStep(world.Characters, slot, point, goal);
            else if (ColdOf(world, id) is not null) continue;   // suspended still

            _steps.RemoveAt(k--);
        }

        if (_dodge.Count == 0) return;

        foreach (int slot in _dodge.Where(d => d.Value.Ready <= world.Tick).Select(d => d.Key).ToList()) _dodge.Remove(slot);
    }

    /// <summary>
    /// The cold state of <paramref name="id"/>, a suspended character's included; null once it left the world.
    /// </summary>
    public static CharacterCold? ColdOf(World world, CharacterId id) =>
        id.Slot >= 0 && id.Slot < world.Characters.HighWater && world.Characters.Next[id.Slot].Generation == id.Generation
            ? world.Characters.Cold(id.Slot)
            : null;

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_steps.Count);
        foreach (var (id, _, goal) in _steps)
        {
            hasher.Add(id);
            hasher.Add(goal);
        }

        hasher.Add(_dodge.Count);
        foreach (var (slot, kept) in _dodge)
        {
            hasher.Add(new CharacterId(slot, kept.Generation));
            hasher.Add(kept.Ready);
        }
    }
}
