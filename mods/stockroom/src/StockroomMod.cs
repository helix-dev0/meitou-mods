using Meitou.Modding;
using Meitou.Simulation;
using Stockroom.Core;
using Stockroom.Window;

namespace Stockroom;

/// <summary>One window per outpost: how much there is of every item, where it is, and what the machines make and use a day.</summary>
public sealed class StockroomMod : IMod
{
    public void Initialize(ModContext context)
    {
        context.RegisterSnapshotExtra("view", new ViewCodec());
        context.AddSystem("stockroom", _ => new StockroomSystem(context.Log), SystemAnchor.End);

        // The newest snapshot's view, looked up once a snapshot. Both run on the interface's thread.
        WorldSnapshot? latest = null, seen = null;
        var view = StockroomView.Empty;
        context.AddFrame(frame => latest = frame.Snapshot);
        StockroomWindow.Install(context, () =>
        {
            if (!ReferenceEquals(latest, seen))
            {
                seen = latest;
                view = latest?.Extras.OfType<StockroomView>().FirstOrDefault() ?? StockroomView.Empty;
            }
            return view;
        });
    }
}
