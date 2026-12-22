namespace SimulationApp.Models;

public enum OnederlandRideType
{
    Rollercoaster,
    DodgingCar,
    DropTower
}

public enum OnederlandVariableType
{
    InterArrivalGap,
    GroupSize,
    CycleGap,
    BatchSize
}

public enum FitDistributionType
{
    Exponential,
    Normal,
    Uniform,
    Deterministic
}

public class OnederlandDataPoint
{
    public string Session { get; set; } = string.Empty;
    public double Value { get; set; }
    public bool IsPeakSundayEvening { get; set; }
}

public class OnederlandRideDataset
{
    public OnederlandRideType RideType { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int MaxCapacity { get; set; }
    public List<OnederlandDataPoint> InterArrivalGaps { get; set; } = new();
    public List<OnederlandDataPoint> GroupSizes { get; set; } = new();
    public List<OnederlandDataPoint> CycleGaps { get; set; } = new();
    public List<OnederlandDataPoint> BatchSizes { get; set; } = new();

    public List<double> GetValues(OnederlandVariableType variable, bool sundayEveningOnly)
    {
        var source = variable switch
        {
            OnederlandVariableType.InterArrivalGap => InterArrivalGaps,
            OnederlandVariableType.GroupSize => GroupSizes,
            OnederlandVariableType.CycleGap => CycleGaps,
            OnederlandVariableType.BatchSize => BatchSizes,
            _ => InterArrivalGaps
        };

        return source
            .Where(p => !sundayEveningOnly || p.IsPeakSundayEvening)
            .Select(p => p.Value)
            .ToList();
    }
}

public class ChiSquareBinRow
{
    public int BinIndex { get; set; }
    public string Label { get; set; } = string.Empty;
    public double LowerBound { get; set; }
    public double UpperBound { get; set; }
    public double Observed { get; set; }
    public double Probability { get; set; }
    public double Expected { get; set; }
    public double Contribution => Expected > 1e-12 ? Math.Pow(Observed - Expected, 2) / Expected : 0.0;
    public bool WasMerged { get; set; }
}

public class ChiSquareTestResult
{
    public FitDistributionType Distribution { get; set; }
    public string DistributionName { get; set; } = string.Empty;
    public string ParameterSummary { get; set; } = string.Empty;
    public int SampleSize { get; set; }
    public double Mean { get; set; }
    public double StdDev { get; set; }
    public double Variance { get; set; }
    public double CoefficientOfVariation => Mean > 1e-12 ? StdDev / Mean : 0.0;
    public double Min { get; set; }
    public double Max { get; set; }
    public int EstimatedParameters { get; set; }
    public int InitialBinCount { get; set; }
    public int FinalBinCount => Bins.Count;
    public int DegreesOfFreedom { get; set; }
    public double ChiSquareStatistic { get; set; }
    public double? CriticalValue { get; set; }
    public double Alpha { get; set; } = 0.05;
    public bool IsSufficientDf => DegreesOfFreedom >= 1 && CriticalValue.HasValue;
    public bool Accepted => IsSufficientDf && ChiSquareStatistic < CriticalValue!.Value;
    public string Verdict =>
        !IsSufficientDf
            ? "Insufficient df (small n after merging)"
            : Accepted
                ? "Accept H₀ (Good Fit)"
                : "Reject H₀ (Poor Fit)";
    public List<ChiSquareBinRow> Bins { get; set; } = new();
    public string Notes { get; set; } = string.Empty;
}

public class OnederlandSimConfig
{
    public OnederlandRideType RideType { get; set; } = OnederlandRideType.Rollercoaster;
    public bool SundayEveningOnly { get; set; } = false;
    public int MaxCapacity { get; set; } = 16;
    public FitDistributionType ArrivalDistribution { get; set; } = FitDistributionType.Exponential;
    public FitDistributionType CycleDistribution { get; set; } = FitDistributionType.Deterministic;
    public double FixedServiceMinutes { get; set; } = 2.0;
    public bool UseEmpiricalGroupSizes { get; set; } = true;
    public double SimulationHours { get; set; } = 4.0;
    public int Replications { get; set; } = 10;
    public int Seed { get; set; } = 42;
    public double MaxWaitBeforeDispatchMin { get; set; } = 10.0;
}

public class OnederlandCycleRecord
{
    public int CycleNumber { get; set; }
    public double StartTime { get; set; }
    public double EndTime { get; set; }
    public double CycleDuration { get; set; }
    public int BatchLoaded { get; set; }
    public int Capacity { get; set; }
    public int QueueAfterBoarding { get; set; }
    public double FillPercent => Capacity > 0 ? (BatchLoaded / (double)Capacity) * 100.0 : 0.0;
}

public class OnederlandQueuePoint
{
    public double Time { get; set; }
    public int RidersInQueue { get; set; }
    public double RunningAvgWait { get; set; }
}

public class OnederlandRunResult
{
    public int ReplicationIndex { get; set; }
    public int SeedUsed { get; set; }
    public int TotalGroupsArrived { get; set; }
    public int TotalRidersArrived { get; set; }
    public int TotalRidersServed { get; set; }
    public int TotalCycles { get; set; }
    public int RidersRemainingInQueue { get; set; }
    public double AvgBatchSize { get; set; }
    public double AvgFillPercent { get; set; }
    public double AvgWaitPerRiderMin { get; set; }
    public double MaxWaitPerRiderMin { get; set; }
    public double AvgQueueLengthRiders { get; set; }
    public int MaxQueueLengthRiders { get; set; }
    public double RideUtilizationPercent { get; set; }
    public double ThroughputRidersPerHour { get; set; }
    public List<OnederlandCycleRecord> Cycles { get; set; } = new();
    public List<OnederlandQueuePoint> QueueSeries { get; set; } = new();
}

public class OnederlandBatchSummary
{
    public OnederlandSimConfig Config { get; set; } = new();
    public string RideName { get; set; } = string.Empty;
    public double MeanIatMin { get; set; }
    public double MeanGroupSize { get; set; }
    public double MeanCycleMin { get; set; }
    public double AvgRidersServed { get; set; }
    public double AvgCycles { get; set; }
    public double AvgBatchSize { get; set; }
    public double AvgFillPercent { get; set; }
    public double AvgWaitPerRiderMin { get; set; }
    public double WaitCi95Lower { get; set; }
    public double WaitCi95Upper { get; set; }
    public double AvgQueueLengthRiders { get; set; }
    public int MaxQueueLengthRiders { get; set; }
    public double RideUtilizationPercent { get; set; }
    public double ThroughputRidersPerHour { get; set; }
    public OnederlandRunResult RepresentativeRun { get; set; } = new();
    public List<OnederlandRunResult> Replications { get; set; } = new();
}

public static class OnederlandDataCatalog
{
    /// <summary>
    /// Exact cleaned dataset from the University of Karachi CS-575 Onederland workbook.
    /// Session-start placeholder zeros (rows 16, 21, 44, 53, 78, 90 for IAT and 16, 19, 44, 48, 78, 85 for Cycle)
    /// are excluded. Drop Tower row 92 (6:45 -> 6:45, gap = 0) IS a genuine zero-minute arrival and is KEPT.
    /// </summary>
    public static List<OnederlandRideDataset> GetAllRides() => new()
    {
        GetRollercoaster(),
        GetDodgingCar(),
        GetDropTower()
    };

