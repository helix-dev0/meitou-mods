using System.Numerics;
using Meitou.Simulation;

namespace Stockroom.Core;

// What the server counts and every player's window reads. Each game receives every clan's part; the window shows only the viewer's own.
// Items and buildings are record string ids: names, icons, prices and item kinds are looked up in the player's game, in the player's language.
// A day is a game day of 24 game hours. Immutable once published.

public sealed record StockroomView(IReadOnlyList<ClanStock> Clans)
{
    public static readonly StockroomView Empty = new([]);
}

/// <summary>A played clan. <paramref name="Faction"/> is its faction index in the world.</summary>
public sealed record ClanStock(int Faction, IReadOnlyList<Outpost> Outposts);

/// <summary>
/// An outpost, or with <paramref name="Town"/> -1 what the clan has outside of any (left out when there is nothing). Ordered by the outpost's number, the
/// outside part last.
/// </summary>
public sealed record Outpost(int Town, string Name, IReadOnlyList<Store> Stores, IReadOnlyList<Maker> Makers, IReadOnlyList<Person> People);

/// <summary>So many units of an item, whatever its quality or material.</summary>
public readonly record struct Held(string Item, int Count);

/// <summary>
/// A finished storage building. <paramref name="Own"/> is the one item it is made for or limited to, "" for a mixed one. <paramref name="Capacity"/> is how
/// many units of <paramref name="Own"/> it holds when full, 0 for a mixed one. <paramref name="Fill"/> is the share of its room in use, 0 to 1.
/// </summary>
public sealed record Store(string Site, string Building, Vector3 Position, string Own, int Capacity, float Fill, IReadOnlyList<Held> Items);

/// <summary>A person of the clan who is at this outpost, with what they carry, their worn gear left out.</summary>
public sealed record Person(CharacterId Id, string Name, Vector3 Position, IReadOnlyList<Held> Items);

/// <summary>Why a machine makes no more than it does: the first that applies, in this order.</summary>
public enum Holdup : byte
{
    None = 0,
    /// <summary>Damaged so far that it does not work, or not finished.</summary>
    Broken,
    NoPower,
    /// <summary>Its output is full and nobody takes it away.</summary>
    Full,
    /// <summary>It has none, or less than one more needs, of <see cref="Maker.Lacks"/>.</summary>
    Lacks,
    /// <summary>A bench with nothing to make.</summary>
    NoOrder,
    Growing,
    /// <summary>A ripe farm that nobody harvests.</summary>
    Ripe,
    /// <summary>Nobody works at it.</summary>
    Nobody,
}

/// <summary>An input: units per one of the output, and units used a day on average over <see cref="Maker.Hours"/>.</summary>
public readonly record struct Intake(string Item, float PerUnit, float UsedPerDay);

/// <summary>
/// A machine, farm, crafting bench or ore rock. <paramref name="Makes"/> is its product, on a bench the one being made or next, "" for none.
/// <paramref name="Items"/> is what lies in it, inputs and output together. <paramref name="Workers"/> of <paramref name="Spots"/> work there now
/// (0 spots: it runs by itself). <paramref name="PerDay"/> is what it made a day, on average over the last <paramref name="Hours"/> game hours in which it
/// could run (24 at most; under 1 the window says "Measuring"). <paramref name="MostPerDay"/> is what it would make with every spot filled by average
/// workers and nothing short. <paramref name="Working"/>: it is making something right now. A farm (<see cref="Maker.ByCrop"/>) goes by whole crops.
/// </summary>
public sealed record Maker(string Site, string Building, Vector3 Position, string Makes, IReadOnlyList<Intake> Inputs, IReadOnlyList<Held> Items,
    int Workers, int Spots, float PerDay, float MostPerDay, float Hours, bool Working, Holdup Holdup, string Lacks)
{
    /// <summary>A bench makes several things: everything finished over <see cref="Hours"/>, a day. Empty for the rest, where <see cref="PerDay"/> says it.</summary>
    public IReadOnlyList<(string Item, float PerDay)> Finished { get; init; } = [];

    /// <summary>A farm: <see cref="PerDay"/> and <see cref="Hours"/> are of its last whole crop, planting to planting, and <see cref="Hours"/> 0 means
    /// none is measured yet. Its inputs' <see cref="Intake.UsedPerDay"/> stay averages of the last 24 hours, 0 until one is measured.</summary>
    public bool ByCrop { get; init; }
}
