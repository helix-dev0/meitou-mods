using Foreman.Core;
using Meitou.Data.Ui;
using Meitou.Simulation;

namespace Foreman.Window;

/// <summary>The base's stations by job type, each with who may be sent to it.</summary>
sealed class StationView(ClientModel model, Board board, Paint paint)
{
    const string List = "stations";
    const float Name = 200, Rule = 164, Skill = 84, Count = 92, There = 8 + Name + Rule + Skill + Count;
    const int ThresholdStep = 5, MostSkill = 100;

    static readonly string[] Numbers = [.. Enumerable.Range(0, MostSkill + 1).Select(n => n.ToString(System.Globalization.CultureInfo.InvariantCulture))];

    sealed class Item(string site)
    {
        public readonly string Site = site, OpenId = "open" + site;
        public readonly string RuleLess = "rl" + site, RuleMore = "rm" + site, SkillLess = "tl" + site, SkillMore = "tm" + site, CountLess = "nl" + site,
            CountMore = "nm" + site;
        public StationRow Row = null!;
        public readonly List<CharacterId> Workers = [];
        public string There = "";
        public Asked<StationSetting> Wanted;
        StationState _state;
        string _item = "";
        int _resumeAt;
        bool _made;
        public Fitted FitName, FitThere;

        public void Update(StationRow row, Board board, Paint paint)
        {
            Row = row;
            bool same = _made && _state == row.State && _item == row.Item && _resumeAt == row.ResumeAt && Workers.Count == row.Workers.Count;
            for (int i = 0; same && i < Workers.Count; i++) same = Workers[i] == row.Workers[i];
            if (same) return;

            (_state, _item, _resumeAt, _made) = (row.State, row.Item, row.ResumeAt, true);
            Workers.Clear();
            for (int i = 0; i < row.Workers.Count; i++) Workers.Add(row.Workers[i]);
            There = row.State switch
            {
                StationState.SwitchedOff => "Switched off",
                StationState.BillsMet => row.Item.Length > 0
                    ? $"{paint.ItemName(row.Item)} waits until {row.ResumeAt} {(row.ResumeAt == 1 ? "is" : "are")} left" : "Crafting bills are met",
                StationState.NothingToDo => row.Category == Category.Farm ? "Growing" : "Nothing to do",
                StationState.NoPower => "No power",
                StationState.Outside => "Outside, and nobody may leave the walls",
                StationState.NoRoom => row.Item.Length > 0 ? $"No room for {paint.ItemName(row.Item)}" : "Storage is full",
                StationState.NoInput => row.Item.Length > 0 ? $"No {paint.ItemName(row.Item)}" : "Nothing to make it from",
                _ => Workers.Count == 0 ? "Nobody is free" : string.Join(", ", Workers.Select(board.NameOf)),
            };
        }
    }

    readonly Dictionary<string, Item> _items = [];
    readonly List<(int Column, Item? Item)> _lines = [];
    ClanView? _clan;

    void Read()
    {
        if (ReferenceEquals(_clan, model.Clan)) return;

        _clan = model.Clan;
        _lines.Clear();
        var stations = _clan.Stations;
        for (int c = 0; c < Priority.Columns; c++)
        {
            bool headed = false;
            for (int i = 0; i < stations.Count; i++)
            {
                var row = stations[i];
                if ((int)row.Category != c) continue;

                if (!headed) _lines.Add((c, null));
                headed = true;
                if (!_items.TryGetValue(row.Site, out var item)) _items[row.Site] = item = new Item(row.Site);
                item.Update(row, board, paint);
                _lines.Add((c, item));
            }
        }
    }

