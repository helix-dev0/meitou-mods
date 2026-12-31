using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Foreman.Core;

// What the players' windows show. Every client gets every clan's; ClientModel gives the window only the viewer's own. Names, skills, current tasks and job
// lists are not here: they are in the snapshot's CharacterSnapshot already.

/// <summary>A ticked squad, or one the AI runs. A squad that is neither has no row.</summary>
public sealed record SquadRow(int Squad, bool Managed, bool Autonomous, int Outfit, AutoParts Auto = AutoParts.None);

[Flags]
public enum PersonFlags : byte
{
    None = 0, Excluded = 1,
    /// <summary>Offline with their player: nothing happens to them until they are back.</summary>
    Away = 2,
    /// <summary>On an errand of the gear side.</summary>
    Errand = 4,
    /// <summary>Something of what Optimize last changed for them is still there for Undo to put back: in the grid; their outfit.</summary>
    UndoWork = 8,
    UndoGear = 16,
    /// <summary>They may leave the walls for their work (<see cref="WallRule.Leave"/>).</summary>
    Leaves = 32,
    /// <summary>They have a number in the Guard column and the alarm rings at their outpost.</summary>
    Alarm = 64,
    /// <summary>A 1 in the Guard column, and no turret left for them.</summary>
    NoTurret = 128,
}

/// <summary>
/// A member of a ticked squad. <paramref name="Priorities"/> is by <see cref="Category"/>, empty until the first fill. <paramref name="Gear"/> is the gear
/// side's short note ("Fetching Iron Hat"), empty for none.
/// </summary>
public sealed record PersonRow(CharacterId Id, int Squad, byte[] Priorities, PersonFlags Flags, int Outfit, string Gear)
{
    /// <summary>The skills the window shows, in this order: a client has them of its selected characters only.</summary>
    public static readonly StatsEnumerated[] SkillStats =
    [
        StatsEnumerated.Medic, StatsEnumerated.Engineering, StatsEnumerated.Farming, StatsEnumerated.Cooking, StatsEnumerated.Labouring,
        StatsEnumerated.Science, StatsEnumerated.SmithingWeapon, StatsEnumerated.SmithingArmour, StatsEnumerated.SmithingBow,
        StatsEnumerated.Robotics, StatsEnumerated.Strength,
    ];
    /// <summary>By <see cref="SkillStats"/>, rounded down; empty when the server has none.</summary>
    public byte[] Skills { get; init; } = [];
    /// <summary><see cref="Person.Kept"/>.</summary>
    public int Kept { get; init; }
    public IdleWhy Idle { get; init; }
    /// <summary>The name of the turret they are at or called to; empty for none.</summary>
    public string Turret { get; init; } = "";
}

/// <summary>Why someone who could work a station has none: there is none for them, or only one their full pack keeps them from.</summary>
public enum IdleWhy : byte { None, NoWork, PackFull }

/// <summary>
/// Why nobody is wanted at a station. <see cref="Outside"/>: beyond the walls, and nobody may leave them. <see cref="NoRoom"/>: what it makes has nowhere
/// to go, its output and the storages are full. <see cref="NoInput"/>: something it takes is spent and there is none to fetch.
/// </summary>
public enum StationState : byte { Open, SwitchedOff, BillsMet, NothingToDo, NoPower, Outside, NoRoom, NoInput }

/// <summary>A station of the base with who is sent to it; <paramref name="Seats"/> is how many it holds.</summary>
public sealed record StationRow(string Site, string Name, Category Category, StationSetting Setting, int Seats, StationState State,
    IReadOnlyList<CharacterId> Workers)
{
    /// <summary>The record of the item there is no room for (<see cref="StationState.NoRoom"/>), none of (<see cref="StationState.NoInput"/>), or
    /// whose bill "Unpause at" holds (<see cref="StationState.BillsMet"/>); else empty.</summary>
    public string Item { get; init; } = "";
    /// <summary>For such a bill, the stock at which it goes on.</summary>
    public int ResumeAt { get; init; }
}

public enum HoldupKind : byte { NoRoom, NoInput, NoPower, PacksFull, NoWork }

/// <summary>Something that holds work up, with the record of the item and the station's name where its kind has one.</summary>
public sealed record Holdup(HoldupKind Kind, string Item = "", string Station = "");

/// <summary><paramref name="Forbidden"/>: its "Take priority" in the game is Forbidden, so nothing is taken from it whatever its tick says.</summary>
public sealed record StoreRow(string Site, string Name, bool Used, bool Forbidden = false);

