using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace BountyBoard;

public enum BountyChange : byte { Remove, PinOn, PinOff }

/// <summary>
/// Changes one entry of the sender's own clan board, at once even in a paused game. The clan comes from the seat that sent it, never from the
/// command.
/// </summary>
public sealed record BountyEditCommand(string Key, BountyChange Change) : SimCommand, IPausedCommand;

/// <summary>A target's state as far as the clan knows; names and rewards come from each machine's own game data.</summary>
public enum BountyStatus : byte { Wanted, Dead, Captured }

/// <summary>
/// One target, holding only what the clan knows. <paramref name="Key"/> is its character record (or the poster's when the data has no such
/// character), or "@" and the lasting id for an ordinary person, the only kind with a <paramref name="Name"/> and <paramref name="Record"/> here.
/// <paramref name="Poster"/> is "" for a line made by sight. The place and <paramref name="Hours"/>, the game hour of the last sighting, are zero
/// until <paramref name="Seen"/>; <paramref name="Reward"/> and <paramref name="Payers"/> (faction record ids, a line each) are the bounty as last
/// seen on them, 0 and "" if none was.
/// </summary>
public sealed record BountyLine(string Key, string Poster, bool Pin, BountyStatus Status, bool Seen, float X, float Z, double Hours,
    string Name, string Record, int Reward, string Payers);

public sealed record ClanBoard(string Clan, IReadOnlyList<BountyLine> Lines);

/// <summary>Every clan's board: snapshot extras go to all clients alike, so each shows only its own clan's.</summary>
public sealed record BountyView(IReadOnlyList<ClanBoard> Boards)
{
    public IReadOnlyList<BountyLine> Of(WorldSnapshot snapshot) =>
        Boards.FirstOrDefault(b => b.Clan == snapshot.Viewer.FactionId)?.Lines ?? [];

    public static BountyView? In(WorldSnapshot snapshot) => snapshot.Extras.OfType<BountyView>().FirstOrDefault();
}

sealed class BountyEditCodec : ICommandCodec<BountyEditCommand>
{
    public void Write(BinaryWriter writer, BountyEditCommand command)
    {
        writer.Write(command.Key);
        writer.Write((byte)command.Change);
    }

    public BountyEditCommand Read(BinaryReader reader, long tick)
    {
        string key = reader.ReadString();
        var change = (BountyChange)reader.ReadByte();
        if (key.Length > 128 || change > BountyChange.PinOff) throw new InvalidDataException("bad bounty edit");
        return new(key, change) { Tick = tick };
    }
}

sealed class BountyViewCodec : ISnapshotExtraCodec<BountyView>
{
    public void Write(BinaryWriter writer, BountyView extra)
    {
        writer.Write(extra.Boards.Count);
        foreach (var board in extra.Boards)
        {
            writer.Write(board.Clan);
            writer.Write(board.Lines.Count);
            foreach (var line in board.Lines)
            {
                writer.Write(line.Key);
                writer.Write(line.Poster);
                writer.Write(line.Pin);
                writer.Write((byte)line.Status);
                writer.Write(line.Seen);
                writer.Write(line.X);
                writer.Write(line.Z);
                writer.Write(line.Hours);
                writer.Write(line.Name);
                writer.Write(line.Record);
                writer.Write(line.Reward);
                writer.Write(line.Payers);
            }
        }
    }

    public BountyView Read(BinaryReader reader)
    {
        var boards = new ClanBoard[Count(reader)];
        for (int i = 0; i < boards.Length; i++)
        {
            string clan = reader.ReadString();
            var lines = new BountyLine[Count(reader)];
            for (int k = 0; k < lines.Length; k++)
                lines[k] = new(reader.ReadString(), reader.ReadString(), reader.ReadBoolean(), (BountyStatus)reader.ReadByte(),
                    reader.ReadBoolean(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadDouble(), reader.ReadString(), reader.ReadString(),
                    reader.ReadInt32(), reader.ReadString());
            boards[i] = new(clan, lines);
        }
        return new(boards);
    }

    static int Count(BinaryReader reader) =>
        reader.ReadInt32() is >= 0 and <= 4096 and var n ? n : throw new InvalidDataException("bad bounty count");
}
