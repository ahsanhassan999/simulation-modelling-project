using SimulationApp.Models;
using SimulationApp.Services;
using Xunit;

namespace SimulationApp.Tests;

public class DiscreteEventSimulatorTests
{
    private readonly QueuingCalculatorService _calc = new();
    private readonly DiscreteEventSimulatorService _sim;

    public DiscreteEventSimulatorTests()
    {
        _sim = new DiscreteEventSimulatorService(_calc);
    }

    [Fact]
    public void SameSeed_ProducesIdenticalResults()
    {
        var config = CreateConfig(QueuingModelType.MM1, 1, lambda: 3.0, mu: 5.0, customers: 200, seed: 42);

        var run1 = _sim.CreateSession(config).RunToCompletion();
        var run2 = _sim.CreateSession(config).RunToCompletion();

        Assert.Equal(run1.Metrics.Rho, run2.Metrics.Rho, 10);
        Assert.Equal(run1.Metrics.L, run2.Metrics.L, 10);
        Assert.Equal(run1.Metrics.Lq, run2.Metrics.Lq, 10);
        Assert.Equal(run1.Metrics.W, run2.Metrics.W, 10);
        Assert.Equal(run1.Metrics.Wq, run2.Metrics.Wq, 10);
        Assert.Equal(run1.Metrics.TotalClockTime, run2.Metrics.TotalClockTime, 10);
    }

    [Fact]
    public void EventConservation_HoldsAtEndOfSimulation()
    {
        var config = CreateConfig(QueuingModelType.MMC, 3, lambda: 4.5, mu: 2.0, customers: 300, seed: 101);
        var run = _sim.CreateSession(config).RunToCompletion();
        var m = run.Metrics;

        Assert.Equal(300, m.TotalServed);
        Assert.Equal(m.TotalArrivals, m.TotalServed + m.RemainingInQueue + m.RemainingInServers);
    }

    [Fact]
    public void MM1_BatchSimulation_ConvergesToAnalyticalSolution()
    {
        var config = CreateConfig(QueuingModelType.MM1, 1, lambda: 3.0, mu: 5.0, customers: 2_000, seed: 42);
        config.Replications = 10;
        config.WarmUpMinutes = 20.0;

        var batch = _sim.RunBatch(config);
        Assert.NotNull(batch.AnalyticalResult);
        Assert.True(batch.AnalyticalResult!.IsStable);

        // Empirical utilization (0.6) and W (0.5) should match analytical closely
        Assert.InRange(batch.AverageMetrics.Rho, 0.54, 0.66);
        Assert.InRange(batch.AverageMetrics.P0, 0.34, 0.46);
        Assert.InRange(batch.AverageMetrics.W, 0.42, 0.58);

        // Little's Law consistency: L ≈ throughput * W
        double littlesL = batch.AverageMetrics.ThroughputPerMin * batch.AverageMetrics.W;
        Assert.InRange(batch.AverageMetrics.L, littlesL * 0.9, littlesL * 1.1);
    }

    [Fact]
    public void MMC_BatchSimulation_ConvergesToErlangC()
    {
        // lambda=3, mu=2, c=2 => rho=0.75, P0=1/7≈0.143, PWait=9/14≈0.643, W=8/7≈1.143
        var config = CreateConfig(QueuingModelType.MMC, 2, lambda: 3.0, mu: 2.0, customers: 2_000, seed: 2026);
        config.Replications = 8;
        config.WarmUpMinutes = 25.0;

        var batch = _sim.RunBatch(config);
        Assert.NotNull(batch.AnalyticalResult);
        Assert.True(batch.AnalyticalResult!.IsStable);

        Assert.InRange(batch.AverageMetrics.Rho, 0.68, 0.82);
        Assert.InRange(batch.AverageMetrics.PWait, 0.55, 0.74);
        Assert.InRange(batch.AverageMetrics.W, 0.90, 1.40);
    }

