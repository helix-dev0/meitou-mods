using System.Globalization;
using Meitou.Modding;
using Meitou.Simulation;

namespace Foreman.Core;

/// <summary>`foreman ...` in the console: everything the window can do, for tests and for looking at what the server sent.</summary>
sealed class ForemanConsole(ClientModel model, Func<bool> window)
{
    public const string Usage = "foreman [tick|untick <squad> | exclude|include <people> | set <people> <column> <0-4> | outfits | outfit <name> [<slot>=<item id or focus>]... | change-outfit <id> <name> [<slot>=...]... "
        + "| drop-outfit <id> | wear <people> <id|squad> | squad-wear <squad> <id> | equip <people> | station <site> <rule> [skill] [workers] | store <site> on|off "
        + "| walls <people> in|out | settings <number> | release | auto work|gear on|off | undo work|gear | window]   people: character numbers with commas, or all";

    public string Run(ConsoleCommandContext x)
    {
        model.Read(x.Snapshot);
        string[] a = [.. x.Arguments];
        if (a.Length == 0) return List();
        if (a[0] == "window") return window() ? "done" : "the window needs the Meitou interface";

        int N(int k) => int.Parse(a[k], CultureInfo.InvariantCulture);
        ForemanCommand? command = a[0] switch
        {
            "tick" or "untick" => new ManageSquad(N(1), a[0] == "tick") { Tick = model.Tick },
            "exclude" or "include" => new ExcludePeople(People(a[1]), a[0] == "exclude") { Tick = model.Tick },
            "set" => new SetPriority(People(a[1]), Enum.Parse<Category>(a[2], ignoreCase: true), (byte)N(3)) { Tick = model.Tick },
            "outfit" => new SaveOutfit(new Outfit(0, a[1], [.. Enum.GetValues<GearSlot>().Select(s => Rule(s, a))])) { Tick = model.Tick },
            "change-outfit" => new SaveOutfit(new Outfit(N(1), a[2], [.. Enum.GetValues<GearSlot>().Select(s => Rule(s, a[1..]))])) { Tick = model.Tick },
            "drop-outfit" => new DeleteOutfit(N(1)) { Tick = model.Tick },
            "wear" => new PersonOutfit(People(a[1]), a[2] == "squad" ? Outfit.AsSquad : N(2)) { Tick = model.Tick },
            "squad-wear" => new SquadOutfit(N(1), N(2)) { Tick = model.Tick },
            "equip" => new EquipNow(People(a[1])) { Tick = model.Tick },
            "station" => new SetStation(a[1], new(Enum.Parse<StationRule>(a[2], ignoreCase: true), a.Length > 3 ? N(3) : 0, a.Length > 4 ? N(4) : 0)) { Tick = model.Tick },
            "store" => new UseStore(a[1], a[2] == "on") { Tick = model.Tick },
            "settings" => new SetSettings((BaseSettings)N(1)) { Tick = model.Tick },
            "release" => new ReleaseEveryone { Tick = model.Tick },
            "walls" when a.Length > 2 && a[2] is "in" or "out" => new SetWalls(People(a[1]), a[2] == "out") { Tick = model.Tick },
            "auto" when a.Length > 2 && a[1] == "work" && a[2] is "on" or "off" => new AutoWork(a[2] == "on") { Tick = model.Tick },
            "auto" when a.Length > 2 && a[1] == "gear" && a[2] is "on" or "off" => new AutoGear(a[2] == "on") { Tick = model.Tick },
            "undo" when a.Length > 1 && a[1] == "work" => new UndoWork { Tick = model.Tick },
            "undo" when a.Length > 1 && a[1] == "gear" => new UndoGear { Tick = model.Tick },
            _ => null,
        };
        if (a[0] == "outfits") return string.Join("\n", model.Clan.Outfits.Select(o => $"{o.Id} {o.Name}{(o.Kind == AutoKind.None ? "" : $" ({o.Kind})")}: {string.Join(", ", Enum.GetValues<GearSlot>().Select(s => $"{s} {o[s].Mode} {o[s].Focus} {o[s].Item}"))}"));
        if (command is null) return Usage;

        model.Send(command);
        return "sent";
    }

    CharacterId[] People(string text) => text == "all" ? [.. model.Clan.People.Select(p => p.Id)]
        : [.. text.Split(',').Select(t => int.Parse(t, CultureInfo.InvariantCulture)).SelectMany(slot => model.Squads.SelectMany(s => s.Members).Concat(model.Clan.People.Select(p => p.Id)).Where(id => id.Slot == slot).Take(1))];

    static SlotRule Rule(GearSlot slot, string[] a)
    {
        string? text = a.Skip(2).FirstOrDefault(t => t.StartsWith($"{slot}=", StringComparison.OrdinalIgnoreCase))?[(slot.ToString().Length + 1)..];
        return text is null ? SlotRule.Leave : Enum.TryParse<Focus>(text, true, out var focus) ? new(SlotMode.Best, focus, "") : new(SlotMode.Item, Focus.Protection, text);
    }

    string List()
    {
        var lines = new List<string> { $"connected {model.Connected}, settings {model.Clan.Settings}, outfits {model.Clan.Outfits.Count}, stations {model.Clan.Stations.Count}, stores {model.Clan.Stores.Count}" };
        foreach (var squad in model.Squads)
        {
            var row = model.Row(squad.Id);
            lines.Add($"squad {squad.Id} {squad.Name}: {(row is null ? "not ticked" : $"ticked {row.Managed}, autonomous {row.Autonomous}, outfit {row.Outfit}, auto {row.Auto}")}");
        }
        lines.Add("columns " + string.Join(' ', Enum.GetNames<Category>()));
        foreach (var p in model.Clan.People)
            lines.Add($"c:{p.Id.Slot} {model.Character(p.Id)?.Name} squad {p.Squad} [{string.Join(' ', p.Priorities)}] {p.Flags} outfit {p.Outfit} {p.Gear}{Kept(p.Kept)}{(p.Turret.Length > 0 ? $" turret {p.Turret}" : "")}");
        static string Kept(int bits) => bits == 0 ? "" : " kept " + string.Join(',', Enum.GetValues<Category>().Where(c => (bits & 1 << (int)c) != 0));
        foreach (var s in model.Clan.Stations) lines.Add($"{s.Site} {s.Name} {s.Category} {s.Setting.Rule} {s.State} {s.Workers.Count}/{s.Seats}: {string.Join(' ', s.Workers.Select(w => $"c:{w.Slot}"))}");
        foreach (var s in model.Clan.Stores) lines.Add($"{s.Site} {s.Name} used {s.Used}");
        return string.Join('\n', lines);
    }
}
