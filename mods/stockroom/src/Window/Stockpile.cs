using System.Numerics;
using Stockroom.Core;

namespace Stockroom.Window;

/// <summary>Whose numbers the window shows.</summary>
static class Viewer
{
    /// <summary>
    /// The viewer's own clan, of all that arrive, and its outpost <paramref name="town"/>, else its first. <c>Heard</c>: the server has sent
    /// something. The outposts come with the most built first, what is outside them last, so that the window opens on the main base.
    /// </summary>
    public static (bool Heard, ClanStock? Clan, Outpost? Outpost) Of(StockroomView view, int faction, int town)
    {
        var clan = view.Clans.FirstOrDefault(c => c.Faction == faction);
        if (clan is not null)
            clan = clan with { Outposts = [.. clan.Outposts.OrderBy(o => o.Town < 0).ThenByDescending(o => o.Stores.Count + o.Makers.Count)] };
        return (view.Clans.Count > 0, clan, clan?.Outposts.FirstOrDefault(o => o.Town == town) ?? clan?.Outposts.FirstOrDefault());
    }
}

/// <summary>Where so many of an item are: a storage, a machine or a person.</summary>
readonly record struct Spot(string Label, Vector3 Position, int Count);

/// <summary>One item at an outpost.</summary>
sealed class Good
{
    public required string Item, Name;
    public ItemKind Kind;
    public int Stored, Machines, Carried;
    /// <summary>The headline: storage and machines, and what people carry when the player counts it.</summary>
    public int Total;
    /// <summary>It has storage of its own here, with room for <see cref="Capacity"/>, of which <see cref="Dedicated"/> are taken.</summary>
    public bool HasOwn;
    public int Capacity, Dedicated;
    /// <summary>The share of its own storage that is taken; -1 without any.</summary>
    public float Fill = -1;
    /// <summary>Its own storage ran out: the 0 is red.</summary>
    public bool Red;
    public List<Spot> InStorage = [], InMachines = [], OnPeople = [];
}

readonly record struct Heap(string Item, string Name, int Count);

/// <summary>One storage building, or all of one name together.</summary>
sealed class Shed
{
    /// <summary>"Fabric Chest 1", or the group's name.</summary>
    public required string Label;
    /// <summary>"" for a mixed one.</summary>
    public string Own = "";
    public Vector3 Position;
    public string Site = "";
    /// <summary>Units of <see cref="Own"/> in it and room for them; both 0 for a mixed one.</summary>
    public int Used, Size;
    public float Fill;
    /// <summary>Most first.</summary>
    public List<Heap> Holds = [];
    /// <summary>The buildings of a group; empty for a single building.</summary>
    public List<Shed> Parts = [];
}

/// <summary>What an outpost holds, worked out once per view and choice.</summary>
sealed class Stockpile
{
    /// <summary>Full from this share on.</summary>
    public const float Brimming = .995f;

    /// <summary>In the order the player chose.</summary>
    public List<Good> Goods = [];
    /// <summary>Storages of one name together, the fullest first.</summary>
    public List<Shed> Sheds = [];
    public int Stores;
    /// <summary>Nothing at all is stored: greyed tiles only, and no red.</summary>
    public bool Nothing = true;
    public List<string> Full = [], Gone = [];

    public static Stockpile Of(Outpost outpost, IFacts facts, bool carried, SortBy sort)
    {
        var pile = new Stockpile { Stores = outpost.Stores.Count };
        var goods = new Dictionary<string, Good>(StringComparer.Ordinal);
        Good Get(string item)
        {
            if (!goods.TryGetValue(item, out var good))
                goods[item] = good = new Good { Item = item, Name = facts.ItemName(item), Kind = facts.Kind(item) };
            return good;
        }

        var storeLabels = Labels(outpost.Stores.Select(s => facts.BuildingName(s.Building)));
        var makerLabels = Labels(outpost.Makers.Select(m => facts.BuildingName(m.Building)));
        var groups = new Dictionary<(string, string), List<Shed>>();

        for (int i = 0; i < outpost.Stores.Count; i++)
        {
            var store = outpost.Stores[i];
            var holds = Sum(store.Items, facts);
            var shed = new Shed { Label = storeLabels[i], Own = store.Own, Position = store.Position, Site = store.Site, Holds = holds, Fill = store.Fill };
            foreach (var heap in holds)
            {
                var good = Get(heap.Item);
                good.Stored += heap.Count;
                good.InStorage.Add(new Spot(shed.Label, store.Position, heap.Count));
            }
            if (store.Own.Length > 0)
            {
                var own = Get(store.Own);
                own.HasOwn = true;
                own.Capacity += store.Capacity;
                foreach (var heap in holds)
                    if (heap.Item == store.Own) shed.Used += heap.Count;
                own.Dedicated += shed.Used;
                shed.Size = store.Capacity;
                if (shed.Size > 0) shed.Fill = shed.Used / (float)shed.Size;
            }
            var key = (facts.BuildingName(store.Building), store.Own);
            if (!groups.TryGetValue(key, out var parts)) groups[key] = parts = [];
            parts.Add(shed);
        }

        var setUp = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < outpost.Makers.Count; i++)
        {
            var maker = outpost.Makers[i];
            if (maker.Makes.Length > 0) setUp.Add(maker.Makes);
            foreach (var input in maker.Inputs) setUp.Add(input.Item);
            foreach (var (item, _) in maker.Finished) setUp.Add(item);
            foreach (var heap in Sum(maker.Items, facts))
            {
                var good = Get(heap.Item);
                good.Machines += heap.Count;
                good.InMachines.Add(new Spot(makerLabels[i], maker.Position, heap.Count));
            }
        }

