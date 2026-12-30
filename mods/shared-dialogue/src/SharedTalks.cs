using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Dialogue;
using Meitou.Simulation.Player;

namespace SharedDialogue;

/// <summary>
/// Who watches whose conversation. Worked out on the world's thread after the dialogue system has run, in a tick and in the paused step, and replaced
/// whole: the players' views that read it are made in parallel.
/// </summary>
sealed class SharedTalks(Settings settings)
{
    /// <summary>Whose conversation each watching seat sees.</summary>
    public sealed record Table(World World, Dictionary<int, int> TalkerOf);

    /// <summary>One open conversation of a present player that isn't about shopping (<see cref="ShopTalk"/>).</summary>
    sealed class Talk(object conversation)
    {
        /// <summary>The game's own conversation object: another one is another conversation, also with the same NPC.</summary>
        public readonly object Conversation = conversation;
        public readonly HashSet<int> ClosedBy = [];
        public double SecondsWithoutReply;
    }

    static readonly Func<DialogueSystem, int, object?> s_openOf =
        (typeof(DialogueSystem).GetMethod("OpenOf", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(int)])
            ?? throw new MissingMethodException(nameof(DialogueSystem), "OpenOf")).CreateDelegate<Func<DialogueSystem, int, object?>>();

    /// <summary>By the talking seat, in the order the conversations opened.</summary>
    readonly List<(int Seat, Talk Talk)> _talks = [];

    readonly ShopTalk _shop = new();

    /// <summary>The seats whose players are in the middle of something (<see cref="BusyCommand"/>).</summary>
    readonly HashSet<int> _busy = [];

    volatile Table? _table;

    public Table? Current => _table;

    /// <summary>Whether a conversation of <paramref name="world"/> stops its clock. Only one the table holds, so its watchers have it before the last tick is sent.</summary>
    public bool Holds(World world)
    {
        if (!settings.Pause || _table is not { } table || table.World != world) return false;

        double limit = settings.ResumeMinutes * 60;
        foreach (var (seat, talk) in _talks)
        {
            if (world.Players.Seat(seat) is { Away: false } && (limit <= 0 || talk.SecondsWithoutReply < limit)) return true;
        }
        return false;
    }

    /// <summary>Lets <paramref name="seconds"/> of real time pass for the talkers who haven't picked a reply.</summary>
    public void Wait(double seconds)
    {
        foreach (var (_, talk) in _talks) talk.SecondsWithoutReply += seconds;
    }

    /// <summary>Takes the picks and the closed windows of <paramref name="commands"/>, then works the table out again.</summary>
    public void Take(World world, IReadOnlyList<SimCommand> commands)
    {
        var table = _table?.World == world ? _table : null;
        foreach (var command in commands)
        {
            if (command is BusyCommand { Busy: true }) _busy.Add(command.Seat);
            else if (command is BusyCommand) _busy.Remove(command.Seat);
            else if (command is DialogueChoice) TalkOf(command.Seat)?.SecondsWithoutReply = 0;
            // The game ends only the sender's own conversation, so a watcher's end reaches nothing but this.
            else if (command is EndConversation && table is not null && table.TalkerOf.TryGetValue(command.Seat, out int talker))
                TalkOf(talker)?.ClosedBy.Add(command.Seat);
        }
        Refresh(world);
    }

    /// <summary>What the players' games need to know; null without a conversation.</summary>
    public TalksView? ViewOf(World world) =>
        _table is { } table && table.World == world && _talks.Count > 0
            ? new(Holds(world) && !ClockHold.Overridden(world), [.. _talks.Select(t => t.Seat)], [.. table.TalkerOf.Select(p => (p.Key, p.Value))])
            : null;

    public void Refresh(World world)
    {
        if (world.SystemOf<DialogueSystem>() is not { } dialogue) return;

        var before = _table?.World == world ? _table : null;
        if (before is null)
        {
            _talks.Clear();
            _busy.Clear();
            _shop.Clear();
        }
        _busy.RemoveWhere(s => world.Players.Seat(s) is not { Away: false });
        Follow(world, dialogue);
        if (_talks.Count == 0)
        {
            _table = before is { TalkerOf.Count: 0 } ? before : new(world, []);
            return;
        }

        var talkerOf = new Dictionary<int, int>();
        foreach (var seat in world.Players.Seats)
        {
            if (seat.Id == 0 || seat.Away || !seat.Faction.Exists || s_openOf(dialogue, seat.Id) is not null) continue;
            if (TalkerFor(world, seat, before) is { } talker) talkerOf[seat.Id] = talker;
        }
        _table = new(world, talkerOf);
    }

    /// <summary>Keeps <see cref="_talks"/> to the conversations open now: ended ones go, new ones come last, a shop's once it leaves the shopping.</summary>
    void Follow(World world, DialogueSystem dialogue)
    {
        _talks.RemoveAll(t => world.Players.Seat(t.Seat) is not { Away: false } || !ReferenceEquals(s_openOf(dialogue, t.Seat), t.Talk.Conversation));
        foreach (var seat in world.Players.Seats)
        {
            if (seat.Id == 0 || seat.Away || TalkOf(seat.Id) is not null || s_openOf(dialogue, seat.Id) is not { } open || _shop.IsShopping(open)) continue;

            _talks.Add((seat.Id, new(open)));
        }
    }

    /// <summary>The talk <paramref name="seat"/> watches: the one it is seeing while that is open, else the first of its clan it hasn't closed.</summary>
    int? TalkerFor(World world, PlayerSeat seat, Table? before)
    {
        int? first = null;
        int seeing = before is not null && before.TalkerOf.TryGetValue(seat.Id, out int t) ? t : -1;
        foreach (var (talker, talk) in _talks)
        {
            if (talk.ClosedBy.Contains(seat.Id) || world.Players.Seat(talker)?.Faction != seat.Faction) continue;
            if (talker == seeing) return talker;

            first ??= talker;
        }
        return _busy.Contains(seat.Id) ? null : first;
    }

    Talk? TalkOf(int seat)
    {
        foreach (var t in _talks)
        {
            if (t.Seat == seat) return t.Talk;
        }
        return null;
    }
}

/// <summary>Keeps <see cref="SharedTalks"/> up to date, after every other system.</summary>
sealed class SharingSystem(SharedTalks talks) : IWorldReady, IPausedCommandHandler, ISnapshotSource
{
    public void Ready(World world, bool fromSave) => talks.Refresh(world);

    public void Inputs(World world, IReadOnlyList<SimCommand> commands) => talks.Take(world, commands);

    public void SlowWorld(World world) => talks.Refresh(world);

    public object? Publish(World world) => talks.ViewOf(world);
}
