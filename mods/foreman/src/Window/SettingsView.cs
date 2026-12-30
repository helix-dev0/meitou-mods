using Foreman.Core;
using Meitou.Data.Ui;

namespace Foreman.Window;

/// <summary>Behind the cog: the switches for the whole base, and letting everyone go.</summary>
sealed class SettingsView(ClientModel model, Paint paint)
{
    static readonly (BaseSettings Flag, string Id, string Name, string Says)[] Switches =
    [
        (BaseSettings.HarvestCrews, "set-harvest", "Harvest crews", "When a farm is ripe, others help with the harvest if there is enough of it."),
        (BaseSettings.TopUp, "set-topup", "Top up machines", "Empty machines get what they need carried from storage."),
        (BaseSettings.Backups, "set-backups", "Backup stations", "People get further stations, for when theirs has nothing to do."),
        (BaseSettings.KeepUpGear, "set-gear", "Keep outfits up", "Workers fetch better gear by themselves. Off: only the Equip buttons and Optimize."),
        (BaseSettings.MeltScrap, "set-melt", "Melt poor gear", "Clean up: poor weapons and metal armour are melted, poor clothing and leather burn with the body."),
    ];

    bool _asking;
    Asked<BaseSettings> _wanted;

    public void Close() => _asking = false;

    public void Draw(UiRect area)
    {
        var ui = paint.Ui;
        float s = paint.S, x = area.X + 4 * s, y = area.Y;
        var now = model.Clan.Settings;
        paint.Text("For your whole clan's base", x + 4 * s, y, 24 * s, paint.Head, 13);
        y += 32 * s;
        for (int i = 0; i < Switches.Length; i++, y += 34 * s)
        {
            var (flag, id, name, says) = Switches[i];
            bool on = (now & flag) != 0;
            if (ui.StanceToggle(id, paint.At(x, y, 0, 0, 180, 28), name, on, tooltip: says))
            {
                var next = _wanted.From(now) ^ flag;
                _wanted.Ask(next);
                model.Send(new SetSettings(next) { Tick = model.Tick });
            }
            paint.Text(says, x + 196 * s, y, 28 * s, on ? paint.Main : paint.Dim);
        }

        y += 16 * s;
        ui.Rule(x, y, area.Width - 8 * s, true);
        y += 16 * s;
        paint.Text("Release everyone unticks every squad you control. Each person gets back the job list they had before.", x + 4 * s, y, 22 * s, paint.Main);
        paint.Text("Do this before you remove the mod. Outfits and grid numbers are kept.", x + 4 * s, y + 22 * s, 22 * s, paint.Dim);
        y += 54 * s;
        if (!_asking)
        {
            if (ui.Button("release", paint.At(x, y, 0, 0, 180, 28), "Release everyone")) _asking = true;
            return;
        }

        if (ui.Button("release-yes", paint.At(x, y, 0, 0, 180, 28), "Yes, release them", danger: true))
        {
            model.Send(new ReleaseEveryone { Tick = model.Tick });
            _asking = false;
        }
        if (ui.Button("release-no", paint.At(x, y, 188, 0, 140, 28), "Keep them")) _asking = false;
    }
}
