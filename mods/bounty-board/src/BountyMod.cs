using Meitou.Game.Host.Input;
using Meitou.Modding;
using Meitou.Simulation;

namespace BountyBoard;

/// <summary>
/// Reading a wanted poster puts its target on the clan's bounty board, and so does seeing someone who carries a bounty; a window lists what the
/// clan knows, with a flag on the map where it last saw a target.
/// </summary>
public sealed class BountyMod : IMod
{
    public void Initialize(ModContext context)
    {
        if (BountySystem.Responsible is null)
            context.LogError("this Meitou hides which clan killed or captured a target: the board learns it only by sight");
        context.RegisterCommand("edit", new BountyEditCodec(), BountySystem.Allows);
        context.RegisterSnapshotExtra("board", new BountyViewCodec());
        context.AddSystem("board", _ => new BountySystem(), SystemAnchor.AfterPart(StandardParts.Combat));

        foreach (string poster in Posters.All.Keys)
            context.AddItemUse(poster, use => use.World.Characters.TryResolveNext(use.User, out int slot)
                && use.World.Characters.Cold(slot) is { IsPlayer: true } reader
                && use.World.SystemOf<BountySystem>()?.Read(use.World, reader, poster) == true);

        var board = new Board(new Targets(context.Data, () => context.Population));
        var window = new BountyWindow(context, board);
        context.AddUi(new Pins(board));
        context.MeitouUi.AddPanel(BountyWindow.Id, BountyWindow.Options, window.Draw);
        context.MeitouUi.AddNavButton("open", "BNTY", _ => context.Interface.IsWindowOpen(BountyWindow.Id), _ => window.Toggle(),
            "Bounties your clan is hunting");
        context.AddKeyAction("toggle", "Bounty Board", key =>
        {
            if (context.MeitouUi.Active) window.Toggle();
            else key.Frame?.Notify("The Bounty Board needs the Meitou interface.");
        }, Binding.Of(Key.B).With(KeyModifiers.Ctrl));
        context.AddConsoleCommand("bounty", "bounty [pin|unpin|remove <line number or record id>]", "Bounty Board: list your clan's bounties, or change one",
            command => BountyConsole.Run(context, board, command));
    }
}
