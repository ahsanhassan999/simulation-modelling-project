namespace SimulationApp.Models;

public enum SimulationStopMode
{
    ByTime,
    ByCustomers
}

public enum SimEventType
{
    Arrival,
    Departure
}

public class SimulationConfig
{
    /// <summary>
    /// Reuses the analytical QueuingInput (ModelType, NumberOfServers, ArrivalData, ServiceData).
    /// </summary>
    public QueuingInput QueuingInput { get; set; } = new()
    {
        ModelType = QueuingModelType.MM1,
        NumberOfServers = 2,
        ArrivalData = new DistributionBlockData
        {
            DistType = DistributionType.Exponential,
            Mode = RateMeanMode.Rate,
            Unit = "per min",
            Value = 3.0
        },
        ServiceData = new DistributionBlockData
        {
            DistType = DistributionType.Exponential,
            Mode = RateMeanMode.Rate,
            Unit = "per min",
            Value = 5.0
        }
    };

    public SimulationStopMode StopMode { get; set; } = SimulationStopMode.ByCustomers;

    /// <summary>
    /// Simulated duration in minutes (used when StopMode == ByTime).
    /// </summary>
    public double MaxSimulationTimeMinutes { get; set; } = 500.0;

    /// <summary>
    /// Number of customers to complete service (used when StopMode == ByCustomers).
    /// </summary>
    public int MaxServedCustomers { get; set; } = 500;

    /// <summary>
    /// Warm-up duration in minutes discarded from statistics to reduce transient bias.
    /// </summary>
    public double WarmUpMinutes { get; set; } = 0.0;

    /// <summary>
    /// Number of independent Monte Carlo replications (1..100).
    /// </summary>
    public int Replications { get; set; } = 10;

    /// <summary>
    /// Optional fixed seed for reproducible simulations. Null uses a time-based seed.
    /// </summary>
    public int? Seed { get; set; } = 42;

    /// <summary>
    /// Maximum number of trace rows kept for UI display & CSV export per run.
    /// </summary>
    public int MaxTraceEntries { get; set; } = 500;

    /// <summary>
    /// Maximum number of time-series points kept for SVG charts.
    /// </summary>
    public int MaxTimeSeriesPoints { get; set; } = 250;

    /// <summary>
    /// When true and Exponential distribution is entered in Rate mode,
    /// generates durations using -value * ln(R) directly (-lambda*ln(R), -mu*ln(R)).
    /// </summary>
    public bool UseDirectRateFormula { get; set; } = false;

    public int EffectiveServerCount => QueuingInput.ModelType switch
    {
        QueuingModelType.MMC or QueuingModelType.MGC or QueuingModelType.GGC
            => Math.Max(1, QueuingInput.NumberOfServers),
        _ => 1
    };

    public DistributionBlockData GetEffectiveArrivalDistribution()
    {
        if (QueuingInput.ModelType is QueuingModelType.MM1 or QueuingModelType.MG1
            or QueuingModelType.MMC or QueuingModelType.MGC)
        {
            return new DistributionBlockData
            {
                DistType = DistributionType.Exponential,
                Mode = QueuingInput.ArrivalData.Mode,
                Unit = QueuingInput.ArrivalData.Unit,
                Value = QueuingInput.ArrivalData.Value
            };
        }

        return QueuingInput.ArrivalData;
    }

    public DistributionBlockData GetEffectiveServiceDistribution()
    {
        if (QueuingInput.ModelType is QueuingModelType.MM1 or QueuingModelType.MMC)
        {
            return new DistributionBlockData
            {
                DistType = DistributionType.Exponential,
                Mode = QueuingInput.ServiceData.Mode,
                Unit = QueuingInput.ServiceData.Unit,
                Value = QueuingInput.ServiceData.Value
            };
        }

        return QueuingInput.ServiceData;
    }
}