    public static OnederlandRideDataset GetRide(OnederlandRideType type) => type switch
    {
        OnederlandRideType.Rollercoaster => GetRollercoaster(),
        OnederlandRideType.DodgingCar => GetDodgingCar(),
        OnederlandRideType.DropTower => GetDropTower(),
        _ => GetRollercoaster()
    };

    private static OnederlandRideDataset GetRollercoaster() => new()
    {
        RideType = OnederlandRideType.Rollercoaster,
        DisplayName = "Rollercoaster",
        MaxCapacity = 16,
        InterArrivalGaps = new()
        {
            // Weekday (excluding session-start 0 at 5:07)
            P("Weekday", 2, false), P("Weekday", 24, false), P("Weekday", 5, false), P("Weekday", 1, false),
            // Sunday Evening (excluding session-start 0 at 6:43)
            P("Sunday Evening", 8, true), P("Sunday Evening", 7, true), P("Sunday Evening", 5, true), P("Sunday Evening", 2, true),
            P("Sunday Evening", 3, true), P("Sunday Evening", 3, true), P("Sunday Evening", 3, true), P("Sunday Evening", 3, true),
            P("Sunday Evening", 1, true), P("Sunday Evening", 1, true), P("Sunday Evening", 2, true), P("Sunday Evening", 3, true),
            P("Sunday Evening", 3, true), P("Sunday Evening", 1, true), P("Sunday Evening", 3, true), P("Sunday Evening", 1, true)
        },
        GroupSizes = new()
        {
            P("Weekday", 3, false), P("Weekday", 6, false), P("Weekday", 2, false), P("Weekday", 6, false), P("Weekday", 5, false),
            P("Sunday Evening", 7, true), P("Sunday Evening", 4, true), P("Sunday Evening", 3, true), P("Sunday Evening", 8, true),
            P("Sunday Evening", 6, true), P("Sunday Evening", 7, true), P("Sunday Evening", 8, true), P("Sunday Evening", 2, true),
            P("Sunday Evening", 7, true), P("Sunday Evening", 2, true), P("Sunday Evening", 13, true), P("Sunday Evening", 5, true),
            P("Sunday Evening", 10, true), P("Sunday Evening", 3, true), P("Sunday Evening", 13, true), P("Sunday Evening", 6, true),
            P("Sunday Evening", 2, true)
        },
        CycleGaps = new()
        {
            // Weekday (excluding session-start 0 at 5:11)
            P("Weekday", 24, false), P("Weekday", 6, false),
            // Sunday Evening (excluding session-start 0 at 6:48)
            P("Sunday Evening", 5, true), P("Sunday Evening", 7, true), P("Sunday Evening", 6, true), P("Sunday Evening", 6, true),
            P("Sunday Evening", 5, true), P("Sunday Evening", 4, true), P("Sunday Evening", 4, true), P("Sunday Evening", 4, true),
            P("Sunday Evening", 4, true), P("Sunday Evening", 10, true)
        },
        BatchSizes = new()
        {
            P("Weekday", 9, false), P("Weekday", 2, false), P("Weekday", 11, false),
            P("Sunday Evening", 15, true), P("Sunday Evening", 16, true), P("Sunday Evening", 16, true), P("Sunday Evening", 16, true),
            P("Sunday Evening", 15, true), P("Sunday Evening", 15, true), P("Sunday Evening", 15, true), P("Sunday Evening", 15, true),
            P("Sunday Evening", 15, true), P("Sunday Evening", 15, true), P("Sunday Evening", 15, true)
        }
    };

