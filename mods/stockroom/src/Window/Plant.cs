using Stockroom.Core;

namespace Stockroom.Window;

/// <summary>Green, amber, grey.</summary>
enum Tone { Working, Waiting, Idle }

/// <summary>What one of the product takes, and how much was used a day.</summary>
readonly record struct Take(string Item, string Name, float PerUnit, float Used);

readonly record struct Output(string Item, string Name, float PerDay);

/// <summary>A card of the chain: the machines of one building and product.</summary>
sealed class Node
{
    public required string Key, Building, Title, Item, Name;
    public int Count;
    public float Now, Most;
    /// <summary>What its suppliers could feed it at their most; -1 when it takes nothing that counts.</summary>
    public float Can = -1;
    /// <summary>The longest span an average here covers, in game hours.</summary>
    public float Hours;
    public bool Measuring;
    /// <summary>A farm of it has no whole crop measured yet: the card says why it is held back all the same.</summary>
    public bool AwaitsCrop;
    public string Why = "";
    public Tone Tone;
    public List<Take> Takes = [];
    /// <summary>A bench's finished things a day, the current one among them.</summary>
    public List<Output> Finished = [];
    public List<Maker> Members = [];
    public int Column, Row;
}

/// <summary>A line of the chain. <paramref name="Moving"/>: something goes along it.</summary>
readonly record struct Edge(int From, int To, bool Moving);

/// <summary>A row of the Rates table.</summary>
sealed class Flow
{
    public required string Item, Name;
    public float Made, Used, Most;
    public float Can = -1;
    public float Net => Made - Used;
    public bool Measuring;
    /// <summary>A farm that makes it has no whole crop measured: what the others make is not the total.</summary>
    public bool AwaitsCrop;
    /// <summary>The first card that makes it, -1 when nothing here does.</summary>
    public int Node = -1;
    public string Why = "";
}

/// <summary>What an outpost makes and uses, worked out once per view.</summary>
sealed class Plant
{
    public Node[] Nodes = [];
    public Edge[] Edges = [];
    public Flow[] Flows = [];
    public int Columns, Rows;

    public static Plant Of(Outpost outpost, IFacts facts)
    {
        var plant = new Plant();
        var byKey = new Dictionary<(string, string), int>();
        var members = new List<(string Building, string Item, List<Maker> Makers)>();
        foreach (var maker in outpost.Makers)
        {
            // A research bench and the like: it holds things, and makes and takes nothing.
            if (maker.Makes.Length == 0 && maker.Inputs.Count == 0 && maker.Finished.Count == 0) continue;

            var key = (maker.Building, maker.Makes);
            if (!byKey.TryGetValue(key, out int at))
            {
                byKey[key] = at = members.Count;
                members.Add((maker.Building, maker.Makes, []));
            }
            members[at].Makers.Add(maker);
        }

        var nodes = plant.Nodes = new Node[members.Count];
        for (int i = 0; i < nodes.Length; i++) nodes[i] = Join(members[i].Building, members[i].Item, members[i].Makers, facts);

        var makers = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (int i = 0; i < nodes.Length; i++)
            if (nodes[i].Item.Length > 0)
            {
                if (!makers.TryGetValue(nodes[i].Item, out var list)) makers[nodes[i].Item] = list = [];
                list.Add(i);
            }

        var edges = new List<Edge>();
        for (int to = 0; to < nodes.Length; to++)
            foreach (var take in nodes[to].Takes)
            {
                if (take.PerUnit <= 0 && take.Used <= 0 || facts.IsWater(take.Item) || !makers.TryGetValue(take.Item, out var from)) continue;
                foreach (int f in from)
                    if (f != to) edges.Add(new Edge(f, to, take.Used > .001f));
            }
        plant.Edges = [.. edges];

        // What the suppliers could feed each one at their most; a loop counts as fed.
        var cap = new float[nodes.Length];
        var state = new byte[nodes.Length];
        float Cap(int i)
        {
            if (state[i] == 2) return cap[i];
            if (state[i] == 1) return nodes[i].Most;
            state[i] = 1;
            float can = float.MaxValue;
            foreach (var take in nodes[i].Takes)
            {
                if (take.PerUnit <= 0 || facts.IsWater(take.Item)) continue;
                float supply = 0;
                if (makers.TryGetValue(take.Item, out var from))
                    foreach (int f in from) supply += Cap(f);
                can = MathF.Min(can, supply / take.PerUnit);
            }
            if (can != float.MaxValue && nodes[i].Item.Length > 0) nodes[i].Can = can;
            cap[i] = MathF.Min(nodes[i].Most, can);
            state[i] = 2;
            return cap[i];
        }
        for (int i = 0; i < nodes.Length; i++) Cap(i);

        var places = ChainLayout.Of(nodes.Length, plant.Edges);
        plant.Columns = places.Columns;
        plant.Rows = places.Rows;
        for (int i = 0; i < nodes.Length; i++) (nodes[i].Column, nodes[i].Row) = places.At[i];

        plant.Flows = FlowsOf(plant, facts);
        return plant;
    }

