using System.Reflection;
using Meitou.Game.Host;
using Meitou.Game.Host.Cameras;
using Meitou.Modding;
using Meitou.Simulation;

namespace SharedDialogue;

/// <summary>
/// The player's own game, once a frame: tells the server when the player is busy, takes the camera to a watched conversation and back, and keeps what
/// the window's and the keys' patches read (<see cref="ReadOnlyWindow"/>, <see cref="PauseKeys"/>).
/// </summary>
sealed class Watcher(ModContext context, Settings settings)
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>How often a busy player says so again, for a server that has loaded since.</summary>
    const long RepeatMs = 3000;

    static readonly FieldInfo s_host = typeof(ModFrame).GetField("_host", Any) ?? throw new MissingFieldException(nameof(ModFrame), "_host");
    static readonly FieldInfo s_player = s_host.FieldType.GetField("Player", Any) ?? throw new MissingFieldException(s_host.FieldType.Name, "Player");
    static readonly PropertyInfo s_session = Member("Session"), s_follow = Member("Follow");
    /// <summary>CentreOn(id, follow), since Meitou 0.60.0 CentreOn(id, follow, showFloor). Null when it has changed again: the camera then stays put.</summary>
    static readonly MethodInfo? s_centreOn = s_player.FieldType.GetMethods(Any).FirstOrDefault(m => m.Name == "CentreOn"
        && m.GetParameters() is [var id, var follow, .. var more] && id.ParameterType == typeof(CharacterId) && follow.ParameterType == typeof(bool)
        && more.All(p => p.HasDefaultValue));
    /// <summary>As the game's own dialogue cut: neither follow the character nor change the floor in view.</summary>
    static readonly object?[] s_cut = [.. s_centreOn?.GetParameters().Skip(1).Select(p => p.ParameterType == typeof(bool) ? false : p.DefaultValue) ?? []];

    IReadOnlyList<object>? _extrasFor;
    (object Session, int World)? _game;
    bool _saidBusy;
    long _saidAt;

    /// <summary>The camera to go back to, and the talk it was moved for.</summary>
    (CameraRig.Saved Camera, CharacterId? Follow, int Talker)? _away;

    /// <summary>What the server says of the conversations now; null without any.</summary>
    public static TalksView? Talks { get; private set; }

    /// <summary>The seat whose conversation this player watches; null when none, or in one of their own.</summary>
    public static int? Talker { get; private set; }

    /// <summary>"Watching: Beep" while clanmates watch this player's own conversation; null otherwise.</summary>
    public static string? WatchedBy { get; private set; }

    /// <summary>"Beep is talking" while a conversation holds the world; null otherwise.</summary>
    public static string? HeldBy { get; private set; }

    public void Frame(ModFrame frame)
    {
        var player = s_player.GetValue(s_host.GetValue(frame));
        if (player is null || s_session.GetValue(player) is not ClientSession session) return;

        var game = (session, frame.WorldNumber);
        if (_game != game)
        {
            // Another world: its camera is not the one to go back to.
            (_game, _away, _saidBusy) = (game, null, false);
        }

        var snapshot = frame.Snapshot;
        Read(snapshot);
        SayBusy(frame, snapshot);
        MoveCamera(player, session.Camera, snapshot);
    }

    void Read(WorldSnapshot snapshot)
    {
        if (ReferenceEquals(_extrasFor, snapshot.Extras)) return;

        _extrasFor = snapshot.Extras;
        Talks = snapshot.Extras.OfType<TalksView>().FirstOrDefault();
        int seat = snapshot.Viewer.SeatId;
        Talker = null;
        foreach (var (watcher, talker) in Talks?.Watching ?? [])
        {
            if (watcher == seat) Talker = talker;
        }
        var watchers = (Talks?.Watching ?? []).Where(w => w.Talker == seat).Select(w => w.Watcher).ToHashSet();
        string names = string.Join(", ", snapshot.Players.Where(p => watchers.Contains(p.Seat)).Select(p => p.Name));
        WatchedBy = names.Length > 0 ? $"Watching: {names}" : null;
        HeldBy = Talks is { Holding: true } held
            ? $"{string.Join(", ", snapshot.Players.Where(p => held.Talkers.Contains(p.Seat)).Select(p => p.Name))} {(held.Talkers.Count > 1 ? "are" : "is")} talking"
            : null;
    }

    /// <summary>A shop, a character editor, build mode, typing and the server's welcome page are not interrupted; an inventory or the map is.</summary>
    static bool Busy(ModFrame frame, WorldSnapshot snapshot) =>
        snapshot.Trade is not null || snapshot.CharacterTrade is not null || frame.BuildModeActive || frame.TextInputFocused || frame.IsOpen("editor") || frame.IsOpen("motd");

    void SayBusy(ModFrame frame, WorldSnapshot snapshot)
    {
        bool busy = Busy(frame, snapshot);
        long now = Environment.TickCount64;
        if (busy == _saidBusy && !(busy && now - _saidAt > RepeatMs)) return;

        (_saidBusy, _saidAt) = (busy, now);
        context.Enqueue(new BusyCommand(busy) { Tick = context.Tick });
    }

    void MoveCamera(object player, CameraRig camera, WorldSnapshot snapshot)
    {
        if (Talker is { } talker && snapshot.Conversation is { } talk)
        {
            if (s_centreOn is null || !settings.MoveCamera || _away?.Talker == talker || !snapshot.Characters.Any(c => c.Id == talk.Player)) return;

            // From one talk straight to the next: the way back stays the first.
            _away = _away is { } first ? first with { Talker = talker } : (camera.Save(), (CharacterId?)s_follow.GetValue(player), talker);
            s_centreOn.Invoke(player, [talk.Player, .. s_cut]);
        }
        else if (_away is { } back)
        {
            _away = null;
            camera.Restore(back.Camera);
            s_follow.SetValue(player, back.Follow);
        }
    }

    static PropertyInfo Member(string name) =>
        s_player.FieldType.GetProperty(name, Any) ?? throw new MissingMemberException(s_player.FieldType.Name, name);
}
