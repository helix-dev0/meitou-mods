using Meitou.Game.Host.Input;
using Meitou.Modding;
using Meitou.Simulation;

namespace Party;

/// <summary>
/// A movable window with the clan's online players, their squads and health, that never takes control of anyone; control lists every player may set
/// for the squads they control; and a clan owner who obeys those lists.
/// </summary>
public sealed class PartyMod : IMod
{
    public void Initialize(ModContext context)
    {
        OwnerPatch.Install(context);
        ClickPatch.Install(context);
        ControlLists.Check(context);
        if (!Host.Complete) context.LogError("some interface members were not found: following a clanmate may not work");
        context.RegisterCommand("squad", new SquadAccessCodec(), PartySystem.Allows);
        context.RegisterCommand("main", new MainCodec(), PartySystem.Allows);
        context.RegisterSnapshotExtra("members", new PartyViewCodec());
        string mod = context.Id;
        context.AddSystem("party", _ => new PartySystem(mod), SystemAnchor.AfterPart(StandardParts.Combat));

        var model = new PartyModel(context);
        SquadBar.Install(context, model.Settings);
        if (Hud.Install(context)) context.AddFrame(new PartyDock(context, model, new SquadSettings(context, model)).Frame);
        context.AddFrame(new PartyWindow(context, model).Frame);
        context.AddKeyAction("toggle", "Party window", _ => model.Toggle(), Binding.Of(Key.P).With(KeyModifiers.Ctrl));
        context.MeitouUi.AddNavButton("party", "PRTY", _ => model.Settings.Open, _ => model.Toggle(), "Clanmates and who controls your squads");
        context.AddConsoleCommand("party", PartyConsole.Usage, "Party: list the clan, set a squad's players, look at or follow a clanmate",
            new PartyConsole(model).Run);
    }
}
