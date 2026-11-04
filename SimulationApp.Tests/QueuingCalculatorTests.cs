using SimulationApp.Models;
using SimulationApp.Services;
using Xunit;

namespace SimulationApp.Tests;

public class QueuingCalculatorTests
{
    private readonly QueuingCalculatorService _service = new();

    [Fact]
    public void MM1_CalculatesStandardMetrics_Correctly()
    {
        // Arrange: lambda = 3, mu = 5
        var input = new QueuingInput
        {
            ModelType = QueuingModelType.MM1
        };
        input.ArrivalData.Value = 3.0;
        input.ServiceData.Value = 5.0;

        // Act
        var result = _service.Calculate(input);

        // Assert
        Assert.True(result.IsStable);
        Assert.Equal(0.6, result.Rho, 4); // rho = 3/5 = 0.6
        Assert.Equal(0.4, result.P0, 4);  // P0 = 1 - 0.6 = 0.4
        Assert.Equal(1.5, result.L, 4);   // L = 3 / (5 - 3) = 1.5
        Assert.Equal(0.9, result.Lq, 4);  // Lq = 9 / (5 * 2) = 0.9
        Assert.Equal(0.5, result.W, 4);   // W = 1 / (5 - 3) = 0.5
        Assert.Equal(0.3, result.Wq, 4);  // Wq = 3 / 10 = 0.3
        
        Assert.Equal(0.4, result.StateProbabilities[0].Probability, 4);
        Assert.Equal(0.24, result.StateProbabilities[1].Probability, 4);
    }