public class SimCustomer
{
    public int Id { get; set; }
    public int PriorityLevel { get; set; } = 1; // 1 = Highest
    public string PriorityName { get; set; } = "Standard";
    public double RandomArrival { get; set; }
    public double RandomService { get; set; }
    public double InterArrivalTime { get; set; }
    public double ArrivalTime { get; set; }
    public double ServiceStartTime { get; set; }
    public double DepartureTime { get; set; }
    public double ServiceDuration { get; set; }
    public double RemainingServiceTime { get; set; }
    public bool HasStartedService { get; set; }
    public double LastServiceSegmentStart { get; set; }
    public double TotalWaitInQueue { get; set; }
    public int PreemptionCount { get; set; }
    public int QueueLengthAtArrival { get; set; }
    public int? AssignedServerIndex { get; set; }
    public bool CountedInStats { get; set; }

    public double WaitInQueue => HasStartedService ? TotalWaitInQueue : Math.Max(0.0, ServiceStartTime - ArrivalTime);
    public double ResponseTime => HasStartedService ? Math.Max(0.0, ServiceStartTime - ArrivalTime) : 0.0;
    public double TimeInSystem => DepartureTime - ArrivalTime;
}

public class SimCustomerRow
{
    public int CustomerNumber { get; set; } // 0-based to match textbook table
    public int PriorityLevel { get; set; } = 1;
    public double RandomArrival { get; set; }
    public double RandomService { get; set; }
    public double InterArrival { get; set; }
    public double ArrivalTime { get; set; }
    public double ServiceTime { get; set; }
    public double ServiceStart { get; set; }
    public double ServiceEnd { get; set; }
    public double WaitingTime { get; set; }
    public double ResponseTime { get; set; }
    public double TurnaroundTime { get; set; }
    public int QueueLength { get; set; }
    public int ServerNumber { get; set; }
}

public class WaitTimeBucket
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percentage { get; set; }
}

public class PeriodBreakdownRow
{
    public string PeriodLabel { get; set; } = string.Empty;
    public int Arrivals { get; set; }
    public int Departures { get; set; }
    public double AvgWait { get; set; }
    public int PeakQueue { get; set; }
    public double ServerUtilPercent { get; set; }
}

public class SimEvent
{
    public int SequenceId { get; set; }
    public SimEventType Type { get; set; }
    public double Time { get; set; }
    public SimCustomer Customer { get; set; } = null!;
    public int? ServerIndex { get; set; }
    public bool IsCancelled { get; set; }
}

public class SimServerState
{
    public int ServerIndex { get; set; } // 0-based
    public bool IsBusy => CurrentCustomer != null;
    public SimCustomer? CurrentCustomer { get; set; }
    public double TotalBusyTime { get; set; }
    public int CustomersServed { get; set; }
}

