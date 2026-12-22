using SimulationApp.Models;

namespace SimulationApp.Services;

/// <summary>
/// Bulk-arrival, batch-server discrete-event simulator tailored for the
/// Onederland amusement park rides (Rollercoaster, Dodging Car, Drop Tower).
/// </summary>
public class OnederlandSimulatorService
{
    public OnederlandBatchSummary RunBatch(OnederlandSimConfig config)
    {
        var dataset = OnederlandDataCatalog.GetRide(config.RideType);
        var iatValues = dataset.GetValues(OnederlandVariableType.InterArrivalGap, config.SundayEveningOnly);
        var grpValues = dataset.GetValues(OnederlandVariableType.GroupSize, config.SundayEveningOnly);
        var cycValues = dataset.GetValues(OnederlandVariableType.CycleGap, config.SundayEveningOnly);

        double meanIat = iatValues.Average();
        double sdIat = StdDev(iatValues, meanIat);
        double minIat = iatValues.Min();
        double maxIat = iatValues.Max();

        double meanGrp = grpValues.Average();

        double meanCyc = cycValues.Average();
        double sdCyc = StdDev(cycValues, meanCyc);
        double minCyc = cycValues.Min();
        double maxCyc = cycValues.Max();

        int reps = Math.Clamp(config.Replications, 1, 100);
        int baseSeed = config.Seed;
        var runs = new List<OnederlandRunResult>(reps);

        for (int r = 0; r < reps; r++)
        {
            runs.Add(RunSingleReplication(
                config,
                r + 1,
                baseSeed + r * 977,
                meanIat, sdIat, minIat, maxIat,
                grpValues, meanGrp,
                meanCyc, sdCyc, minCyc, maxCyc));
        }

        double avgWait = runs.Average(r => r.AvgWaitPerRiderMin);
        double waitSd = reps > 1 ? StdDev(runs.Select(r => r.AvgWaitPerRiderMin).ToList(), avgWait) : 0.0;
        double hw = reps > 1 ? 2.262 * (waitSd / Math.Sqrt(reps)) : 0.0;

        return new OnederlandBatchSummary
        {
            Config = config,
            RideName = dataset.DisplayName,
            MeanIatMin = meanIat,
            MeanGroupSize = meanGrp,
            MeanCycleMin = meanCyc,
            AvgRidersServed = runs.Average(r => r.TotalRidersServed),
            AvgCycles = runs.Average(r => r.TotalCycles),
            AvgBatchSize = runs.Average(r => r.AvgBatchSize),
            AvgFillPercent = runs.Average(r => r.AvgFillPercent),
            AvgWaitPerRiderMin = avgWait,
            WaitCi95Lower = Math.Max(0.0, avgWait - hw),
            WaitCi95Upper = avgWait + hw,
            AvgQueueLengthRiders = runs.Average(r => r.AvgQueueLengthRiders),
            MaxQueueLengthRiders = runs.Max(r => r.MaxQueueLengthRiders),
            RideUtilizationPercent = runs.Average(r => r.RideUtilizationPercent),
            ThroughputRidersPerHour = runs.Average(r => r.ThroughputRidersPerHour),
            RepresentativeRun = runs[0],
            Replications = runs
        };
    }

