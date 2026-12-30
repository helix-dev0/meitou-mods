using Foreman.Core;

namespace Foreman.Work;

/// <summary>
/// Why one clan's work is held up, for the window alone: nothing is decided from it, and it is neither saved nor hashed. From plain values, as
/// <see cref="Planner"/>. Kept from plan to plan so it does not flicker: a cause, or someone standing without work, shows only once it has held for as
/// long as a station takes to close (<see cref="Planner.CloseDelayHours"/>).
/// </summary>
sealed class Why
{
    /// <summary>The one on top and up to three more.</summary>
    public const int Most = 4;

    readonly Dictionary<ulong, double> _idleSince = [];
    readonly Dictionary<Holdup, double> _since = [];
    Holdup? _top;

    /// <summary>The causes to show, the biggest first.</summary>
    public IReadOnlyList<Holdup> Causes { get; private set; } = [];
    /// <summary>Who stands without work, by lasting id.</summary>
    public Dictionary<ulong, IdleWhy> Idle { get; } = [];

    /// <param name="stations">As the window shows them, in the order of <see cref="PlanPerson.Packed"/>.</param>
    /// <param name="idle">Those of <see cref="Unplaced"/> who are not busy with anything else.</param>
    public void Update(IReadOnlyList<StationRow> stations, IReadOnlyList<PlanPerson> idle, double hours)
    {
        Idle.Clear();
        foreach (ulong id in _idleSince.Keys.Where(id => !idle.Any(p => p.Id == id)).ToArray()) _idleSince.Remove(id);
        foreach (var person in idle)
        {
            if (!_idleSince.TryGetValue(person.Id, out double since)) _idleSince[person.Id] = since = hours;
            if (hours - since >= Planner.CloseDelayHours)
                Idle[person.Id] = Enumerable.Range(0, stations.Count).Any(k => Packed(stations[k], k, person)) ? IdleWhy.PackFull : IdleWhy.NoWork;
        }

        var now = Find(stations, idle);
        foreach (var gone in _since.Keys.Where(c => !now.Any(f => f.Cause == c)).ToArray()) _since.Remove(gone);
        var held = new List<(Holdup Cause, int Seats)>();
        foreach (var found in now)
        {
            if (!_since.TryGetValue(found.Cause, out double since)) _since[found.Cause] = since = hours;
            if (hours - since >= Planner.CloseDelayHours) held.Add(found);
        }
        // The one on top stays there until another closes more.
        int top = held.FindIndex(f => f.Cause == _top && f.Seats >= held[0].Seats);
        if (top > 0)
        {
            var stays = held[top];
            held.RemoveAt(top);
            held.Insert(0, stays);
        }
        _top = held.Count > 0 ? held[0].Cause : null;
        Causes = [.. held.Take(Most).Select(f => f.Cause)];
    }

    /// <summary>
    /// Those free to work who could work a station and were given none (a training dummy is no work), and have nothing to haul either.
    /// </summary>
    public static IEnumerable<PlanPerson> Unplaced(PlanInput input, PlanResult plan)
    {
        var work = input.Stations.Where(s => s.Category != Category.Train).Select(s => s.Site).ToHashSet(StringComparer.Ordinal);
        var placed = plan.Workers.Where(w => work.Contains(w.Key)).SelectMany(w => w.Value).ToHashSet();
        return input.People.Where(p => p.State == PersonState.Free && !placed.Contains(p.Id)
            // Someone who only treats, builds or hauls waits for no station.
            && Enumerable.Range((int)Category.Farm, Category.Craft - Category.Farm + 1).Any(c => p.Grid[c] != Priority.Off)
            && !(plan.Jobs.TryGetValue(p.Id, out var list) && list.Exists(j => j.Kind is JobKind.Haul or JobKind.Auto)));
    }

    /// <summary>
    /// What keeps seats closed to <paramref name="idle"/>, the most first; then in <see cref="HoldupKind"/>'s order, then by site. With nothing of
    /// that, every seat they could take is taken or closed by the player.
    /// </summary>
    public static List<(Holdup Cause, int Seats)> Find(IReadOnlyList<StationRow> stations, IReadOnlyList<PlanPerson> idle)
    {
        var found = new List<(Holdup Cause, int Seats)>();
        void Add(Holdup cause, int seats)
        {
            int at = found.FindIndex(f => f.Cause == cause);
            if (at < 0) found.Add((cause, seats));
            else found[at] = (cause, found[at].Seats + seats);
        }
        for (int k = 0; k < stations.Count; k++)
        {
            var station = stations[k];
            if (station.Category == Category.Train || !idle.Any(p => p.Grid[(int)station.Category] != Priority.Off)) continue;

            if (station.State == StationState.NoRoom) Add(new(HoldupKind.NoRoom, station.Item), Want(station));
            else if (station.State == StationState.NoInput) Add(new(HoldupKind.NoInput, station.Item, station.Name), Want(station));
            else if (station.State == StationState.NoPower) Add(new(HoldupKind.NoPower, Station: station.Name), Want(station));
            else if (idle.Any(p => Packed(station, k, p))) Add(new(HoldupKind.PacksFull), Want(station) - station.Workers.Count);
        }
        if (found.Count == 0 && idle.Count > 0) return [(new(HoldupKind.NoWork), 0)];
        // A stable sort over stations by site.
        return [.. found.OrderByDescending(f => f.Seats).ThenBy(f => f.Cause.Kind)];
    }

    static int Want(StationRow station) => station.Setting.Workers == 0 ? station.Seats : Math.Min(station.Setting.Workers, station.Seats);

    /// <summary>A free seat they could take but for their full pack.</summary>
    static bool Packed(StationRow station, int k, PlanPerson person) => station.State == StationState.Open && station.Workers.Count < Want(station)
        && person.Packed?[k] == true && person.Grid[(int)station.Category] != Priority.Off;
}