    [Fact]
    public void BatchResult_ComputesValid95ConfidenceIntervals()
    {
        var config = CreateConfig(QueuingModelType.MM1, 1, lambda: 2.0, mu: 4.0, customers: 300, seed: 7);
        config.Replications = 5;

        var batch = _sim.RunBatch(config);

        Assert.Equal(5, batch.ReplicationCount);
        Assert.Equal(7, batch.SummaryMetrics.Count);

        foreach (var ci in batch.SummaryMetrics)
        {
            Assert.True(ci.Lower95 <= ci.Mean);
            Assert.True(ci.Mean <= ci.Upper95);
            Assert.True(ci.StdDev >= 0);
            Assert.NotNull(ci.AnalyticalValue);
        }
    }

    [Fact]
    public void ByTimeStopMode_StopsAtConfiguredDuration()
    {
        var config = CreateConfig(QueuingModelType.MM1, 1, lambda: 3.0, mu: 5.0, customers: 500, seed: 11);
        config.StopMode = SimulationStopMode.ByTime;
        config.MaxSimulationTimeMinutes = 120.0;

        var run = _sim.CreateSession(config).RunToCompletion();

        Assert.Equal(120.0, run.Metrics.TotalClockTime, 6);
        Assert.True(run.Metrics.TotalServed > 0);
        Assert.True(run.EventTrace.Count > 0);
        Assert.True(run.TimeSeries.Count > 0);
    }

    [Fact]
    public void DeterministicService_ProducesLowerWaitThanExponential()
    {
        var expConfig = CreateConfig(QueuingModelType.MG1, 1, lambda: 4.0, mu: 5.0, customers: 1_500, seed: 55);
        expConfig.QueuingInput.ServiceData.DistType = DistributionType.Exponential;
        expConfig.Replications = 5;

        var detConfig = CreateConfig(QueuingModelType.MG1, 1, lambda: 4.0, mu: 5.0, customers: 1_500, seed: 55);
        detConfig.QueuingInput.ServiceData.DistType = DistributionType.Deterministic;
        detConfig.Replications = 5;

        var expRes = _sim.RunBatch(expConfig);
        var detRes = _sim.RunBatch(detConfig);

        Assert.True(detRes.AverageMetrics.Wq < expRes.AverageMetrics.Wq);
    }

    [Theory]
    [InlineData(2.8, 12)]
    [InlineData(1.65, 10)]
    [InlineData(3.0, 13)]
    public void BuildPoissonCpLookupTable_StopsWhenCpReachesOne(double lambda, int expectedRows)
    {
        var table = SimulationSession.BuildPoissonCpLookupTable(lambda);

        Assert.Equal(expectedRows, table.Count);
        Assert.Equal(0, table[0].K);
        Assert.Equal(expectedRows - 1, table[^1].K);
        Assert.Equal(1.0, table[^1].CumulativeProbability, 6);
        Assert.True(table.Count >= 2 && table[^2].CumulativeProbability < 0.99995);
    }

    [Fact]
    public void DirectRateFormula_MatchesMinusLambdaLnRAndMinusMuLnR()
    {
        var config = CreateConfig(QueuingModelType.MM1, 1, lambda: 2.8, mu: 9.84, customers: 12, seed: 42);
        config.UseDirectRateFormula = true;

        var run = _sim.CreateSession(config).RunToCompletion();
        var c0 = run.CustomerRows[0];

        Assert.Equal(-2.8 * Math.Log(c0.RandomArrival), c0.InterArrival, 8);
        Assert.Equal(-9.84 * Math.Log(c0.RandomService), c0.ServiceTime, 8);
    }

    private static SimulationConfig CreateConfig(
        QueuingModelType model,
        int servers,
        double lambda,
        double mu,
        int customers,
        int seed)
    {
        return new SimulationConfig
        {
            QueuingInput = new QueuingInput
            {
                ModelType = model,
                NumberOfServers = servers,
                ArrivalData = new DistributionBlockData
                {
                    DistType = DistributionType.Exponential,
                    Mode = RateMeanMode.Rate,
                    Unit = "per min",
                    Value = lambda
                },
                ServiceData = new DistributionBlockData
                {
                    DistType = DistributionType.Exponential,
                    Mode = RateMeanMode.Rate,
                    Unit = "per min",
                    Value = mu
                }
            },
            StopMode = SimulationStopMode.ByCustomers,
            MaxServedCustomers = customers,
            Replications = 1,
            Seed = seed,
            WarmUpMinutes = 0.0
        };
    }
}

