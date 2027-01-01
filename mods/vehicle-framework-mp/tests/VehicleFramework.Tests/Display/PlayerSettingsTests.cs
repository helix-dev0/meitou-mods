using System.Reflection;
using Meitou.Modding;
using VehicleFramework.Display;

namespace VehicleFramework.Tests.Display;

/// <summary>
/// The settings as the engine makes rows of them and loads what was saved (<see cref="PlayerSettings"/>).
/// </summary>
public class PlayerSettingsTests
{
    /// <summary>
    /// A saved 0.4 days was snapped to 0, which gives a stolen vehicle to its thief at once.
    /// </summary>
    [Fact]
    public void DaysBelowOneSurviveTheSettingsBeingLoaded()
    {
        var settings = new PlayerSettings();
        var group = (ModSettingsGroup)Activator.CreateInstance(typeof(ModSettingsGroup), BindingFlags.Instance | BindingFlags.NonPublic, null,
            ["VehicleFrameworkMP", "VehicleFramework", settings], null)!;

        group.Settings.Single(s => s.Key == nameof(PlayerSettings.TitleDays)).Set(0.4);

        Assert.Equal(0.4f, settings.TitleDays);
    }
}
