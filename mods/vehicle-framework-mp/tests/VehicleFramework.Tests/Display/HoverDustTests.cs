using System.Numerics;
using VehicleFramework.Display;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Display;

public class HoverDustTests
{
    [Theory]
    [InlineData(true, true, 100f, true)]
    [InlineData(true, true, -30f, true)]
    [InlineData(true, true, 10f, false)]
    [InlineData(true, false, 100f, false)]
    [InlineData(false, true, 100f, false)]
    public void AHoveringOneRaisesDustUnderWayWithItsEngineOn(bool hovers, bool engineOn, float speed, bool dust)
    {
        var definition = hovers ? TestVehicles.SpeederDefinition : TestVehicles.SpeederDefinition with { Hover = null };
        var v = new VehicleSnapshot(new VehicleId(1), definition, Vector3.Zero, Quaternion.Identity, [], [])
        {
            EngineOn = engineOn,
            Speed = speed,
        };

        Assert.Equal(dust, VehicleDrawing.Blows(v));
    }
}
