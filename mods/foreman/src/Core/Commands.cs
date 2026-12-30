using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Foreman.Core;

// Everything a player can ask for. All of them also work while the game is paused. The server decides (Rights.cs); a refusal is told to the clan.

/// <summary>Any of Foreman's commands.</summary>
public abstract record ForemanCommand : SimCommand, IPausedCommand;

/// <summary>Ticks or unticks a squad.</summary>
public sealed record ManageSquad(int Squad, bool Managed) : ForemanCommand;
/// <summary>What the people of a squad wear who have no outfit of their own; <see cref="Outfit.None"/>: nothing in particular.</summary>
public sealed record SquadOutfit(int Squad, int Outfit) : ForemanCommand;
/// <summary>Leaves people of a ticked squad out, or takes them back in.</summary>
public sealed record ExcludePeople(IReadOnlyList<CharacterId> People, bool Excluded) : ForemanCommand;
/// <summary>Sets one column for some people (one cell, or a whole column).</summary>
public sealed record SetPriority(IReadOnlyList<CharacterId> People, Category Category, byte Value) : ForemanCommand;
/// <summary>Gives people an outfit, <see cref="Outfit.None"/>, or <see cref="Outfit.AsSquad"/>.</summary>
public sealed record PersonOutfit(IReadOnlyList<CharacterId> People, int Outfit) : ForemanCommand;
/// <summary>Has people look for the gear of their outfits now.</summary>
public sealed record EquipNow(IReadOnlyList<CharacterId> People) : ForemanCommand;
/// <summary>Adds an outfit (id 0) or changes one.</summary>
public sealed record SaveOutfit(Outfit Outfit) : ForemanCommand;
public sealed record DeleteOutfit(int Outfit) : ForemanCommand;
public sealed record SetStation(string Site, StationSetting Setting) : ForemanCommand;
/// <summary>Whether gear may be taken from a storage.</summary>
public sealed record UseStore(string Site, bool Used) : ForemanCommand;
public sealed record SetSettings(BaseSettings Settings) : ForemanCommand;
/// <summary>Unticks every squad the sender controls, so everyone in them has their own jobs back.</summary>
public sealed record ReleaseEveryone : ForemanCommand;
/// <summary>Whether people may leave the walls for their work.</summary>
public sealed record SetWalls(IReadOnlyList<CharacterId> People, bool Leave) : ForemanCommand;
/// <summary>
/// Switches Optimize for the grid on or off for the ticked squads the sender controls. On: the 1s are shared out at once (<c>Work/Planner.cs</c>
/// TeamGrid) and again every <see cref="ForemanSystem.AutoHours"/>; off: the numbers stay as they are.
/// </summary>
public sealed record AutoWork(bool On) : ForemanCommand;
/// <summary>Puts back what of Optimize's changes to the grid since it was switched on is still there, for the squads the sender controls, and switches it off.</summary>
public sealed record UndoWork : ForemanCommand;
/// <summary>As <see cref="AutoWork"/>, for the outfits: gives those without one an outfit that suits their skills, and has everyone fetch theirs.</summary>
public sealed record AutoGear(bool On) : ForemanCommand;
/// <summary>Puts back the outfit choices from before Optimize was switched on, and switches it off. What was swapped stays swapped.</summary>
public sealed record UndoGear : ForemanCommand;

static class Commands
{
    const int MostPeople = 1000, MostSite = 200;

    public static void Register(ModContext context)
    {
        Add<ManageSquad>("manage", (w, c) => { w.Write(c.Squad); w.Write(c.Managed); }, (r, t) => new(r.ReadInt32(), r.ReadBoolean()) { Tick = t });
        Add<SquadOutfit>("squad-outfit", (w, c) => { w.Write(c.Squad); w.Write(c.Outfit); }, (r, t) => new(r.ReadInt32(), r.ReadInt32()) { Tick = t });
        Add<ExcludePeople>("exclude", (w, c) => { People(w, c.People); w.Write(c.Excluded); }, (r, t) => new(People(r), r.ReadBoolean()) { Tick = t });
        Add<SetPriority>("priority", (w, c) => { People(w, c.People); w.Write((byte)c.Category); w.Write(c.Value); },
            (r, t) => new(People(r), Known((Category)r.ReadByte()), r.ReadByte() is var v && Priority.Valid(v) ? v : throw Wire.Bad("priority")) { Tick = t });
        Add<PersonOutfit>("outfit", (w, c) => { People(w, c.People); w.Write(c.Outfit); }, (r, t) => new(People(r), r.ReadInt32()) { Tick = t });
        Add<EquipNow>("equip", (w, c) => People(w, c.People), (r, t) => new(People(r)) { Tick = t });
        Add<SaveOutfit>("save-outfit", (w, c) => Wire.Write(w, c.Outfit), (r, t) => new(Wire.ReadOutfit(r)) { Tick = t });
        Add<DeleteOutfit>("delete-outfit", (w, c) => w.Write(c.Outfit), (r, t) => new(r.ReadInt32()) { Tick = t });
        Add<SetStation>("station", (w, c) => { w.Write(c.Site); Wire.Write(w, c.Setting); }, (r, t) => new(Site(r), Wire.ReadStation(r)) { Tick = t });
        Add<UseStore>("store", (w, c) => { w.Write(c.Site); w.Write(c.Used); }, (r, t) => new(Site(r), r.ReadBoolean()) { Tick = t });
        Add<SetSettings>("settings", (w, c) => w.Write((byte)c.Settings), (r, t) => new((BaseSettings)r.ReadByte() & BaseSettings.Known) { Tick = t });
        Add<ReleaseEveryone>("release", (_, _) => { }, (_, t) => new() { Tick = t });
        Add<SetWalls>("walls", (w, c) => { People(w, c.People); w.Write(c.Leave); }, (r, t) => new(People(r), r.ReadBoolean()) { Tick = t });
        Add<AutoWork>("auto-work", (w, c) => w.Write(c.On), (r, t) => new(r.ReadBoolean()) { Tick = t });
        Add<UndoWork>("undo-work", (_, _) => { }, (_, t) => new() { Tick = t });
        Add<AutoGear>("auto-gear", (w, c) => w.Write(c.On), (r, t) => new(r.ReadBoolean()) { Tick = t });
        Add<UndoGear>("undo-gear", (_, _) => { }, (_, t) => new() { Tick = t });

        // The hub drops what a seat without a clan sends; whether it may change the thing itself is checked where it is applied, so it can be told why.
        void Add<T>(string name, Action<BinaryWriter, T> write, Func<BinaryReader, long, T> read) where T : ForemanCommand =>
            context.RegisterCommand(name, new Codec<T>(write, read), (world, c) => world.Players.SeatOf(c) is { Faction.Exists: true });
    }

    static void People(BinaryWriter w, IReadOnlyList<CharacterId> people) => Wire.Write(w, people, Wire.Write);
    static CharacterId[] People(BinaryReader r) => Wire.Read(r, Wire.ReadId, MostPeople);
    static string Site(BinaryReader r) => r.ReadString() is { Length: > 0 and <= MostSite } s ? s : throw Wire.Bad("building id");
    static Category Known(Category c) => Enum.IsDefined(c) ? c : throw Wire.Bad("category");

    sealed class Codec<T>(Action<BinaryWriter, T> write, Func<BinaryReader, long, T> read) : ICommandCodec<T> where T : ForemanCommand
    {
        public void Write(BinaryWriter writer, T command) => write(writer, command);
        public T Read(BinaryReader reader, long tick) => read(reader, tick);
    }
}
