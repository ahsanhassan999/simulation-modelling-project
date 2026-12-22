using SimulationApp.Models;
using SimulationApp.Services;
using Xunit;

namespace SimulationApp.Tests;

public class OnederlandSimulatorTests
{
    private readonly OnederlandSimulatorService _sim = new();

    [Fact]
    public void OnederlandCatalog_HasExpectedCleanedCountsAndCapacities()
    {
        var rc = OnederlandDataCatalog.GetRide(OnederlandRideType.Rollercoaster);
        var dc = OnederlandDataCatalog.GetRide(OnederlandRideType.DodgingCar);
        var dt = OnederlandDataCatalog.GetRide(OnederlandRideType.DropTower);

        Assert.Equal(16, rc.MaxCapacity);
        Assert.Equal(20, rc.GetValues(OnederlandVariableType.InterArrivalGap, false).Count);
        Assert.Equal(16, rc.GetValues(OnederlandVariableType.InterArrivalGap, true).Count);
        Assert.Equal(22, rc.GetValues(OnederlandVariableType.GroupSize, false).Count);

        Assert.Equal(11, dc.MaxCapacity);
        Assert.Equal(24, dc.GetValues(OnederlandVariableType.InterArrivalGap, false).Count);
        Assert.Equal(26, dc.GetValues(OnederlandVariableType.GroupSize, false).Count);

        Assert.Equal(11, dt.MaxCapacity);
        Assert.Equal(17, dt.GetValues(OnederlandVariableType.InterArrivalGap, false).Count);
        // Genuine zero at Drop Tower 6:45 -> 6:45 is preserved
        Assert.Contains(0.0, dt.GetValues(OnederlandVariableType.InterArrivalGap, false));
    }

    [Theory]
    [InlineData(OnederlandRideType.Rollercoaster, 16, FitDistributionType.Exponential)]
    [InlineData(OnederlandRideType.DodgingCar, 11, FitDistributionType.Normal)]
    [InlineData(OnederlandRideType.DropTower, 11, FitDistributionType.Exponential)]
    public void OnederlandSimulator_UsesFixedTwoMinServiceAndRespectsCapacity(
        OnederlandRideType ride,
        int maxCap,
        FitDistributionType iatDist)
    {
        var cfg = new OnederlandSimConfig
        {
            RideType = ride,
            MaxCapacity = maxCap,
            ArrivalDistribution = iatDist,
            CycleDistribution = FitDistributionType.Deterministic,
            FixedServiceMinutes = 2.0,
            SimulationHours = 3.0,
            Replications = 5,
            Seed = 42
        };

        var summary = _sim.RunBatch(cfg);

        Assert.True(summary.AvgCycles > 0);
        Assert.True(summary.AvgRidersServed > 0);
        Assert.InRange(summary.AvgFillPercent, 1.0, 100.0);
        Assert.InRange(summary.RideUtilizationPercent, 0.0, 100.0);
        Assert.All(summary.RepresentativeRun.Cycles, c =>
        {
            Assert.InRange(c.BatchLoaded, 1, maxCap);
            Assert.Equal(2.0, c.CycleDuration, 6);
        });
    }
}
