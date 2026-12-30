using System.Text;
using Meitou.Modding;

namespace BountyBoard;

/// <summary>The dev console's view of the board: the same lines and the same edits as the window.</summary>
static class BountyConsole
{
    public static string Run(ModContext context, Board board, ConsoleCommandContext command)
    {
        var rows = board.Rows(command.Snapshot);
        var args = command.Arguments;
        if (args.Count >= 2 && args[0] is "pin" or "unpin" or "remove")
        {
            // A key may hold spaces (some record ids do).
            string what = string.Join(' ', args.Skip(1));
            string key = int.TryParse(what, out int n) && n >= 1 && n <= rows.Count ? rows[n - 1].Line.Key : what;
            var change = args[0] switch { "pin" => BountyChange.PinOn, "unpin" => BountyChange.PinOff, _ => BountyChange.Remove };
            command.Enqueue(new BountyEditCommand(key, change) { Tick = context.Tick });
            return $"sent {change} {key}";
        }

        var text = new StringBuilder($"{rows.Count} bounties");
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            text.Append($"\n{i + 1}. {r.Target.Name} [{r.Line.Key}] | {r.Reward} | {r.Payers} | {r.Where} | {r.Status} | pin {(r.Line.Pin ? "on" : "off")}");
            if (r.At is { } at) text.Append($" at {at.X:0},{at.Y:0}");
            if (r.HandIn is { } handIn) text.Append(" | hand-in: ").Append(handIn);
        }
        return text.ToString();
    }
}