        foreach (var person in outpost.People)
            foreach (var heap in Sum(person.Items, facts))
            {
                var good = Get(heap.Item);
                good.Carried += heap.Count;
                good.OnPeople.Add(new Spot(person.Name, person.Position, heap.Count));
            }

        foreach (var item in setUp) Get(item);

        foreach (var good in goods.Values)
        {
            good.Total = good.Stored + good.Machines + (carried ? good.Carried : 0);
            if (good.Capacity > 0) good.Fill = good.Dedicated / (float)good.Capacity;
            if (good.Total > 0) pile.Nothing = false;
            if (good.Total == 0 && !good.HasOwn && !setUp.Contains(good.Item)) continue;
            Order(good.InStorage);
            Order(good.InMachines);
            Order(good.OnPeople);
            pile.Goods.Add(good);
        }

        Comparison<Good> by = sort switch
        {
            SortBy.Name => ByName,
            SortBy.Fullest => (a, b) => b.Fill != a.Fill ? b.Fill.CompareTo(a.Fill) : b.Total != a.Total ? b.Total - a.Total : ByName(a, b),
            _ => (a, b) => b.Total != a.Total ? b.Total - a.Total : ByName(a, b),
        };
        pile.Goods.Sort(by);

        foreach (var good in pile.Goods)
        {
            good.Red = !pile.Nothing && good.HasOwn && good.Total == 0;
            if (good.HasOwn && good.Fill >= Brimming) pile.Full.Add(good.Name);
            if (good.HasOwn && good.Total == 0) pile.Gone.Add(good.Name);
        }
        pile.Full.Sort(StringComparer.CurrentCulture);
        pile.Gone.Sort(StringComparer.CurrentCulture);

        foreach (var ((name, own), parts) in groups)
        {
            if (parts.Count == 1)
            {
                // Alone of its name and limit; one with a number still has namesakes limited to something else.
                pile.Sheds.Add(parts[0]);
                continue;
            }
            var all = new Dictionary<string, int>(StringComparer.Ordinal);
            var group = new Shed { Label = name, Own = own, Parts = parts };
            float fill = 0;
            foreach (var part in parts)
            {
                group.Used += part.Used;
                group.Size += part.Size;
                fill += part.Fill;
                foreach (var heap in part.Holds) all[heap.Item] = all.GetValueOrDefault(heap.Item) + heap.Count;
            }
            group.Fill = group.Size > 0 ? group.Used / (float)group.Size : fill / parts.Count;
            group.Holds = Sorted(all, facts);
            pile.Sheds.Add(group);
        }
        pile.Sheds.Sort((a, b) => b.Fill != a.Fill ? b.Fill.CompareTo(a.Fill) : string.Compare(a.Label, b.Label, StringComparison.CurrentCulture));
        return pile;
    }

    static int ByName(Good a, Good b)
    {
        int by = string.Compare(a.Name, b.Name, StringComparison.CurrentCulture);
        return by != 0 ? by : string.CompareOrdinal(a.Item, b.Item);
    }

    static void Order(List<Spot> spots) =>
        spots.Sort((a, b) => a.Count != b.Count ? b.Count - a.Count : string.Compare(a.Label, b.Label, StringComparison.CurrentCulture));

    static List<Heap> Sum(IReadOnlyList<Held> held, IFacts facts)
    {
        var sum = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var h in held)
            if (h.Count > 0) sum[h.Item] = sum.GetValueOrDefault(h.Item) + h.Count;
        return Sorted(sum, facts);
    }

    static List<Heap> Sorted(Dictionary<string, int> sum, IFacts facts)
    {
        var heaps = sum.Select(p => new Heap(p.Key, facts.ItemName(p.Key), p.Value)).ToList();
        heaps.Sort((a, b) => a.Count != b.Count ? b.Count - a.Count : string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
        return heaps;
    }

    /// <summary>The names, numbered from 1 where several share one.</summary>
    internal static string[] Labels(IEnumerable<string> names)
    {
        var list = names.ToArray();
        var all = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in list) all[name] = all.GetValueOrDefault(name) + 1;
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < list.Length; i++)
        {
            string name = list[i];
            if (all[name] > 1) list[i] = $"{name} {seen[name] = seen.GetValueOrDefault(name) + 1}";
        }
        return list;
    }
}
