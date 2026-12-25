using SimulationApp.Models;
using SimulationApp.Services;
using Xunit;

namespace SimulationApp.Tests;

public class RandomVariateGeneratorTests
{
    [Fact]
    public void Exponential_SampleMeanMatchesTheoreticalMean()
    {
        var rng = new RandomVariateGenerator(seed: 12345);
        double rate = 4.0; // expected mean = 0.25
        int n = 10_000;

        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            double s = rng.SampleExponential(rate);
            Assert.True(s > 0);
            sum += s;
        }

        double sampleMean = sum / n;
        Assert.InRange(sampleMean, 0.23, 0.27);
    }

    [Fact]
    public void Exponential_MatchesDirectMinusMeanLnRFormula()
    {
        var rng = new RandomVariateGenerator(seed: 42);
        double rate = 0.5; // mean = 2.0 min
        double mean = 1.0 / rate;

        double sampled = rng.SampleExponential(rate);
        double expected = -mean * Math.Log(rng.LastUniform);

        Assert.Equal(expected, sampled, 10);
    }

    [Fact]
    public void Deterministic_AlwaysReturnsExactMean()
    {
        var rng = new RandomVariateGenerator(seed: 1);
        var block = new DistributionBlockData
        {
            DistType = DistributionType.Deterministic,
            Mode = RateMeanMode.Rate,
            Unit = "per min",
            Value = 5.0 // mean = 0.2 min
        };

        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(0.2, rng.Sample(block), 8);
        }
    }

    [Fact]
    public void Uniform_StaysWithinBoundsAndMatchesMean()
    {
        var rng = new RandomVariateGenerator(seed: 99);
        var block = new DistributionBlockData
        {
            DistType = DistributionType.Uniform,
            UniformMin = 1.0,
            UniformMax = 5.0
        };

        int n = 5_000;
        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            double s = rng.Sample(block);
            Assert.InRange(s, 1.0, 5.0);
            sum += s;
        }

        Assert.InRange(sum / n, 2.85, 3.15);
    }

    [Fact]
    public void Normal_ReturnsPositiveValuesWithExpectedMean()
    {
        var rng = new RandomVariateGenerator(seed: 777);
        double mean = 2.0;
        double sd = 0.4;
        int n = 5_000;

        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            double s = rng.SampleNormal(mean, sd);
            Assert.True(s > 0);
            sum += s;
        }

        Assert.InRange(sum / n, 1.9, 2.1);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(2.0)]
    [InlineData(5.0)]
    public void Gamma_MatchesExpectedMeanForVariousShapes(double shapeK)
    {
        var rng = new RandomVariateGenerator(seed: 2026);
        double mean = 1.5;
        int n = 6_000;

        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            double s = rng.SampleGammaByMeanAndShape(mean, shapeK);
            Assert.True(s > 0);
            sum += s;
        }

        Assert.InRange(sum / n, mean * 0.9, mean * 1.1);
    }
}

