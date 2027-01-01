using System.Text;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Construction;

namespace Plumbline;

/// <summary>The console's list of every buildable piece with how Glizzmo stands it, to pick out the doubtful ones.</summary>
static class Classes
{
    public static string List(IReadOnlyList<string> arguments)
    {
        string? wanted = arguments.Count > 0 ? string.Join(' ', arguments) : null;
        var data = Mod.Context.Data;
        var buildable = data.OfType(FcsRecordType.Research).SelectMany(r => r.GetReferences("enable buildings"))
            .Select(r => r.TargetStringId).ToHashSet(StringComparer.Ordinal);
        if (Pieces.Build?.Services is null) return "open build mode once first: the pieces are measured from their meshes";
        var text = new StringBuilder("stance, height x width (meshes), walkable, max slope, category, name");
        int count = 0;
        foreach (var b in BuildingBuildData.LoadAll(data).Where(b => buildable.Contains(b.Id) && !b.LinksTogether)
            .OrderBy(b => Pieces.StanceOf(b)).ThenBy(b => b.Name, StringComparer.Ordinal))
        {
            if (wanted is not null && !b.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase)) continue;

            string stance = Pieces.StanceOf(b) switch
            {
                Stance.Level => "level",
                Stance.Own => "game's own rule",
                _ => "flush",
            };
            var size = Pieces.Build.BoundsSizeOf(b) * b.Scale;
            string walk = b.PathMode == 3 ? "walkable" : "-";
            text.Append('\n').Append($"{stance}, {size.Y:0} x {MathF.Max(size.X, size.Z):0}, {walk}, {b.MaxSlope:0}, {b.Category}, {b.Name}");
            count++;
        }
        string list = text.Append($"\n{count} pieces").ToString();
        Mod.Context.Log(list);
        return list;
    }
}
