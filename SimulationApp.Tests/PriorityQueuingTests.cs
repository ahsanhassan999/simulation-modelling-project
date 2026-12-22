using SimulationApp.Models;
using SimulationApp.Services;
using Xunit;

namespace SimulationApp.Tests;

public class PriorityQueuingTests
{
    private readonly QueuingCalculatorService _calc = new();
    private readonly DiscreteEventSimulatorService _sim;

    public PriorityQueuingTests()
    {
        _sim = new DiscreteEventSimulatorService(_calc);
    }

    [Fact]
    public void MM1_NonPreemptivePriority_ObeysOrderingAndConservationLaw()
    {
        var fifoInput = new QueuingInput { ModelType = QueuingModelType.MM1 };
        fifoInput.ArrivalData.Value = 4.0;
        fifoInput.ServiceData.Value = 5.0;
        var fifoRes = _calc.Calculate(fifoInput);

        var prioInput = new QueuingInput
        {
            ModelType = QueuingModelType.MM1,
            Discipline = QueueDiscipline.WithPriorityNonPreemptive
        };
        prioInput.ArrivalData.Value = 4.0;
        prioInput.ServiceData.Value = 5.0;
        var prioRes = _calc.Calculate(prioInput);

        Assert.True(prioRes.IsStable);
        Assert.Equal(3, prioRes.PriorityResults.Count);

        var p1 = prioRes.PriorityResults[0];
        var p2 = prioRes.PriorityResults[1];
        var p3 = prioRes.PriorityResults[2];

        Assert.True(p1.WqK < p2.WqK);
        Assert.True(p2.WqK < p3.WqK);

        // Conservation law: weighted sum of class Wq equals FIFO Wq
        double weightedWq = prioRes.PriorityResults.Sum(p => (p.LambdaK / prioRes.Lambda) * p.WqK);
        Assert.Equal(fifoRes.Wq, weightedWq, 4);
    }

    [Fact]
    public void MM1_PreemptivePriority_GivesLowerWaitToHighPriorityThanNonPreemptive()
    {
        var np = new QueuingInput
        {
            ModelType = QueuingModelType.MM1,
            Discipline = QueueDiscipline.WithPriorityNonPreemptive
        };
        np.ArrivalData.Value = 4.0;
        np.ServiceData.Value = 5.0;

        var pr = new QueuingInput
        {
            ModelType = QueuingModelType.MM1,
            Discipline = QueueDiscipline.WithPriorityPreemptive
        };
        pr.ArrivalData.Value = 4.0;
        pr.ServiceData.Value = 5.0;

        var npRes = _calc.Calculate(np);
        var prRes = _calc.Calculate(pr);

        Assert.True(prRes.PriorityResults[0].WqK < npRes.PriorityResults[0].WqK);
        Assert.True(prRes.PriorityResults[0].WqK < prRes.PriorityResults[1].WqK);
        Assert.True(prRes.PriorityResults[1].WqK < prRes.PriorityResults[2].WqK);
    }

    [Theory]
    [InlineData(QueueDiscipline.WithPriorityNonPreemptive)]
    [InlineData(QueueDiscipline.WithPriorityPreemptive)]
    public void Simulator_PriorityMode_ServesHighPriorityFaster(QueueDiscipline discipline)
    {
        var config = new SimulationConfig
        {
            QueuingInput = new QueuingInput
            {
                ModelType = QueuingModelType.MM1,
                Discipline = discipline,
                ArrivalData = new DistributionBlockData { DistType = DistributionType.Exponential, Mode = RateMeanMode.Rate, Unit = "per min", Value = 4.0 },
                ServiceData = new DistributionBlockData { DistType = DistributionType.Exponential, Mode = RateMeanMode.Rate, Unit = "per min", Value = 5.0 }
            },
            StopMode = SimulationStopMode.ByCustomers,
            MaxServedCustomers = 1200,
            WarmUpMinutes = 20.0,
            Replications = 5,
            Seed = 42
        };

        var batch = _sim.RunBatch(config);

        Assert.Equal(3, batch.PrioritySummary.Count);
        var p1 = batch.PrioritySummary[0];
        var p2 = batch.PrioritySummary[1];
        var p3 = batch.PrioritySummary[2];

        Assert.True(p1.AvgWq < p2.AvgWq, $"Expected P1 Wq ({p1.AvgWq:F3}) < P2 Wq ({p2.AvgWq:F3})");
        Assert.True(p2.AvgWq < p3.AvgWq, $"Expected P2 Wq ({p2.AvgWq:F3}) < P3 Wq ({p3.AvgWq:F3})");

        if (discipline == QueueDiscipline.WithPriorityPreemptive)
        {
            Assert.True(p2.Preemptions + p3.Preemptions > 0);
        }
    }
}