    private static OnederlandRideDataset GetDodgingCar() => new()
    {
        RideType = OnederlandRideType.DodgingCar,
        DisplayName = "Dodging Car",
        MaxCapacity = 11,
        InterArrivalGaps = new()
        {
            // Sunday Night (excluding session-start 0 at 9:19)
            P("Sunday Night", 2, false), P("Sunday Night", 1, false), P("Sunday Night", 2, false), P("Sunday Night", 1, false),
            P("Sunday Night", 1, false), P("Sunday Night", 3, false), P("Sunday Night", 2, false), P("Sunday Night", 1, false),
            // Sunday Evening (excluding session-start 0 at 6:55)
            P("Sunday Evening", 2, true), P("Sunday Evening", 3, true), P("Sunday Evening", 3, true), P("Sunday Evening", 1, true),
            P("Sunday Evening", 1, true), P("Sunday Evening", 4, true), P("Sunday Evening", 2, true), P("Sunday Evening", 2, true),
            P("Sunday Evening", 2, true), P("Sunday Evening", 1, true), P("Sunday Evening", 1, true), P("Sunday Evening", 1, true),
            P("Sunday Evening", 1, true), P("Sunday Evening", 2, true), P("Sunday Evening", 1, true), P("Sunday Evening", 3, true)
        },
        GroupSizes = new()
        {
            P("Sunday Night", 2, false), P("Sunday Night", 5, false), P("Sunday Night", 2, false), P("Sunday Night", 5, false),
            P("Sunday Night", 5, false), P("Sunday Night", 2, false), P("Sunday Night", 4, false), P("Sunday Night", 4, false),
            P("Sunday Night", 5, false),
            P("Sunday Evening", 3, true), P("Sunday Evening", 4, true), P("Sunday Evening", 2, true), P("Sunday Evening", 4, true),
            P("Sunday Evening", 3, true), P("Sunday Evening", 3, true), P("Sunday Evening", 5, true), P("Sunday Evening", 3, true),
            P("Sunday Evening", 2, true), P("Sunday Evening", 3, true), P("Sunday Evening", 2, true), P("Sunday Evening", 5, true),
            P("Sunday Evening", 3, true), P("Sunday Evening", 2, true), P("Sunday Evening", 4, true), P("Sunday Evening", 3, true),
            P("Sunday Evening", 4, true)
        },
        CycleGaps = new()
        {
            // Sunday Night (excluding session-start 0 at 9:23)
            P("Sunday Night", 5, false), P("Sunday Night", 4, false), P("Sunday Night", 3, false),
            // Sunday Evening (excluding session-start 0 at 7:06)
            P("Sunday Evening", 5.1, true), P("Sunday Evening", 6.9, true), P("Sunday Evening", 5.4, true),
            P("Sunday Evening", 4.2, true), P("Sunday Evening", 3.3, true)
        },
        BatchSizes = new()
        {
            P("Sunday Night", 9, false), P("Sunday Night", 7, false), P("Sunday Night", 9, false), P("Sunday Night", 9, false),
            P("Sunday Evening", 11, true), P("Sunday Evening", 9, true), P("Sunday Evening", 11, true),
            P("Sunday Evening", 7, true), P("Sunday Evening", 10, true), P("Sunday Evening", 7, true)
        }
    };

