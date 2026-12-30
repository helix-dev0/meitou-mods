using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Party;

/// <summary>What to do with a squad's control list.</summary>
public enum Access : byte
{
    /// <summary>Only the player who asks.</summary>
    Private,
    /// <summary>The whole clan.</summary>
    Shared,
    /// <summary>Also the player of the named seat.</summary>
    Allow,
    /// <summary>Not the player of the named seat.</summary>
    Deny,
}

/// <summary>Changes who controls a squad; <paramref name="Member"/> is a seat, for Allow and Deny.</summary>
public sealed record SquadAccessCommand(int Squad, Access Access, int Member) : SimCommand;

/// <summary>Makes one of the player's characters the one the party window shows for them.</summary>
public sealed record MainCommand(CharacterId Character) : SimCommand;

/// <summary>A clan player in the party window: their main and the squads whose list names them.</summary>
public readonly record struct PartyMember(int Seat, CharacterId Main, int[] Squads);

/// <summary>Every seated clan player, for the players' windows.</summary>
public sealed record PartyView(IReadOnlyList<PartyMember> Members);

sealed class SquadAccessCodec : ICommandCodec<SquadAccessCommand>
{
    public void Write(BinaryWriter writer, SquadAccessCommand command)
    {
        writer.Write(command.Squad);
        writer.Write((byte)command.Access);
        writer.Write(command.Member);
    }

    public SquadAccessCommand Read(BinaryReader reader, long tick) =>
        new(reader.ReadInt32(), (Access)reader.ReadByte(), reader.ReadInt32()) { Tick = tick };
}

sealed class MainCodec : ICommandCodec<MainCommand>
{
    public void Write(BinaryWriter writer, MainCommand command)
    {
        writer.Write(command.Character.Slot);
        writer.Write(command.Character.Generation);
    }

    public MainCommand Read(BinaryReader reader, long tick) => new(new CharacterId(reader.ReadInt32(), reader.ReadInt32())) { Tick = tick };
}

sealed class PartyViewCodec : ISnapshotExtraCodec<PartyView>
{
    public void Write(BinaryWriter writer, PartyView extra)
    {
        writer.Write(extra.Members.Count);
        foreach (var (seat, main, squads) in extra.Members)
        {
            writer.Write(seat);
            writer.Write(main.Slot);
            writer.Write(main.Generation);
            writer.Write(squads.Length);
            foreach (int squad in squads) writer.Write(squad);
        }
    }

    public PartyView Read(BinaryReader reader)
    {
        var members = new PartyMember[Count(reader)];
        for (int i = 0; i < members.Length; i++)
        {
            int seat = reader.ReadInt32();
            var main = new CharacterId(reader.ReadInt32(), reader.ReadInt32());
            var squads = new int[Count(reader)];
            for (int k = 0; k < squads.Length; k++) squads[k] = reader.ReadInt32();
            members[i] = new(seat, main, squads);
        }
        return new(members);
    }

    static int Count(BinaryReader reader) =>
        reader.ReadInt32() is >= 0 and <= 4096 and var n ? n : throw new InvalidDataException("bad party count");
}