    private static OnederlandRunResult RunSingleReplication(
        OnederlandSimConfig config,
        int repIndex,
        int seed,
        double meanIat, double sdIat, double minIat, double maxIat,
        List<double> grpValues, double meanGrp,
        double meanCyc, double sdCyc, double minCyc, double maxCyc)
    {
        var rng = new RandomVariateGenerator(seed);
        var rand = new Random(seed ^ 0x5F3759DF);

        double maxTime = Math.Max(30.0, config.SimulationHours * 60.0);
        int cap = Math.Max(1, config.MaxCapacity);
        double maxWaitBeforeDispatch = Math.Max(1.0, config.MaxWaitBeforeDispatchMin);

        double nextArrival = SampleFromFit(rng, config.ArrivalDistribution, meanIat, sdIat, minIat, maxIat);
        double nextRideEnd = double.PositiveInfinity;
        bool rideRunning = false;
        double clock = 0.0;

        var queueArrivalTimes = new Queue<double>();
        double areaQueue = 0.0;
        double totalBusyTime = 0.0;
        double sumRiderWait = 0.0;
        double maxRiderWait = 0.0;
        int totalGroups = 0;
        int totalRidersArrived = 0;
        int totalRidersServed = 0;
        int totalCycles = 0;
        int maxQueueLen = 0;

        var cycles = new List<OnederlandCycleRecord>();
        var series = new List<OnederlandQueuePoint>();
        double nextSeriesTime = 0.0;
        double seriesStep = maxTime / 120.0;

        double firstRiderWaitingSince = double.PositiveInfinity;

        while (clock < maxTime)
        {
            double nextDispatchCheck = (!rideRunning && queueArrivalTimes.Count > 0)
                ? firstRiderWaitingSince + maxWaitBeforeDispatch
                : double.PositiveInfinity;

            double nextEvent = Math.Min(nextArrival, Math.Min(nextRideEnd, nextDispatchCheck));
            if (nextEvent > maxTime)
            {
                double dtEnd = maxTime - clock;
                areaQueue += queueArrivalTimes.Count * dtEnd;
                if (rideRunning) totalBusyTime += dtEnd;
                clock = maxTime;
                break;
            }

            double dt = nextEvent - clock;
            if (dt > 0)
            {
                areaQueue += queueArrivalTimes.Count * dt;
                if (rideRunning) totalBusyTime += dt;
            }
            clock = nextEvent;

            if (Math.Abs(clock - nextArrival) < 1e-9)
            {
                // Bulk group arrival
                totalGroups++;
                int groupSize = config.UseEmpiricalGroupSizes
                    ? Math.Max(1, (int)Math.Round(grpValues[rand.Next(grpValues.Count)]))
                    : Math.Max(1, (int)Math.Round(rng.SampleNormal(meanGrp, Math.Sqrt(meanGrp))));

                if (queueArrivalTimes.Count == 0)
                    firstRiderWaitingSince = clock;

                for (int i = 0; i < groupSize; i++)
                    queueArrivalTimes.Enqueue(clock);

                totalRidersArrived += groupSize;
                if (queueArrivalTimes.Count > maxQueueLen)
                    maxQueueLen = queueArrivalTimes.Count;

                nextArrival = clock + SampleFromFit(rng, config.ArrivalDistribution, meanIat, sdIat, minIat, maxIat);
            }
            else if (Math.Abs(clock - nextRideEnd) < 1e-9)
            {
                // Ride cycle finished
                rideRunning = false;
                nextRideEnd = double.PositiveInfinity;
            }

            // Can ride start a new batch now?
            if (!rideRunning && queueArrivalTimes.Count > 0)
            {
                bool isFull = queueArrivalTimes.Count >= cap;
                bool waitedTooLong = (clock - firstRiderWaitingSince) >= maxWaitBeforeDispatch - 1e-9;

                if (isFull || waitedTooLong)
                {
                    int boardCount = Math.Min(cap, queueArrivalTimes.Count);
                    for (int b = 0; b < boardCount; b++)
                    {
                        double arrT = queueArrivalTimes.Dequeue();
                        double wait = Math.Max(0.0, clock - arrT);
                        sumRiderWait += wait;
                        if (wait > maxRiderWait) maxRiderWait = wait;
                    }

                    firstRiderWaitingSince = queueArrivalTimes.Count > 0
                        ? queueArrivalTimes.Peek()
                        : double.PositiveInfinity;

                    double dur = config.CycleDistribution == FitDistributionType.Deterministic
                        ? Math.Max(0.5, config.FixedServiceMinutes)
                        : Math.Max(1.0, SampleFromFit(rng, config.CycleDistribution, meanCyc, sdCyc, minCyc, maxCyc));
                    totalCycles++;
                    totalRidersServed += boardCount;
                    rideRunning = true;
                    nextRideEnd = clock + dur;

                    if (cycles.Count < 200)
                    {
                        cycles.Add(new OnederlandCycleRecord
                        {
                            CycleNumber = totalCycles,
                            StartTime = clock,
                            EndTime = clock + dur,
                            CycleDuration = dur,
                            BatchLoaded = boardCount,
                            Capacity = cap,
                            QueueAfterBoarding = queueArrivalTimes.Count
                        });
                    }
                }
            }

            if (clock >= nextSeriesTime)
            {
                series.Add(new OnederlandQueuePoint
                {
                    Time = clock,
                    RidersInQueue = queueArrivalTimes.Count,
                    RunningAvgWait = totalRidersServed > 0 ? sumRiderWait / totalRidersServed : 0.0
                });
                nextSeriesTime = clock + seriesStep;
            }
        }

        return new OnederlandRunResult
        {
            ReplicationIndex = repIndex,
            SeedUsed = seed,
            TotalGroupsArrived = totalGroups,
            TotalRidersArrived = totalRidersArrived,
            TotalRidersServed = totalRidersServed,
            TotalCycles = totalCycles,
            RidersRemainingInQueue = queueArrivalTimes.Count,
            AvgBatchSize = totalCycles > 0 ? (double)totalRidersServed / totalCycles : 0.0,
            AvgFillPercent = totalCycles > 0 ? ((double)totalRidersServed / (totalCycles * cap)) * 100.0 : 0.0,
            AvgWaitPerRiderMin = totalRidersServed > 0 ? sumRiderWait / totalRidersServed : 0.0,
            MaxWaitPerRiderMin = maxRiderWait,
            AvgQueueLengthRiders = areaQueue / maxTime,
            MaxQueueLengthRiders = maxQueueLen,
            RideUtilizationPercent = (totalBusyTime / maxTime) * 100.0,
            ThroughputRidersPerHour = totalRidersServed / (maxTime / 60.0),
            Cycles = cycles,
            QueueSeries = series
        };
    }

    private static double SampleFromFit(
        RandomVariateGenerator rng,
        FitDistributionType dist,
        double mean, double sd, double min, double max)
    {
        double val = dist switch
        {
            FitDistributionType.Exponential => rng.SampleExponential(1.0 / Math.Max(0.05, mean)),
            FitDistributionType.Normal => rng.SampleNormal(mean, Math.Max(0.05, sd)),
            FitDistributionType.Uniform => rng.SampleUniform(Math.Max(0.0, min), Math.Max(min + 0.1, max)),
            FitDistributionType.Deterministic => Math.Max(0.1, mean),
            _ => rng.SampleExponential(1.0 / Math.Max(0.05, mean))
        };
        return Math.Max(0.1, val);
    }

    private static double StdDev(List<double> values, double mean)
    {
        if (values.Count < 2) return 0.0;
        double sum = values.Sum(v => (v - mean) * (v - mean));
        return Math.Sqrt(Math.Max(0.0, sum / (values.Count - 1)));
    }
}