    public void Draw(UiRect area)
    {
        Read();
        float s = paint.S, x = area.X + 4 * s;
        paint.Text("Station", x + 4 * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Who goes", x + (4 + Name) * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Skill", x + (4 + Name + Rule) * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Workers", x + (4 + Name + Rule + Skill) * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("There now", x + There * s, area.Y, 20 * s, paint.Head, 11);

        var list = new UiRect(area.X, area.Y + 22 * s, area.Width, area.Height - 22 * s);
        float height = (8 + Math.Max(1, _lines.Count) * Paint.Row) * s;
        float y = paint.BeginList(List, list, height);
        try
        {
            if (_lines.Count == 0)
                paint.Text("No stations yet. They show here once a squad is ticked and the base has benches, farms or mines.", x + 4 * s, y, 26 * s, paint.Dim);
            for (int i = 0; i < _lines.Count; i++, y += Paint.Row * s)
            {
                if (!Paint.Visible(list, y, Paint.Row * s)) continue;
                var (column, item) = _lines[i];
                if (item is null)
                {
                    paint.Text(Words.Columns[column], x + 4 * s, y, 26 * s, paint.Head, 13);
                    paint.Ui.Rule(x, y + 24 * s, list.Width - 18 * s, true);
                }
                else Station(item, x, y, list);
            }
        }
        finally { paint.EndList(List, list, height); }
    }

    void Station(Item item, float x, float y, UiRect list)
    {
        float s = paint.S;
        var row = item.Row;
        var setting = row.Setting;
        bool closed = setting.Rule == StationRule.Off;
        var asked = item.Wanted.From(setting);
        // Closing keeps the skill number and the number of workers for when it opens again.
        if (paint.Ui.Tick(item.OpenId, paint.At(x, y, 12, 5, 16, 16), !closed, closed ? "Tick to open it: the best skill goes." : "Untick to close it: nobody is sent here."))
            Set(item, asked with { Rule = asked.Rule == StationRule.Off ? StationRule.Best : StationRule.Off });
        paint.Text(paint.Fit(ref item.FitName, row.Name, (Name - 40) * s), x + 34 * s, y, 26 * s, closed ? paint.Dim : paint.Main);
        if (closed)
        {
            paint.Text("Closed", x + (4 + Name) * s, y, 26 * s, paint.Dim, 11);
            return;
        }

        // The arrows end at the first and last rule: closing is the tick's job.
        int last = Words.Rules.Length - 1, rule = Math.Clamp((int)setting.Rule, 0, last);
        int step = paint.Stepper(item.RuleLess, item.RuleMore, paint.At(x, y, Name, 3, Rule - 10, 20), Words.Rules[rule],
            row.State == StationState.Outside ? "Outside, and nobody may leave the walls. Tick someone's Out box on the People page." : Words.RuleTips[rule],
            rule > 0, rule < last);
        if (step != 0 && asked.Rule != StationRule.Off) Set(item, asked with { Rule = (StationRule)Math.Clamp((int)asked.Rule + step, 0, last) });

        if (setting.Rule is StationRule.AtLeast or StationRule.Below)
        {
            step = paint.Stepper(item.SkillLess, item.SkillMore, paint.At(x, y, Name + Rule, 3, Skill - 10, 20),
                Numbers[Math.Clamp(setting.Threshold, 0, MostSkill)], "The skill number the rule goes by",
                setting.Threshold > 0, setting.Threshold < MostSkill);
            if (step != 0) Set(item, asked with { Threshold = Math.Clamp(asked.Threshold + step * ThresholdStep, 0, MostSkill) });
        }

        // 0 is as many as the station holds.
        int most = Math.Clamp(row.Seats, 1, StationSetting.MostWorkers), count = Math.Min(setting.Workers, most);
        step = paint.Stepper(item.CountLess, item.CountMore, paint.At(x, y, Name + Rule + Skill, 3, Count - 10, 20),
            count == 0 ? "All" : Numbers[count], "How many may work here at once. All: as many as it holds.", count > 0, count < most);
        if (step != 0) Set(item, asked with { Workers = Math.Clamp(Math.Min(asked.Workers, most) + step, 0, most) });

        var there = new UiRect(x + There * s, y, list.X + list.Width - 18 * s - x - There * s, 26 * s);
        paint.Text(paint.Fit(ref item.FitThere, item.There, there.Width, 11), there.X, y, there.Height, row.State == StationState.Open && item.Workers.Count > 0 ? paint.Bright : paint.Dim, 11);
        paint.Tip(there, item.There);
    }

    void Set(Item item, StationSetting setting)
    {
        item.Wanted.Ask(setting);
        model.Send(new SetStation(item.Site, setting) { Tick = model.Tick });
    }
}
