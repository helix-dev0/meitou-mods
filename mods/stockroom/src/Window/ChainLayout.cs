namespace Stockroom.Window;

/// <summary>
/// Where each card of the chain stands: one column right of its furthest supplier, a chain along one row, and the unconnected ones in the gaps no
/// line crosses. Loops among the recipes are cut for the columns only.
/// </summary>
static class ChainLayout
{
    /// <summary>Unconnected cards fill up to this many columns.</summary>
    const int Spread = 4;

    public static ((int Column, int Row)[] At, int Columns, int Rows) Of(int count, IReadOnlyList<Edge> edges)
    {
        var at = new (int Column, int Row)[count];
        var into = new List<int>[count];
        var outOf = new List<int>[count];
        for (int i = 0; i < count; i++) (into[i], outOf[i]) = ([], []);
        foreach (var edge in edges)
        {
            into[edge.To].Add(edge.From);
            outOf[edge.From].Add(edge.To);
        }

        // Suppliers without the lines that close a loop, then columns as the longest way from a source.
        var suppliers = new List<int>[count];
        var state = new byte[count];
        var column = new int[count];
        void Visit(int node)
        {
            state[node] = 1;
            suppliers[node] = [];
            foreach (int from in into[node])
            {
                if (state[from] == 0) Visit(from);
                if (state[from] != 2) continue;
                suppliers[node].Add(from);
                column[node] = Math.Max(column[node], column[from] + 1);
            }
            state[node] = 2;
        }
        for (int i = 0; i < count; i++)
            if (state[i] == 0) Visit(i);

        // Connected parts, the longest chain first.
        var part = new int[count];
        Array.Fill(part, -1);
        var parts = new List<List<int>>();
        var open = new Stack<int>();
        for (int i = 0; i < count; i++)
        {
            if (part[i] >= 0 || into[i].Count + outOf[i].Count == 0) continue;
            var members = new List<int>();
            part[i] = parts.Count;
            open.Push(i);
            while (open.Count > 0)
            {
                int node = open.Pop();
                members.Add(node);
                foreach (int other in into[node].Concat(outOf[node]))
                    if (part[other] < 0)
                    {
                        part[other] = parts.Count;
                        open.Push(other);
                    }
            }
            members.Sort((a, b) => column[a] != column[b] ? column[b] - column[a] : a - b);
            parts.Add(members);
        }
        parts.Sort((a, b) => column[a[0]] != column[b[0]] ? column[b[0]] - column[a[0]] : a.Count != b.Count ? b.Count - a.Count : a.Min() - b.Min());

        var taken = new HashSet<(int, int)>();
        var placed = new bool[count];
        int next = 0;
        void Place(int node)
        {
            if (placed[node]) return;
            placed[node] = true;
            int first = -1;
            suppliers[node].Sort((a, b) => column[a] != column[b] ? column[b] - column[a] : a - b);
            foreach (int from in suppliers[node])
            {
                Place(from);
                if (first < 0) first = from;
            }
            int row = first < 0 ? next : at[first].Row;
            while (taken.Contains((column[node], row))) row++;
            taken.Add((column[node], row));
            at[node] = (column[node], row);
            next = Math.Max(next, row + 1);
        }
        int columns = 0;
        foreach (var members in parts)
            foreach (int node in members)
                Place(node);
        for (int i = 0; i < count; i++)
            if (placed[i]) columns = Math.Max(columns, at[i].Column + 1);

        // Cells a line runs through are not free.
        foreach (var edge in edges)
            for (int c = at[edge.From].Column + 1; c < at[edge.To].Column; c++)
                taken.Add((c, at[edge.From].Row));

        var lone = new List<int>();
        for (int i = 0; i < count; i++)
            if (!placed[i]) lone.Add(i);
        if (lone.Count > 0) columns = Math.Max(columns, Math.Min(Spread, Math.Max(columns, lone.Count)));
        int cell = 0;
        foreach (int node in lone)
        {
            while (taken.Contains((cell % columns, cell / columns))) cell++;
            at[node] = (cell % columns, cell / columns);
            taken.Add((at[node].Column, at[node].Row));
        }

        int rows = 0;
        for (int i = 0; i < count; i++) rows = Math.Max(rows, at[i].Row + 1);
        return (at, columns, rows);
    }
}