    static Node Join(string building, string item, List<Maker> makers, IFacts facts)
    {
        string name = facts.BuildingName(building);
        var node = new Node
        {
            Key = building + "|" + item,
            Building = building,
            Item = item,
            Name = item.Length > 0 ? facts.ItemName(item) : "",
            Title = makers.Count > 1 ? $"{name} x{makers.Count}" : name,
            Count = makers.Count,
            Members = makers,
        };

        var takes = new Dictionary<string, (float PerUnit, float Used)>(StringComparer.Ordinal);
        var finished = new Dictionary<string, float>(StringComparer.Ordinal);
        bool working = false, measured = false;
        foreach (var maker in makers)
        {
            node.Most += maker.MostPerDay;
            node.Hours = MathF.Max(node.Hours, maker.Hours);
            working |= maker.Working;
            // A farm has a rate once it has a whole crop behind it, however short.
            bool counts = maker.ByCrop ? maker.Hours > 0 : maker.Hours >= 1;
            measured |= counts;
            node.AwaitsCrop |= maker.ByCrop && !counts;
            if (counts) node.Now += Current(maker);
            foreach (var input in maker.Inputs)
            {
                var (per, used) = takes.GetValueOrDefault(input.Item);
                // A farm's water is measured by the hour, whether its crops are or not.
                takes[input.Item] = (MathF.Max(per, input.PerUnit), used + (counts || maker.ByCrop ? input.UsedPerDay : 0));
            }
            if (counts)
                foreach (var (made, perDay) in maker.Finished) finished[made] = finished.GetValueOrDefault(made) + perDay;
        }
        // A card with one farm still to be measured has no total: the others' share would pass for all of it.
        node.Measuring = !measured || node.AwaitsCrop;
        if (node.AwaitsCrop) node.Now = 0;
        node.Takes = [.. takes.Select(t => new Take(t.Key, facts.ItemName(t.Key), t.Value.PerUnit, t.Value.Used))];
        node.Takes.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
        node.Finished = [.. finished.Select(f => new Output(f.Key, facts.ItemName(f.Key), f.Value))];
        node.Finished.Sort((a, b) => a.PerDay != b.PerDay ? b.PerDay.CompareTo(a.PerDay) : string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));

