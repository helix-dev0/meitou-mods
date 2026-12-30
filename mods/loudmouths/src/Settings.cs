using Meitou.Modding;

namespace Loudmouths;

/// <summary>
/// Each player's own settings (Settings > Mods).
/// </summary>
public sealed class Settings
{
    [Setting("Voices", Hint = "Enemies say their lines out loud.")]
    public bool Enabled { get; set; } = true;

    [Setting("Volume (%)", Hint = "On top of the game's own effects volume.", Min = 0, Max = 200, Step = 10)]
    public int Volume { get; set; } = 100;
}
