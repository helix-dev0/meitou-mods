using Foreman.Clean;
using Foreman.Core;
using Foreman.Gear;
using Foreman.Window;
using Foreman.Work;
using Meitou.Modding;
using Meitou.Simulation;

namespace Foreman;

/// <summary>
/// A grid of who does which work and named outfits, for the squads a player ticks (ARCHITECTURE.md). The work and gear rules come from
/// Meitou Work Manager and Meitou Auto Equip by Sivert Gullberg Hansen (PolyForm Noncommercial 1.0.0, assets/LICENSE-sivert-io.md).
/// </summary>
public sealed class ForemanMod : IMod
{
    public void Initialize(ModContext context)
    {
        string mod = context.Id;
        Commands.Register(context);
        context.RegisterSnapshotExtra("view", new ForemanViewCodec());
        context.AddSystem("foreman", _ =>
        {
            var work = new WorkPlanner();
            return new ForemanSystem(mod, context.Population, work, new GearKeeper(work), new Cleaner(work));
        }, SystemAnchor.End);

        var model = new ClientModel(context);
        var panel = ForemanWindow.Install(context, model);
        context.AddConsoleCommand("foreman", ForemanConsole.Usage, "Taskmaster: who is managed, the grid and the outfits",
            new ForemanConsole(model, panel.Toggle).Run);
    }
}
