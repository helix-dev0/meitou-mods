using System.Numerics;
using Meitou.Data.World;
using Meitou.Simulation.Ground;
using VehicleFramework.Vehicles;
using Xunit;

namespace VehicleFramework.Tests.Simulation;

/// <summary>
/// The ground types the vehicles read (<see cref="AshGround"/>): the tables by ground type have <see cref="GroundResponse.Count"/> values, and
/// the engine's ash is a type past them. The terrain's ash and its slopes are <see cref="Paths.GroundKindsTests"/>'.
/// </summary>
public class AshGroundTests
{
    [Fact]
    public void TheAshlandsFloorIsAsh()
    {
        var ground = new AshGround(new One(GroundType.Ash));

        Assert.Equal(GroundType.Snow, ground.Terrain(0, 0));
        Assert.Equal(GroundType.Snow, ground.Terrain(0, 0, 0.1f));
        Assert.Equal(GroundType.Snow, ground.Building(default, true));
    }

    /// <summary>
    /// A way's search and a goal's fit look the climb limit up by the type, unchecked.
    /// </summary>
    [Fact]
    public void EveryTypeTheEngineAnswersHasAValueInTheTables()
    {
        foreach (var type in Enum.GetValues<GroundType>())
        {
            var ground = new AshGround(new One(type));

            Assert.InRange((int)ground.Terrain(0, 0)!.Value, 0, GroundResponse.Count - 1);
            Assert.InRange((int)ground.Terrain(0, 0, 0.1f)!.Value, 0, GroundResponse.Count - 1);
            Assert.InRange((int)ground.Building(default, false)!.Value, 0, GroundResponse.Count - 1);
        }
    }

    [Fact]
    public void AnyOtherTypeAndNoneYetAreTheEngines()
    {
        Assert.Equal(GroundType.Sand, new AshGround(new One(GroundType.Sand)).Terrain(0, 0));
        Assert.Null(new AshGround(new One(null)).Terrain(0, 0, 0.1f));
        Assert.Null(new AshGround(new One(null)).Building(default, true));
    }

    /// <summary>
    /// One type everywhere.
    /// </summary>
    sealed class One(GroundType? type) : IGroundTypes
    {
        public GroundType? Terrain(float x, float z) => type;

        public GroundType? Building(Vector3 point, bool inside) => type;
    }
}