    [Fact]
    public void MM1_DetectsUnstableWhenLambdaGreaterOrEqualToMu()
    {
        var input = new QueuingInput
        {
            ModelType = QueuingModelType.MM1
        };
        input.ArrivalData.Value = 6.0;
        input.ServiceData.Value = 5.0;

        var result = _service.Calculate(input);

        Assert.False(result.IsStable);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("unstable", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MG1_ExponentialService_MatchesMM1()
    {
        var inputMG1 = new QueuingInput
        {
            ModelType = QueuingModelType.MG1
        };
        inputMG1.ArrivalData.Value = 3.0;
        inputMG1.ServiceData.Value = 5.0;
        inputMG1.ServiceData.DistType = DistributionType.Exponential;

        var inputMM1 = new QueuingInput
        {
            ModelType = QueuingModelType.MM1
        };
        inputMM1.ArrivalData.Value = 3.0;
        inputMM1.ServiceData.Value = 5.0;

        var resMG1 = _service.Calculate(inputMG1);
        var resMM1 = _service.Calculate(inputMM1);

        Assert.Equal(resMM1.Lq, resMG1.Lq, 4);
        Assert.Equal(resMM1.Wq, resMG1.Wq, 4);
        Assert.Equal(resMM1.L, resMG1.L, 4);
        Assert.Equal(resMM1.W, resMG1.W, 4);
    }

    [Fact]
    public void MG1_DeterministicService_HalvesQueueLength()
    {
        var inputMG1_Exp = new QueuingInput
        {
            ModelType = QueuingModelType.MG1
        };
        inputMG1_Exp.ArrivalData.Value = 4.0;
        inputMG1_Exp.ServiceData.Value = 5.0;
        inputMG1_Exp.ServiceData.DistType = DistributionType.Exponential;

        var inputMG1_Det = new QueuingInput
        {
            ModelType = QueuingModelType.MG1
        };
        inputMG1_Det.ArrivalData.Value = 4.0;
        inputMG1_Det.ServiceData.Value = 5.0;
        inputMG1_Det.ServiceData.DistType = DistributionType.Deterministic;

        var resExp = _service.Calculate(inputMG1_Exp);
        var resDet = _service.Calculate(inputMG1_Det);

        // In Pollaczek-Khinchine, Det (Cs^2=0) gives exactly half of Exp (Cs^2=1) queue length
        Assert.Equal(resExp.Lq / 2.0, resDet.Lq, 4);
        Assert.Equal(resExp.Wq / 2.0, resDet.Wq, 4);
    }

    [Fact]
    public void GG1_ExponentialArrivalAndService_MatchesMM1()
    {
        var inputGG1 = new QueuingInput
        {
            ModelType = QueuingModelType.GG1
        };
        inputGG1.ArrivalData.Value = 3.0;
        inputGG1.ArrivalData.DistType = DistributionType.Exponential;
        inputGG1.ServiceData.Value = 5.0;
        inputGG1.ServiceData.DistType = DistributionType.Exponential;

        var inputMM1 = new QueuingInput
        {
            ModelType = QueuingModelType.MM1
        };
        inputMM1.ArrivalData.Value = 3.0;
        inputMM1.ServiceData.Value = 5.0;

        var resGG1 = _service.Calculate(inputGG1);
        var resMM1 = _service.Calculate(inputMM1);

        // Kingman formula with Ca^2 = 1 and Cs^2 = 1 yields exact M/M/1 Wq
        Assert.Equal(resMM1.Wq, resGG1.Wq, 4);
        Assert.Equal(resMM1.Lq, resGG1.Lq, 4);
        Assert.Equal(resMM1.W, resGG1.W, 4);
        Assert.Equal(resMM1.L, resGG1.L, 4);
    }

    [Fact]
    public void MultiDistributionComparison_GeneratesRowsForSelectedDistributions()
    {
        var input = new QueuingInput
        {
            ModelType = QueuingModelType.MG1
        };
        input.ArrivalData.Value = 3.0;
        input.ServiceData.Value = 5.0;

        // Select 3 distributions
        input.ServiceDistributions.ForEach(d => d.IsSelected = (
            d.Type == DistributionType.Exponential ||
            d.Type == DistributionType.Deterministic ||
            d.Type == DistributionType.Uniform
        ));

        var result = _service.Calculate(input);

        Assert.Equal(3, result.ComparisonResults.Count);
        Assert.Contains(result.ComparisonResults, r => r.DistributionName.Contains("Exponential"));
        Assert.Contains(result.ComparisonResults, r => r.DistributionName.Contains("Deterministic"));
        Assert.Contains(result.ComparisonResults, r => r.DistributionName.Contains("Uniform"));
    }

    [Fact]
    public void MMC_TwoServers_CalculatesErlangCMetricsCorrectly()
    {
        // Example: lambda = 3, mu = 2, c = 2
        // r = 3 / 2 = 1.5 Erlangs
        // total capacity = 2 * 2 = 4
        // rho = 3 / 4 = 0.75
        // Sum for n=0, 1: 1.5^0/0! + 1.5^1/1! = 1 + 1.5 = 2.5
        // Geometric tail for c=2: (1.5^2 / 2!) / (1 - 0.75) = (2.25 / 2) / 0.25 = 1.125 / 0.25 = 4.5
        // P0 = 1 / (2.5 + 4.5) = 1 / 7.0 ≈ 0.142857
        // C(2, 1.5) = 4.5 * (1 / 7.0) = 4.5 / 7.0 = 9 / 14 ≈ 0.642857
        // Lq = C(2, 1.5) * rho / (1 - rho) = (9/14) * 0.75 / 0.25 = (9/14) * 3 = 27 / 14 ≈ 1.92857
        // Wq = Lq / lambda = (27/14) / 3 = 9 / 14 ≈ 0.642857 min
        // W = Wq + 1/mu = 9/14 + 1/2 = 9/14 + 7/14 = 16/14 = 8/7 ≈ 1.142857 min
        // L = Lq + r = 27/14 + 21/14 = 48/14 = 24/7 ≈ 3.42857

        var input = new QueuingInput
        {
            ModelType = QueuingModelType.MMC,
            NumberOfServers = 2
        };
        input.ArrivalData.Value = 3.0;
        input.ServiceData.Value = 2.0;

        var result = _service.Calculate(input);

        Assert.True(result.IsStable);
        Assert.Equal(0.75, result.Rho, 4);
        Assert.Equal(1.0 / 7.0, result.P0, 4);
        Assert.Equal(9.0 / 14.0, result.PWait, 4);
        Assert.Equal(27.0 / 14.0, result.Lq, 4);
        Assert.Equal(9.0 / 14.0, result.Wq, 4);
        Assert.Equal(16.0 / 14.0, result.W, 4);
        Assert.Equal(48.0 / 14.0, result.L, 4);
    }

    [Fact]
    public void MMC_DetectsUnstableWhenLambdaReachesTotalCapacity()
    {
        // c = 3, mu = 2 -> total cap = 6. lambda = 6 -> unstable
        var input = new QueuingInput
        {
            ModelType = QueuingModelType.MMC,
            NumberOfServers = 3
        };
        input.ArrivalData.Value = 6.0;
        input.ServiceData.Value = 2.0;

        var result = _service.Calculate(input);

        Assert.False(result.IsStable);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("unstable", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MGC_DeterministicService_ReducesQueueTimeComparedToExponential()
    {
        var inputExp = new QueuingInput
        {
            ModelType = QueuingModelType.MGC,
            NumberOfServers = 2
        };
        inputExp.ArrivalData.Value = 3.0;
        inputExp.ServiceData.Value = 2.0;
        inputExp.ServiceData.DistType = DistributionType.Exponential;

        var inputDet = new QueuingInput
        {
            ModelType = QueuingModelType.MGC,
            NumberOfServers = 2
        };
        inputDet.ArrivalData.Value = 3.0;
        inputDet.ServiceData.Value = 2.0;
        inputDet.ServiceData.DistType = DistributionType.Deterministic;

        var resExp = _service.Calculate(inputExp);
        var resDet = _service.Calculate(inputDet);

        // Under Lee-Longton (1 + Cs^2)/2, Det (Cs^2=0) gives exactly half Wq of Exp (Cs^2=1)
        Assert.Equal(resExp.Wq / 2.0, resDet.Wq, 4);
        Assert.Equal(resExp.Lq / 2.0, resDet.Lq, 4);
    }

    [Fact]
    public void GGC_ExponentialArrivalAndService_MatchesMMC()
    {
        var inputGGC = new QueuingInput
        {
            ModelType = QueuingModelType.GGC,
            NumberOfServers = 3
        };
        inputGGC.ArrivalData.Value = 4.0;
        inputGGC.ArrivalData.DistType = DistributionType.Exponential;
        inputGGC.ServiceData.Value = 2.0;
        inputGGC.ServiceData.DistType = DistributionType.Exponential;

        var inputMMC = new QueuingInput
        {
            ModelType = QueuingModelType.MMC,
            NumberOfServers = 3
        };
        inputMMC.ArrivalData.Value = 4.0;
        inputMMC.ServiceData.Value = 2.0;

        var resGGC = _service.Calculate(inputGGC);
        var resMMC = _service.Calculate(inputMMC);

        Assert.Equal(resMMC.Wq, resGGC.Wq, 4);
        Assert.Equal(resMMC.Lq, resGGC.Lq, 4);
        Assert.Equal(resMMC.W, resGGC.W, 4);
        Assert.Equal(resMMC.L, resGGC.L, 4);
    }
}