public class SimEventTraceEntry
{
    public int EventNumber { get; set; }
    public double Clock { get; set; }
    public SimEventType EventType { get; set; }
    public int CustomerId { get; set; }
    public int PriorityLevel { get; set; } = 1;
    public int? ServerNumber { get; set; } // 1-based for display
    public int QueueLength { get; set; }
    public int BusyServers { get; set; }
    public int TotalInSystem { get; set; }
    public string? NextEventSummary { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class TimeSeriesPoint
{
    public double Time { get; set; }
    public int QueueLength { get; set; }
    public int SystemLength { get; set; }
    public int BusyServers { get; set; }
    public double RunningWq { get; set; }
}

public class SimulationMetrics
{
    public double Rho { get; set; }
    public double P0 { get; set; }
    public double PWait { get; set; }
    public double L { get; set; }
    public double Lq { get; set; }
    public double W { get; set; }
    public double Wq { get; set; }
    public int TotalArrivals { get; set; }
    public int TotalServed { get; set; }
    public int WaitedCustomers { get; set; }
    public int RemainingInQueue { get; set; }
    public int RemainingInServers { get; set; }
    public double ObservationTime { get; set; }
    public double TotalClockTime { get; set; }
    public int MaxQueueLength { get; set; }
    public double MaxWaitInQueue { get; set; }
    public double ThroughputPerMin { get; set; }
}

public class SimPriorityClassStats
{
    public int PriorityLevel { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ServedCount { get; set; }
    public double AvgWq { get; set; }
    public double AvgW { get; set; }
    public double MaxWq { get; set; }
    public int Preemptions { get; set; }
    public double? AnalyticalWq { get; set; }
    public double? AnalyticalW { get; set; }
}

public class CpLookupRow
{
    public int K { get; set; }
    public double Probability { get; set; }
    public double CumulativeProbability { get; set; }
    public double RangeStart { get; set; }
    public double RangeEnd { get; set; }
}

public class SimulationRunResult
{
    public int ReplicationIndex { get; set; }
    public int SeedUsed { get; set; }
    public SimulationMetrics Metrics { get; set; } = new();
    public List<SimEventTraceEntry> EventTrace { get; set; } = new();
    public List<TimeSeriesPoint> TimeSeries { get; set; } = new();
    public double[] ServerUtilizations { get; set; } = Array.Empty<double>();
    public List<double> StateProbabilitiesEmpirical { get; set; } = new();
    public List<SimPriorityClassStats> PriorityStats { get; set; } = new();
    public List<SimCustomerRow> CustomerRows { get; set; } = new();
    public List<WaitTimeBucket> WaitBuckets { get; set; } = new();
    public List<PeriodBreakdownRow> PeriodBreakdown { get; set; } = new();
    public List<CpLookupRow> CpLookupTable { get; set; } = new();
    public double CpLambda { get; set; }
}

public class MetricConfidenceInterval
{
    public string MetricKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public double Mean { get; set; }
    public double StdDev { get; set; }
    public double Lower95 { get; set; }
    public double Upper95 { get; set; }
    public double? AnalyticalValue { get; set; }
    public double? PercentError =>
        AnalyticalValue.HasValue && Math.Abs(AnalyticalValue.Value) > 1e-9
            ? ((Mean - AnalyticalValue.Value) / AnalyticalValue.Value) * 100.0
            : null;
}

public class SimulationBatchResult
{
    public SimulationConfig Config { get; set; } = new();
    public int ReplicationCount { get; set; }
    public List<SimulationRunResult> Replications { get; set; } = new();
    public SimulationRunResult RepresentativeRun { get; set; } = new();
    public QueuingResult? AnalyticalResult { get; set; }
    public List<MetricConfidenceInterval> SummaryMetrics { get; set; } = new();
    public SimulationMetrics AverageMetrics { get; set; } = new();
    public List<SimPriorityClassStats> PrioritySummary { get; set; } = new();
    public double ElapsedMilliseconds { get; set; }
}

public class SimQueuedCustomerTag
{
    public int CustomerId { get; set; }
    public int PriorityLevel { get; set; }
}

public class LiveSimulationSnapshot
{
    public double Clock { get; set; }
    public int EventsProcessed { get; set; }
    public int TotalArrivals { get; set; }
    public int TotalServed { get; set; }
    public int QueueLength { get; set; }
    public int TotalInSystem { get; set; }
    public bool IsFinished { get; set; }
    public bool IsInWarmUp { get; set; }
    public List<int> QueuedCustomerIds { get; set; } = new();
    public List<SimQueuedCustomerTag> QueuedCustomers { get; set; } = new();
    public List<SimServerSnapshot> Servers { get; set; } = new();
    public SimEventTraceEntry? LastEvent { get; set; }
    public string? NextEventSummary { get; set; }
    public SimulationMetrics CurrentMetrics { get; set; } = new();
    public List<SimEventTraceEntry> RecentTrace { get; set; } = new();
    public List<TimeSeriesPoint> TimeSeries { get; set; } = new();
}

public class SimServerSnapshot
{
    public int ServerNumber { get; set; } // 1-based
    public bool IsBusy { get; set; }
    public int? CustomerId { get; set; }
    public int? CustomerPriorityLevel { get; set; }
    public int CustomersServed { get; set; }
    public double Utilization { get; set; }
}