/// <summary>Gear in the storages that are used, for the outfit editor: <paramref name="Best"/> is the highest level among them.</summary>
public sealed record StockRow(string Record, GearSlot Slot, int Best, int Count);

public sealed record ClanView(int Faction, BaseSettings Settings, IReadOnlyList<SquadRow> Squads, IReadOnlyList<PersonRow> People,
    IReadOnlyList<Outfit> Outfits, IReadOnlyList<StationRow> Stations, IReadOnlyList<StoreRow> Stores, IReadOnlyList<StockRow> Stock)
{
    /// <summary>What holds the work up, the biggest first, four at most.</summary>
    public IReadOnlyList<Holdup> Holdups { get; init; } = [];
    /// <summary>What a clan sees that has set nothing yet.</summary>
    public static readonly ClanView Empty = new(-1, BaseSettings.All, [], [], [], [], [], []);
}

/// <summary>Everything Foreman sends to the players. Immutable.</summary>
public sealed record ForemanView(IReadOnlyList<ClanView> Clans);

sealed class ForemanViewCodec : ISnapshotExtraCodec<ForemanView>
{
    public void Write(BinaryWriter writer, ForemanView extra) => Wire.Write(writer, extra.Clans, static (w, c) =>
    {
        w.Write(c.Faction);
        w.Write((byte)c.Settings);
        Wire.Write(w, c.Squads, static (w, s) => { w.Write(s.Squad); w.Write(s.Managed); w.Write(s.Autonomous); w.Write(s.Outfit); w.Write((byte)s.Auto); });
        Wire.Write(w, c.People, static (w, p) =>
        {
            Wire.Write(w, p.Id); w.Write(p.Squad); w.Write(p.Priorities.Length > 0);
            if (p.Priorities.Length > 0) Wire.Write(w, p.Priorities);
            w.Write((byte)p.Flags); w.Write(p.Outfit); w.Write(p.Gear); w.Write((byte)p.Skills.Length); w.Write(p.Skills); w.Write(p.Kept); w.Write((byte)p.Idle); w.Write(p.Turret);
        });
        Wire.Write(w, c.Outfits, Wire.Write);
        Wire.Write(w, c.Stations, static (w, s) =>
        {
            w.Write(s.Site); w.Write(s.Name); w.Write((byte)s.Category); Wire.Write(w, s.Setting); w.Write(s.Seats); w.Write((byte)s.State);
            Wire.Write(w, s.Workers, Wire.Write); w.Write(s.Item); w.Write(s.ResumeAt);
        });
        Wire.Write(w, c.Stores, static (w, s) => { w.Write(s.Site); w.Write(s.Name); w.Write(s.Used); w.Write(s.Forbidden); });
        Wire.Write(w, c.Stock, static (w, s) => { w.Write(s.Record); w.Write((byte)s.Slot); w.Write(s.Best); w.Write(s.Count); });
        Wire.Write(w, c.Holdups, static (w, h) => { w.Write((byte)h.Kind); w.Write(h.Item); w.Write(h.Station); });
    });

    public ForemanView Read(BinaryReader reader) => new(Wire.Read(reader, static r => new ClanView(r.ReadInt32(), (BaseSettings)r.ReadByte(),
        Wire.Read(r, static r => new SquadRow(r.ReadInt32(), r.ReadBoolean(), r.ReadBoolean(), r.ReadInt32(), (AutoParts)r.ReadByte())),
        Wire.Read(r, static r => new PersonRow(Wire.ReadId(r), r.ReadInt32(), r.ReadBoolean() ? Wire.ReadGrid(r) : [], (PersonFlags)r.ReadByte(),
            r.ReadInt32(), r.ReadString()) { Skills = r.ReadBytes(r.ReadByte()), Kept = r.ReadInt32(), Idle = (IdleWhy)r.ReadByte(), Turret = r.ReadString() }),
        Wire.Read(r, Wire.ReadOutfit),
        Wire.Read(r, static r => new StationRow(r.ReadString(), r.ReadString(), (Category)r.ReadByte(), Wire.ReadStation(r), r.ReadInt32(),
            (StationState)r.ReadByte(), Wire.Read(r, Wire.ReadId)) { Item = r.ReadString(), ResumeAt = r.ReadInt32() }),
        Wire.Read(r, static r => new StoreRow(r.ReadString(), r.ReadString(), r.ReadBoolean(), r.ReadBoolean())),
        Wire.Read(r, static r => new StockRow(r.ReadString(), (GearSlot)r.ReadByte(), r.ReadInt32(), r.ReadInt32())))
        { Holdups = Wire.Read(r, static r => new Holdup((HoldupKind)r.ReadByte(), r.ReadString(), r.ReadString())) }));
}
