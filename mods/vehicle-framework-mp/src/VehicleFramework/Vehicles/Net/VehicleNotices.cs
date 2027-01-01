using Meitou.Simulation;
using Meitou.Simulation.Player;

namespace VehicleFramework.Vehicles;

/// <summary>
/// What a server tells a player clan about its vehicles while no player of it can read it: nobody of the clan is connected, or none whose
/// game shows the world yet. The engine keeps no message for such a player (it is sent none before its first word of where it looks), so the
/// framework keeps them, saves and hashes them, and posts them once. A game shows the world once its seat has a
/// <see cref="PlayerSeat.ViewPosition"/>: a player's game sends its first only when its loading screen is gone, and the seat loses it as the
/// player leaves. One that never does is posted to after <see cref="GiveUpSeconds"/> with a character of the clan in the world, so that
/// nothing waits for ever. Only the last <see cref="Most"/> of each clan.
/// </summary>
sealed class VehicleNotices(VehicleOwners owners)
{
    internal const int Most = 20;

    /// <summary>
    /// Seconds of game time.
    /// </summary>
    internal const float GiveUpSeconds = 60;

    const int LookTicks = 30;

    readonly SortedDictionary<string, List<string>> _waiting = new(StringComparer.Ordinal);

    /// <summary>
    /// By clan id, the tick since which a clan something waits for has been connected and in the world with no game that shows it. Not saved:
    /// after a load every player joins anew.
    /// </summary>
    readonly SortedDictionary<string, long> _unshown = new(StringComparer.Ordinal);

    internal bool Any => _waiting.Count > 0;

    /// <summary>
    /// Tells the clan of the faction at <paramref name="faction"/>, now or when it is back; nothing for a faction that is no player's clan.
    /// </summary>
    internal void Post(World world, int faction, string text)
    {
        if (world.Players.Of(faction) is not { Dissolved: false } clan) return;

        var id = owners.IdOf(faction);
        // Behind what already waits, so that it is read in order.
        if (Shown(world, clan) && (id is null || !_waiting.ContainsKey(id))) world.Post(clan, text);
        else if (id is not null)
        {
            if (!_waiting.TryGetValue(id, out var texts)) _waiting[id] = texts = [];
            texts.Add(text);
            if (texts.Count > Most) texts.RemoveAt(0);
        }
    }

    internal void Step(World world)
    {
        if (world.Settings.Server is null || _waiting.Count == 0 || world.Tick % LookTicks != 0) return;

        foreach (var id in _waiting.Keys.ToArray())
        {
            int faction = owners.Valid(world, id);
            if (world.Players.Of(faction) is not { } clan)
            {
                Drop(id);
                continue;
            }

            if (VehicleOwners.Offline(world, faction) || !InWorld(world, faction))
            {
                _unshown.Remove(id);
                continue;
            }

            if (!Shown(world, clan))
            {
                if (!_unshown.TryGetValue(id, out long since)) _unshown[id] = since = world.Tick;
                if ((world.Tick - since) * world.TickSeconds < GiveUpSeconds) continue;
            }

            foreach (var text in _waiting[id]) world.Post(clan, text);
            Drop(id);
        }
    }

    void Drop(string id)
    {
        _waiting.Remove(id);
        _unshown.Remove(id);
    }

    /// <summary>
    /// Whether the game of a player of <paramref name="clan"/> shows the world. Seat 0, the server's own, is nobody's.
    /// </summary>
    static bool Shown(World world, PlayerFaction clan)
    {
        foreach (var seat in world.Players.Seats)
            if (seat.Id > 0 && !seat.Away && seat.Faction == clan && seat.ViewPosition is not null) return true;

        return false;
    }

    static bool InWorld(World world, int faction)
    {
        var table = world.Characters;
        for (int slot = 0; slot < table.HighWater; slot++)
            if (table.Next[slot].Alive && table.Cold(slot) is { IsPlayer: true } cold && cold.Faction == faction) return true;

        return false;
    }

    /// <summary>
    /// What waits, by clan id (null: nothing).
    /// </summary>
    internal Dictionary<string, string[]>? Saved() => _waiting.Count == 0 ? null : _waiting.ToDictionary(w => w.Key, w => w.Value.ToArray());

    internal void Load(Dictionary<string, string[]>? saved)
    {
        _waiting.Clear();
        _unshown.Clear();
        foreach (var (id, texts) in saved ?? [])
            if (texts is { Length: > 0 }) _waiting[id] = [.. texts.Where(t => t is not null).TakeLast(Most)];
    }

    internal void Hash(ref StateHasher hasher)
    {
        if (_waiting.Count == 0) return;

        hasher.Add(_waiting.Count);
        foreach (var (id, texts) in _waiting)
        {
            hasher.Add(Rng.StableHash(id));
            hasher.Add(texts.Count);
            foreach (var text in texts) hasher.Add(Rng.StableHash(text));
            if (_unshown.TryGetValue(id, out long since)) hasher.Add(since);
        }
    }
}
