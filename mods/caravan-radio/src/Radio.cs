using System.Diagnostics;
using Meitou.Simulation;

namespace CaravanRadio;

/// <summary>
/// Makes a paused server send: while paused it publishes only when a command came in, and a posted sound leaves with a publish.
/// </summary>
sealed record RadioNudge : SimCommand, IPausedCommand;

/// <summary>
/// Plays the schedule into the world this game runs: a server's, whose sounds go to every player, or a single player's. A joined player's game has no
/// world, so there it does nothing. Runs on a real clock and its own thread, so pause and game speed don't touch it, and never changes the world.
/// </summary>
sealed class Radio(Schedule schedule, Action<string> log, Action<string> error) : IDisposable
{
    const string StopEvent = "Caravan_Radio_Stop";

    /// <summary>
    /// Quiet after a load, so that players still loading don't miss the start of a track that came due meanwhile.
    /// </summary>
    const double AfterLoad = 20;

    readonly Lock _gate = new();
    readonly Stopwatch _clock = Stopwatch.StartNew();
    World? _world;
    Timer? _timer;

    double Now => _clock.Elapsed.TotalSeconds;

    /// <summary>
    /// The game runs <paramref name="world"/> now. The schedule goes on over a load; only the first world starts it.
    /// </summary>
    public void Attach(World world)
    {
        lock (_gate)
        {
            _world = world;
            if (_timer is null)
            {
                schedule.Start(Now);
                _timer = new Timer(_ => Tick(), null, 250, 250);
            }

            schedule.NotBefore(Now + AfterLoad);
        }
    }

    /// <summary>
    /// <paramref name="world"/> is gone; nothing when another has taken its place already.
    /// </summary>
    public void Detach(World world)
    {
        lock (_gate)
            if (_world == world) _world = null;
    }

    void Tick()
    {
        lock (_gate)
        {
            if (_world is not { } world) return;

            try
            {
                if (schedule.Due(Now, world.Daytime) is not { } track) return;

                // Stops nothing as a rule. A player whose link dropped during a song still hears it if it was skipped meanwhile.
                Post(world, [StopEvent, .. track.Parts.SelectMany(p => p.Events)]);
                var parts = track.Parts.OrderBy(p => p.Biome).Select(p => $"{p.Biome}: {p.Title} ({p.Seconds:0} s)");
                log($"plays {string.Join(", ", parts)}; the next in {schedule.Next - Now:0} s");
            }
            catch (Exception e)
            {
                error($"stopped: {e}");
                _timer?.Dispose();
                _world = null;
            }
        }
    }

    /// <summary>
    /// Fades out the playing track for everyone and starts a quiet time; the title of what <paramref name="biome"/> heard (<see cref="Schedule.Skip"/>),
    /// or null when nothing plays.
    /// </summary>
    public string? Skip(string? biome)
    {
        lock (_gate)
        {
            if (_world is not { } world || schedule.Skip(Now, biome) is not { } title) return null;

            Post(world, [StopEvent]);
            return title;
        }
    }

    static void Post(World world, IReadOnlyList<string> events)
    {
        foreach (string e in events) world.PostInterfaceSound(e);
        world.Commands.Enqueue(new RadioNudge { Tick = world.Tick });
    }

    public void Dispose() => _timer?.Dispose();
}

/// <summary>
/// Tells the radio which world the game runs. The title screen's world is never told it is ready, so the radio stays silent there.
/// </summary>
sealed class RadioSystem(Radio radio) : IWorldReady, IPausedCommandHandler, IDisposable
{
    World? _world;

    public void Ready(World world, bool fromSave)
    {
        _world = world;
        radio.Attach(world);
    }

    public void Dispose()
    {
        if (_world is { } world) radio.Detach(world);
    }
}
