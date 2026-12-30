using System.Reflection;
using Meitou.Data.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;

namespace Party;

/// <summary>
/// The window behind the dock's cog, in the Meitou interface: who controls the player's squads, and the character the clanmates see. Meitou drags it by its
/// title and closes it on Escape.
/// </summary>
sealed class SquadSettings
{
    const string Window = "squads";
    const float Width = 380, Pad = 12, Frame = 38, Most = 560;

    static readonly PropertyInfo Height = typeof(MeitouPanelOptions).GetProperty(nameof(MeitouPanelOptions.Height))!;

    readonly ModContext _context;
    readonly PartyModel _model;
    readonly MeitouPanelOptions _options = new("Squad settings", Width, 200);
    readonly Column _rows = new();

    public SquadSettings(ModContext context, PartyModel model)
    {
        (_context, _model) = (context, model);
        // Up to Meitou 0.46 this needed the window's full name (mod:<mod>:<window>); since 0.47 Meitou adds the rest itself.
        context.MeitouUi.AddPanel(Window, _options, Draw);
    }

    public bool Open => _context.Interface.IsWindowOpen(Window);

    public void Toggle()
    {
        if (Open) Close();
        else _context.Interface.OpenWindow(Window);
    }

    public void Close() => _context.Interface.CloseWindow(Window);

    void Draw(MeitouHudContext ctx, IMeitouCanvas ui, UiRect body)
    {
        _model.Read(ctx.Snapshot);
        float s = ui.Scale, most = MathF.Min(Most, ctx.ViewportHeight / s - Frame - 80);
        var area = new UiRect(body.X + Pad * s, body.Y + Pad * s, body.Width - Pad * 2 * s, body.Height - Pad * 2 * s);
        _rows.Draw(ui, area, most, () => DrawSquads(ctx.Snapshot, ui));
        // The options are this mod's own object; the next frame's window is as tall as this one's rows.
        Height.SetValue(_options, MathF.Ceiling(MathF.Min(_rows.Height, most) + Frame + Pad * 2 - 4));
    }

    void DrawSquads(WorldSnapshot snapshot, IMeitouCanvas ui)
    {
        bool any = false;
        foreach (var squad in snapshot.PlayerSquads)
        {
            if (!PartyModel.Mine(snapshot, squad)) continue;

            if (any)
            {
                var line = _rows.Row(ui, 6);
                ui.Rule(line.X, line.Y + line.Height / 2, line.Width, true);
            }
            any = true;
            DrawSquad(snapshot, ui, squad);
        }
        if (!any) _rows.Note(ui, "You control no squad.");
    }

    void DrawSquad(WorldSnapshot snapshot, IMeitouCanvas ui, SquadView squad)
    {
        float s = ui.Scale;
        bool shared = squad.Controllers is null, mine = PartyModel.OnlyMine(snapshot, squad);
        string key = squad.Id.ToString(), share = "share" + key;
        ui.KeyValue(_rows.Row(ui, 20), squad.Name, PartyModel.RuleOf(snapshot, squad), shared ? ui.Tokens.PaperLight : ui.Tokens.GreyedBright, 13);

        var pick = _rows.Row(ui, 24);
        float half = (pick.Width - 4 * s) / 2;
        if (ui.StanceToggle("private-" + key, pick with { Width = half }, "Private", mine, tooltip: "Only you control it.\nIt leaves the world with you.") && !mine)
            _model.Send(squad, Access.Private);
        if (ui.StanceToggle("shared-" + key, pick with { X = pick.X + half + 4 * s, Width = half }, _model.Asking(share) ? "Sure? Click again" : "Shared", shared,
            tooltip: shared ? "The whole clan controls it" : "The whole clan controls it, and it\nstays in the world when you log off.\nClick twice to share.") && !shared)
            _model.Confirm(share, () => _model.Send(squad, Access.Shared));

        foreach (var mate in PartyModel.Clanmates(snapshot)) DrawAllow(ui, squad, mate, shared || squad.Controllers!.Contains(mate.Seat));
        if (squad.OfflineControllers > 0) _rows.Note(ui, $"and {squad.OfflineControllers} more, offline");
        DrawMains(snapshot, ui, squad);
    }

    void DrawAllow(IMeitouCanvas ui, SquadView squad, SeatListing mate, bool may)
    {
        string ask = $"allow{squad.Id}-{mate.Seat}", name = PartyModel.Short(mate.Name, 20);
        var row = _rows.Row(ui, 18, 6);
        bool ticked = ui.Tick(ask, row with { Width = row.Height }, may, may ? $"Take control away from {name}" : $"Let {name} control it. Click twice.");
        ui.KeyValue(Column.After(ui, row, 25), _model.Asking(ask) ? $"Let {name} control it? Click again" : $"{name} may control it{(mate.Away ? " (offline)" : "")}", "");
        if (!ticked) return;

        if (may) _model.Send(squad, Access.Deny, mate.Seat);
        else _model.Confirm(ask, () => _model.Send(squad, Access.Allow, mate.Seat));
    }

    /// <summary>The squad's characters, to choose the one the clanmates see for this player.</summary>
    void DrawMains(WorldSnapshot snapshot, IMeitouCanvas ui, SquadView squad)
    {
        var main = _model.MyMain(snapshot);
        foreach (var id in squad.Members)
        {
            if (_model.Character(id) is not { } member) continue;

            var row = _rows.Row(ui, 20, 6);
            float button = 112 * ui.Scale;
            ui.KeyValue(row with { Width = row.Width - button - 6 * ui.Scale }, member.Name, "");
            if (ui.StanceToggle("main-" + id, row with { X = row.X + row.Width - button, Width = button }, id == main ? "Your main" : "Set as main", id == main,
                tooltip: "The character your clanmates see for you") && id != main) _model.SetMain(id);
        }
    }
}
