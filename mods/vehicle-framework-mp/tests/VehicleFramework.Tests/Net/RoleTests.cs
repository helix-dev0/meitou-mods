using Meitou.Simulation;
using VehicleFramework.Tests.Simulation;
using VehicleFramework.Vehicles;

namespace VehicleFramework.Tests.Net;

/// <summary>
/// What a world tells the display about where its vehicles come from (<see cref="VehicleRole"/>).
/// </summary>
public class RoleTests
{
    static VehicleViews Published(SimWorld sim) => Assert.IsType<VehicleViews>(sim.Vehicles.Publish(sim.World));

    [Fact]
    public void ASinglePlayersWorldPublishesLocal()
    {
        using var sim = new SimWorld();
        Assert.Equal(VehicleRole.Local, Published(sim).Role);
        sim.Spawn(TestVehicles.Cart);
        sim.Run(1);
        Assert.Equal(VehicleRole.Local, Published(sim).Role);
    }

    [Fact]
    public void AServersWorldPublishesItsRoleWithAndWithoutVehicles()
    {
        using var sim = new SimWorld(server: new ServerScaling());
        var empty = Published(sim);
        Assert.Equal(VehicleRole.Server, empty.Role);
        Assert.Empty(empty.All);
        sim.Spawn(TestVehicles.Cart);
        sim.Run(1);
        var views = Published(sim);
        Assert.Equal(VehicleRole.Server, views.Role);
        Assert.Single(views.All);
    }
}