    private static OnederlandRideDataset GetDropTower() => new()
    {
        RideType = OnederlandRideType.DropTower,
        DisplayName = "Drop Tower",
        MaxCapacity = 11,
        InterArrivalGaps = new()
        {
            // Sunday Night (excluding session-start 0 at 9:38)
            P("Sunday Night", 1, false), P("Sunday Night", 6, false), P("Sunday Night", 1, false), P("Sunday Night", 5, false),
            P("Sunday Night", 2, false), P("Sunday Night", 1, false), P("Sunday Night", 1, false), P("Sunday Night", 1, false),
            P("Sunday Night", 1, false), P("Sunday Night", 2, false), P("Sunday Night", 5, false),
            // Sunday Evening (excluding session-start 0 at 6:44; KEEPING genuine 0 at 6:45->6:45)
            P("Sunday Evening", 1, true), P("Sunday Evening", 0, true), P("Sunday Evening", 1, true),
            P("Sunday Evening", 2, true), P("Sunday Evening", 1, true), P("Sunday Evening", 3, true)
        },
        GroupSizes = new()
        {
            P("Sunday Night", 6, false), P("Sunday Night", 2, false), P("Sunday Night", 3, false), P("Sunday Night", 2, false),
            P("Sunday Night", 2, false), P("Sunday Night", 2, false), P("Sunday Night", 3, false), P("Sunday Night", 2, false),
            P("Sunday Night", 3, false), P("Sunday Night", 10, false), P("Sunday Night", 9, false), P("Sunday Night", 8, false),
            P("Sunday Evening", 4, true), P("Sunday Evening", 3, true), P("Sunday Evening", 2, true), P("Sunday Evening", 3, true),
            P("Sunday Evening", 4, true), P("Sunday Evening", 2, true), P("Sunday Evening", 2, true)
        },
        CycleGaps = new()
        {
            // Sunday Night (excluding session-start 0 at 9:40)
            P("Sunday Night", 7, false), P("Sunday Night", 7, false), P("Sunday Night", 3, false),
            P("Sunday Night", 5, false), P("Sunday Night", 6, false), P("Sunday Night", 8, false),
            // Sunday Evening (excluding session-start 0 at 6:50)
            P("Sunday Evening", 4.5, true)
        },
        BatchSizes = new()
        {
            P("Sunday Night", 8, false), P("Sunday Night", 5, false), P("Sunday Night", 4, false), P("Sunday Night", 8, false),
            P("Sunday Night", 10, false), P("Sunday Night", 9, false), P("Sunday Night", 8, false),
            P("Sunday Evening", 9, true), P("Sunday Evening", 11, true)
        }
    };

    private static OnederlandDataPoint P(string session, double value, bool isSundayEvening) =>
        new() { Session = session, Value = value, IsPeakSundayEvening = isSundayEvening };
}