        node.Why = node.Measuring && !node.AwaitsCrop ? Words.Measuring : Why(makers, node.Now, facts);
        // A furnace with nothing put in to burn has no most and nothing wrong with it.
        if (!node.Measuring && !working && node.Most <= 0 && node.Why == Words.Running) node.Why = Words.Idle;
        node.Tone = working ? Tone.Working : ToneOf(makers);
        return node;
    }

    /// <summary>What a machine makes of its product a day; a bench counts only the thing it is on.</summary>
    static float Current(Maker maker)
    {
        if (maker.Finished.Count == 0) return maker.PerDay;
        float of = 0;
        foreach (var (item, perDay) in maker.Finished)
            if (item == maker.Makes) of += perDay;
        return of;
    }

    /// <summary>One thing that holds these machines back.</summary>
    static string Why(List<Maker> makers, float now, IFacts facts)
    {
        int of = 0, staffed = 0, unmanned = 0;
        // Miners or workers: by the first of them that has work spots to fill.
        bool mine = facts.IsMine((makers.Find(m => m.MostPerDay > 0) ?? makers[0]).Building);
        Maker? held = null;
        foreach (var maker in makers)
        {
            // What has no most of its own (a furnace that burns what is put in) is no work spot to fill.
            if (maker.MostPerDay > 0)
            {
                of++;
                if (maker.Workers > 0) staffed++;
                if (maker.Holdup == Holdup.Nobody) unmanned++;
            }
            if (maker.Holdup != Holdup.None && (held is null || maker.Holdup < held.Holdup)) held = maker;
        }
        if (of > 1 && unmanned > 0 && staffed > 0) return Words.Staffed(staffed, of, mine);
        if (held is null) return Words.Why(Holdup.None, "", false, mine);
        string lacks = held.Holdup == Holdup.Lacks && held.Lacks.Length > 0 ? facts.ItemName(held.Lacks) : "";
        return Words.Why(held.Holdup, lacks, now > .05f, mine);
    }

    /// <summary>Amber is waiting for something, grey is idle. A full well or other machine that runs by itself just rests.</summary>
    static Tone ToneOf(List<Maker> makers)
    {
        foreach (var m in makers)
            if (m.Holdup is Holdup.Broken or Holdup.NoPower or Holdup.Lacks or Holdup.Ripe || m.Holdup == Holdup.Full && m.Spots > 0)
                return Tone.Waiting;
        return Tone.Idle;
    }

    static Flow[] FlowsOf(Plant plant, IFacts facts)
    {
        var flows = new Dictionary<string, Flow>(StringComparer.Ordinal);
        Flow Get(string item)
        {
            if (!flows.TryGetValue(item, out var flow)) flows[item] = flow = new Flow { Item = item, Name = facts.ItemName(item) };
            return flow;
        }

        var making = new Dictionary<string, List<Maker>>(StringComparer.Ordinal);
        for (int i = 0; i < plant.Nodes.Length; i++)
        {
            var node = plant.Nodes[i];
            foreach (var take in node.Takes) Get(take.Item).Used += take.Used;
            // A bench's other finished things were made here too.
            foreach (var output in node.Finished)
                if (output.Item != node.Item)
                {
                    var other = Get(output.Item);
                    other.Made += output.PerDay;
                    if (other.Node < 0) other.Node = i;
                }
            if (node.Item.Length == 0) continue;

            var flow = Get(node.Item);
            flow.Made += node.Now;
            flow.Most += node.Most;
            if (node.Can >= 0) flow.Can = MathF.Max(flow.Can, 0) + node.Can;
            if (!making.TryGetValue(node.Item, out var list))
            {
                making[node.Item] = list = [];
                (flow.Node, flow.Measuring, flow.Why) = (i, node.Measuring, node.Why);
            }
            else
            {
                flow.Measuring &= node.Measuring;
                // The card of the row is one with a most of its own, not a furnace that happens to give the same.
                if (plant.Nodes[flow.Node].Most <= 0 && node.Most > 0) flow.Node = i;
            }
            flow.AwaitsCrop |= node.AwaitsCrop;
            list.AddRange(node.Members);
        }

        foreach (var (item, list) in making)
        {
            var flow = flows[item];
            // One farm without a whole crop leaves the item's total, and so its net, unknown.
            if (flow.AwaitsCrop) (flow.Measuring, flow.Made) = (true, 0);
            // Several kinds of building make it: the words cover them all.
            if (list.Count > plant.Nodes[flow.Node].Count)
                flow.Why = flow.Measuring && !flow.AwaitsCrop ? Words.Measuring : Why(list, flow.Made, facts);
        }

        var all = flows.Values.ToArray();
        foreach (var flow in all)
            if (flow.Node < 0) flow.Why = "Not made here";
        Array.Sort(all, (a, b) =>
        {
            int by = (b.Made + b.Used).CompareTo(a.Made + a.Used);
            return by != 0 ? by : string.Compare(a.Name, b.Name, StringComparison.CurrentCulture);
        });
        return all;
    }
}
