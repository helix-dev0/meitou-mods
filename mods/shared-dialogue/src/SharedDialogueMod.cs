using Meitou.Modding;
using Meitou.Simulation;

namespace SharedDialogue;

/// <summary>
/// A clan member's conversation with an NPC shows in the whole clan's windows, and the world stands still meanwhile.
/// </summary>
public sealed class SharedDialogueMod : IMod
{
    public void Initialize(ModContext context)
    {
        var settings = new Settings();
        context.AddSettings(settings);
        var talks = new SharedTalks(settings);
        Projection.Install(context, talks);
        ClockHold.Install(context, talks);
        context.RegisterCommand("busy", new BusyCodec());
        context.RegisterSnapshotExtra("talks", new TalksCodec());
        context.AddSystem("talks", _ => new SharingSystem(talks), SystemAnchor.End);
        WalkUp.Install(context);
        ReadOnlyWindow.Install(context);
        PauseKeys.Install(context);
        context.AddFrame(new Watcher(context, settings).Frame);
        context.Log("SharedDialogue: conversations are shared with the clan");
    }
}

sealed class Settings
{
    [Setting("Pause during conversations", Server = true, Hint = "The world stands still while a clan member talks to someone")]
    public bool Pause { get; set; } = true;

    [Setting("Resume after minutes without a reply", Min = 0, Max = 60, Server = true, Hint = "0 waits until the conversation ends")]
    public int ResumeMinutes { get; set; } = 2;

    [Setting("Move my camera to the conversation", Hint = "When a clanmate talks to someone; it returns when the conversation closes")]
    public bool MoveCamera { get; set; } = true;
}
