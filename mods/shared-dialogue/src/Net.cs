using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace SharedDialogue;

/// <summary>Whether the sender is in the middle of something a conversation window should not interrupt. Also taken while the world is paused.</summary>
public sealed record BusyCommand(bool Busy) : SimCommand, IPausedCommand;

/// <summary>
/// Who talks (<paramref name="Talkers"/>, seats), who watches whom, and whether the world stands still for it. Every player of every clan gets it, so it
/// has no word of a conversation.
/// </summary>
public sealed record TalksView(bool Holding, IReadOnlyList<int> Talkers, IReadOnlyList<(int Watcher, int Talker)> Watching);

sealed class BusyCodec : ICommandCodec<BusyCommand>
{
    public void Write(BinaryWriter writer, BusyCommand command) => writer.Write(command.Busy);

    public BusyCommand Read(BinaryReader reader, long tick) => new(reader.ReadBoolean()) { Tick = tick };
}

sealed class TalksCodec : ISnapshotExtraCodec<TalksView>
{
    public void Write(BinaryWriter writer, TalksView extra)
    {
        writer.Write(extra.Holding);
        writer.Write(extra.Talkers.Count);
        foreach (int seat in extra.Talkers) writer.Write(seat);
        writer.Write(extra.Watching.Count);
        foreach (var (watcher, talker) in extra.Watching)
        {
            writer.Write(watcher);
            writer.Write(talker);
        }
    }

    public TalksView Read(BinaryReader reader)
    {
        bool holding = reader.ReadBoolean();
        var talkers = new int[Count(reader)];
        for (int i = 0; i < talkers.Length; i++) talkers[i] = reader.ReadInt32();
        var watching = new (int, int)[Count(reader)];
        for (int i = 0; i < watching.Length; i++) watching[i] = (reader.ReadInt32(), reader.ReadInt32());
        return new(holding, talkers, watching);
    }

    static int Count(BinaryReader reader) =>
        reader.ReadInt32() is >= 0 and <= 4096 and var n ? n : throw new InvalidDataException("bad conversation count");
}
