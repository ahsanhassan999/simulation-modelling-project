using System.Diagnostics;
using SimulationApp.Models;

namespace SimulationApp.Services;

/// <summary>
/// Stateful discrete-event simulation session using Next-Event Time Advance
/// and a PriorityQueue-backed Future Event List (FEL).
/// </summary>
public class SimulationSession
{
    private readonly SimulationConfig _config;
    private readonly DistributionBlockData _arrivalDist;
    private readonly DistributionBlockData _serviceDist;
    private readonly RandomVariateGenerator _rng;
    private readonly PriorityQueue<SimEvent, (double Time, int Seq)> _fel = new();
    private readonly List<SimCustomer> _queue = new();
    private readonly SimServerState[] _servers;
    private readonly SimEvent?[] _activeDepartures;
    private readonly List<SimEventTraceEntry> _trace = new();
    private readonly List<TimeSeriesPoint> _timeSeries = new();
    private readonly Dictionary<int, double> _stateTimeAccum = new();
    private readonly Dictionary<int, (string Name, int Served, double SumWq, double SumW, double MaxWq, int Preemptions)> _classStats = new();
    private readonly List<SimCustomer> _servedCustomers = new();
    private readonly List<(int Level, string Name, double CumProb)> _priorityCdf = new();
    private readonly Random _priorityRng;

    private int _nextSeq;
    private int _nextCustomerId = 1;
    private int _eventsProcessed;
    private double _clock;
    private double _statsStartTime;
    private bool _warmUpCompleted;
    private bool _finished;

    // Cumulative statistics (reset once when warm-up completes)
    private double _areaQ;
    private double _areaL;
    private double _areaBusy;
    private double _areaEmpty;
    private int _totalArrivals;
    private int _totalServed;
    private int _waitedCustomers;
    private double _sumWaitInQueue;
    private double _sumTimeInSystem;
    private int _maxQueueLength;
    private double _maxWaitInQueue;

    // Sampling stride for time-series chart to keep memory bounded
    private readonly int _tsStride;

    public int ReplicationIndex { get; }
    public int SeedUsed => _rng.Seed;
    public bool IsFinished => _finished;
    public double Clock => _clock;
    public int EventsProcessed => _eventsProcessed;

    public SimulationSession(SimulationConfig config, int replicationIndex = 0, int? overrideSeed = null)
    {
        _config = config;
        ReplicationIndex = replicationIndex;
        _arrivalDist = config.GetEffectiveArrivalDistribution();
        _serviceDist = config.GetEffectiveServiceDistribution();
        _rng = new RandomVariateGenerator(overrideSeed ?? config.Seed);
        _priorityRng = new Random((overrideSeed ?? config.Seed ?? 42) ^ 0x4C1906);

        int c = config.EffectiveServerCount;
        _servers = new SimServerState[c];
        _activeDepartures = new SimEvent?[c];
        for (int i = 0; i < c; i++)
        {
            _servers[i] = new SimServerState { ServerIndex = i };
        }

        BuildPriorityCdf();

        _warmUpCompleted = config.WarmUpMinutes <= 0;
        _statsStartTime = 0.0;

        int estEvents = config.StopMode == SimulationStopMode.ByCustomers
            ? Math.Max(50, config.MaxServedCustomers * 2)
            : Math.Max(50, (int)(config.MaxSimulationTimeMinutes * Math.Max(1.0, _arrivalDist.GetEffectiveRatePerMin()) * 2));
        _tsStride = Math.Max(1, estEvents / Math.Max(20, config.MaxTimeSeriesPoints));

        // Schedule first arrival
        double firstIat = SampleDuration(_arrivalDist);
        ScheduleArrival(_clock + firstIat, firstIat, _rng.LastUniform);
    }

    public bool Step()
    {
        if (_finished || _fel.Count == 0)
        {
            _finished = true;
            return false;
        }

        var ev = _fel.Dequeue();

        // Skip cancelled departure events caused by preemption
        if (ev.IsCancelled)
        {
            return Step();
        }

        // If time-based stop and next event exceeds max time, advance clock to boundary and finalize.
        if (_config.StopMode == SimulationStopMode.ByTime && ev.Time > _config.MaxSimulationTimeMinutes)
        {
            AdvanceClock(_config.MaxSimulationTimeMinutes);
            _finished = true;
            RecordTimeSeriesPoint(force: true);
            return false;
        }

        AdvanceClock(ev.Time);
        _eventsProcessed++;

        string desc;
        int? serverNum = null;

        if (ev.Type == SimEventType.Arrival)
        {
            _totalArrivals++;
            var customer = ev.Customer;
            customer.ArrivalTime = _clock;

            // Schedule next arrival
            double interArrival = SampleDuration(_arrivalDist);
            ScheduleArrival(_clock + interArrival, interArrival, _rng.LastUniform);

            customer.QueueLengthAtArrival = _queue.Count;

            int idleIdx = FindIdleServerIndex();
            if (idleIdx >= 0)
            {
                AssignCustomerToServer(customer, idleIdx, isResume: false);
                serverNum = idleIdx + 1;
                desc = $"C{customer.Id} (P{customer.PriorityLevel}) arrived → entered Server S{serverNum} immediately";
            }
            else if (_config.QueuingInput.Discipline == QueueDiscipline.WithPriorityPreemptive
                     && TryFindPreemptableServer(customer.PriorityLevel, out int preemptIdx))
            {
                var victim = _servers[preemptIdx].CurrentCustomer!;
                // Cancel victim's scheduled departure event
                if (_activeDepartures[preemptIdx] is not null)
                    _activeDepartures[preemptIdx]!.IsCancelled = true;

                double elapsed = Math.Max(0.0, _clock - victim.LastServiceSegmentStart);
                victim.RemainingServiceTime = Math.Max(1e-6, victim.RemainingServiceTime - elapsed);
                victim.PreemptionCount++;
                victim.AssignedServerIndex = null;
                RecordPreemption(victim.PriorityLevel, victim.PriorityName);

                // Put preempted customer back at the front of their priority class
                InsertIntoQueue(victim, frontOfClass: true);

                AssignCustomerToServer(customer, preemptIdx, isResume: false);
                serverNum = preemptIdx + 1;
                desc = $"C{customer.Id} (P{customer.PriorityLevel}) preempted C{victim.Id} (P{victim.PriorityLevel}) on S{serverNum}";
            }
            else
            {
                InsertIntoQueue(customer, frontOfClass: false);
                if (_queue.Count > _maxQueueLength)
                    _maxQueueLength = _queue.Count;
                desc = $"C{customer.Id} (P{customer.PriorityLevel}) arrived → joined queue (len {_queue.Count})";
            }
        }
        else // Departure
        {
            var customer = ev.Customer;
            int sIdx = ev.ServerIndex ?? 0;
            serverNum = sIdx + 1;

            customer.DepartureTime = _clock;
            var server = _servers[sIdx];
            server.CurrentCustomer = null;
            _activeDepartures[sIdx] = null;
            server.CustomersServed++;

            if (customer.CountedInStats || _warmUpCompleted)
            {
                _totalServed++;
                double wq = Math.Max(0.0, customer.WaitInQueue);
                double w = Math.Max(0.0, customer.TimeInSystem);
                _sumWaitInQueue += wq;
                _sumTimeInSystem += w;
                if (wq > 1e-12) _waitedCustomers++;
                if (wq > _maxWaitInQueue) _maxWaitInQueue = wq;
                RecordCustomerCompletion(customer, wq, w);
                if (_servedCustomers.Count < Math.Max(200, _config.MaxTraceEntries))
                    _servedCustomers.Add(customer);
            }

            if (_queue.Count > 0)
            {
                var nextCust = _queue[0];
                _queue.RemoveAt(0);
                AssignCustomerToServer(nextCust, sIdx, isResume: nextCust.HasStartedService);
                desc = nextCust.HasStartedService && nextCust.PreemptionCount > 0
                    ? $"C{customer.Id} (P{customer.PriorityLevel}) departed S{serverNum} → C{nextCust.Id} (P{nextCust.PriorityLevel}) resumed"
                    : $"C{customer.Id} (P{customer.PriorityLevel}) departed S{serverNum} → C{nextCust.Id} (P{nextCust.PriorityLevel}) started";
            }
            else
            {
                desc = $"C{customer.Id} (P{customer.PriorityLevel}) departed S{serverNum} → server now idle";
            }

            if (_config.StopMode == SimulationStopMode.ByCustomers && _totalServed >= _config.MaxServedCustomers)
            {
                _finished = true;
            }
        }

        string nextSummary = GetNextEventSummary();

        if (_trace.Count < _config.MaxTraceEntries)
        {
            int busyNow = CountBusyServers();
            _trace.Add(new SimEventTraceEntry
            {
                EventNumber = _eventsProcessed,
                Clock = _clock,
                EventType = ev.Type,
                CustomerId = ev.Customer.Id,
                PriorityLevel = ev.Customer.PriorityLevel,
                ServerNumber = serverNum,
                QueueLength = _queue.Count,
                BusyServers = busyNow,
                TotalInSystem = _queue.Count + busyNow,
                NextEventSummary = nextSummary,
                Description = desc
            });
        }

        RecordTimeSeriesPoint(force: _finished || _eventsProcessed <= 20);
        return true;
    }

    public SimulationRunResult RunToCompletion()
    {
        // Safety guard against pathological infinite loops
        int maxGuard = _config.StopMode == SimulationStopMode.ByCustomers
            ? Math.Max(5_000, _config.MaxServedCustomers * 10 + 1_000)
            : 1_000_000;

        while (!_finished && _eventsProcessed < maxGuard)
        {
            Step();
        }

        return BuildRunResult();
    }

    public LiveSimulationSnapshot GetSnapshot(int recentTraceCount = 30)
    {
        int busyNow = CountBusyServers();
        var metrics = BuildMetrics();

        var serverSnaps = new List<SimServerSnapshot>(_servers.Length);
        double obsTime = Math.Max(1e-9, metrics.ObservationTime);
        foreach (var s in _servers)
        {
            serverSnaps.Add(new SimServerSnapshot
            {
                ServerNumber = s.ServerIndex + 1,
                IsBusy = s.IsBusy,
                CustomerId = s.CurrentCustomer?.Id,
                CustomerPriorityLevel = s.CurrentCustomer?.PriorityLevel,
                CustomersServed = s.CustomersServed,
                Utilization = Math.Clamp(s.TotalBusyTime / obsTime, 0.0, 1.0)
            });
        }

        int take = Math.Min(recentTraceCount, _trace.Count);
        var recent = take > 0
            ? _trace.Skip(_trace.Count - take).Reverse().ToList()
            : new List<SimEventTraceEntry>();

        return new LiveSimulationSnapshot
        {
            Clock = _clock,
            EventsProcessed = _eventsProcessed,
            TotalArrivals = _totalArrivals,
            TotalServed = _totalServed,
            QueueLength = _queue.Count,
            TotalInSystem = _queue.Count + busyNow,
            IsFinished = _finished,
            IsInWarmUp = !_warmUpCompleted,
            QueuedCustomerIds = _queue.Select(c => c.Id).ToList(),
            QueuedCustomers = _queue.Select(c => new SimQueuedCustomerTag { CustomerId = c.Id, PriorityLevel = c.PriorityLevel }).ToList(),
            Servers = serverSnaps,
            LastEvent = _trace.LastOrDefault(),
            NextEventSummary = GetNextEventSummary(),
            CurrentMetrics = metrics,
            RecentTrace = recent,
            TimeSeries = _timeSeries.ToList()
        };
    }

    public SimulationRunResult BuildRunResult()
    {
        var metrics = BuildMetrics();
        double obsTime = Math.Max(1e-9, metrics.ObservationTime);

        var utils = _servers.Select(s => Math.Clamp(s.TotalBusyTime / obsTime, 0.0, 1.0)).ToArray();

        int maxState = _stateTimeAccum.Count > 0 ? Math.Min(20, _stateTimeAccum.Keys.Max()) : 0;
        var probs = new List<double>();
        for (int n = 0; n <= maxState; n++)
        {
            double t = _stateTimeAccum.TryGetValue(n, out var acc) ? acc : 0.0;
            probs.Add(t / obsTime);
        }

        var customerRows = _servedCustomers
            .OrderBy(c => c.Id)
            .Select((c, idx) => new SimCustomerRow
            {
                CustomerNumber = idx,
                PriorityLevel = c.PriorityLevel,
                RandomArrival = c.RandomArrival,
                RandomService = c.RandomService,
                InterArrival = c.InterArrivalTime,
                ArrivalTime = c.ArrivalTime,
                ServiceTime = c.ServiceDuration,
                ServiceStart = c.ServiceStartTime,
                ServiceEnd = c.DepartureTime,
                WaitingTime = Math.Max(0.0, c.WaitInQueue),
                ResponseTime = Math.Max(0.0, c.ResponseTime),
                TurnaroundTime = Math.Max(0.0, c.TimeInSystem),
                QueueLength = c.QueueLengthAtArrival,
                ServerNumber = (c.AssignedServerIndex ?? 0) + 1
            })
            .ToList();

        var cpLambda = _arrivalDist.GetEffectiveRatePerMin();
        var cpTable = BuildPoissonCpLookupTable(cpLambda);

        return new SimulationRunResult
        {
            ReplicationIndex = ReplicationIndex,
            SeedUsed = SeedUsed,
            Metrics = metrics,
            EventTrace = _trace.ToList(),
            TimeSeries = _timeSeries.ToList(),
            ServerUtilizations = utils,
            StateProbabilitiesEmpirical = probs,
            PriorityStats = BuildPriorityStats(),
            CustomerRows = customerRows,
            WaitBuckets = BuildWaitBuckets(customerRows),
            PeriodBreakdown = BuildPeriodBreakdown(customerRows, metrics.TotalClockTime, _servers.Length),
            CpLookupTable = cpTable,
            CpLambda = cpLambda
        };
    }

    /// <summary>
    /// Builds the cumulative probability (CP) lookup table for Poisson(lambda)
    /// from k = 0 until CP rounds to 1.0000 (CP >= 0.99995).
    /// </summary>
    public static List<CpLookupRow> BuildPoissonCpLookupTable(double lambda, int maxRows = 200)
    {
        var table = new List<CpLookupRow>();
        if (lambda <= 0 || double.IsNaN(lambda) || double.IsInfinity(lambda))
            return table;

        double cp = 0.0;
        double prevCp = 0.0;
        // Start with k = 0: P(0) = e^(-lambda); use recurrence P(k) = P(k-1) * lambda / k to avoid overflow.
        double p = Math.Exp(-lambda);

        for (int k = 0; k < maxRows; k++)
        {
            if (k > 0)
            {
                p = p * (lambda / k);
            }

            cp = Math.Min(1.0, cp + p);
            bool reachedOne = Math.Round(cp, 4) >= 1.0;

            table.Add(new CpLookupRow
            {
                K = k,
                Probability = p,
                CumulativeProbability = reachedOne ? 1.0 : cp,
                RangeStart = prevCp,
                RangeEnd = reachedOne ? 1.0 : cp
            });

            prevCp = cp;
            if (reachedOne)
                break;
        }

        return table;
    }

    private void AdvanceClock(double newTime)
    {
        if (!_warmUpCompleted && newTime >= _config.WarmUpMinutes)
        {
            // Advance up to warm-up cutoff, then reset accumulators cleanly
            double warmTarget = _config.WarmUpMinutes;
            _clock = warmTarget;
            ResetStatisticsAfterWarmUp(warmTarget);
        }

        double dt = newTime - _clock;
        if (dt > 0)
        {
            int qLen = _queue.Count;
            int busy = CountBusyServers();
            int totalInSys = qLen + busy;

            _areaQ += qLen * dt;
            _areaL += totalInSys * dt;
            _areaBusy += busy * dt;
            if (totalInSys == 0) _areaEmpty += dt;

            for (int i = 0; i < _servers.Length; i++)
            {
                if (_servers[i].IsBusy)
                    _servers[i].TotalBusyTime += dt;
            }

            if (_stateTimeAccum.TryGetValue(totalInSys, out var existing))
                _stateTimeAccum[totalInSys] = existing + dt;
            else
                _stateTimeAccum[totalInSys] = dt;
        }

        _clock = newTime;
    }

    private void ResetStatisticsAfterWarmUp(double warmTarget)
    {
        _warmUpCompleted = true;
        _statsStartTime = warmTarget;
        _areaQ = 0.0;
        _areaL = 0.0;
        _areaBusy = 0.0;
        _areaEmpty = 0.0;
        _totalArrivals = 0;
        _totalServed = 0;
        _waitedCustomers = 0;
        _sumWaitInQueue = 0.0;
        _sumTimeInSystem = 0.0;
        _maxQueueLength = _queue.Count;
        _maxWaitInQueue = 0.0;
        _stateTimeAccum.Clear();
        _classStats.Clear();
        _servedCustomers.Clear();

        foreach (var s in _servers)
        {
            s.TotalBusyTime = 0.0;
            s.CustomersServed = 0;
        }
    }

    private double SampleDuration(DistributionBlockData block)
    {
        if (_config.UseDirectRateFormula
            && block.DistType == DistributionType.Exponential
            && block.Mode == RateMeanMode.Rate)
        {
            return _rng.SampleExponentialDirect(block.Value);
        }

        return _rng.Sample(block);
    }

    private void ScheduleArrival(double time, double interArrival, double randU)
    {
        var (pLevel, pName) = SamplePriorityClass();
        var customer = new SimCustomer
        {
            Id = _nextCustomerId++,
            PriorityLevel = pLevel,
            PriorityName = pName,
            InterArrivalTime = interArrival,
            RandomArrival = randU,
            ArrivalTime = time,
            CountedInStats = _warmUpCompleted
        };

        int seq = _nextSeq++;
        _fel.Enqueue(new SimEvent
        {
            SequenceId = seq,
            Type = SimEventType.Arrival,
            Time = time,
            Customer = customer
        }, (time, seq));
    }

    private void AssignCustomerToServer(SimCustomer customer, int serverIdx, bool isResume)
    {
        double runDuration;
        if (isResume && customer.HasStartedService)
        {
            runDuration = Math.Max(1e-6, customer.RemainingServiceTime);
            // Accumulate wait incurred while preempted in queue
            customer.TotalWaitInQueue += Math.Max(0.0, _clock - (customer.LastServiceSegmentStart + (customer.ServiceDuration - customer.RemainingServiceTime)));
        }
        else
        {
            double serviceTime = SampleDuration(_serviceDist);
            customer.RandomService = _rng.LastUniform;
            customer.ServiceStartTime = _clock;
            customer.ServiceDuration = serviceTime;
            customer.RemainingServiceTime = serviceTime;
            customer.TotalWaitInQueue = Math.Max(0.0, _clock - customer.ArrivalTime);
            customer.HasStartedService = true;
            runDuration = serviceTime;
        }

        customer.LastServiceSegmentStart = _clock;
        customer.AssignedServerIndex = serverIdx;
        if (_warmUpCompleted) customer.CountedInStats = true;

        var server = _servers[serverIdx];
        server.CurrentCustomer = customer;

        double depTime = _clock + runDuration;
        int seq = _nextSeq++;
        var depEvent = new SimEvent
        {
            SequenceId = seq,
            Type = SimEventType.Departure,
            Time = depTime,
            Customer = customer,
            ServerIndex = serverIdx
        };
        _activeDepartures[serverIdx] = depEvent;
        _fel.Enqueue(depEvent, (depTime, seq));
    }

    private void InsertIntoQueue(SimCustomer customer, bool frontOfClass)
    {
        if (_config.QueuingInput.Discipline == QueueDiscipline.WithoutPriorityFIFO)
        {
            _queue.Add(customer);
            return;
        }

        int insertIdx = _queue.Count;
        for (int i = 0; i < _queue.Count; i++)
        {
            if (frontOfClass && _queue[i].PriorityLevel >= customer.PriorityLevel)
            {
                insertIdx = i;
                break;
            }
            if (!frontOfClass && _queue[i].PriorityLevel > customer.PriorityLevel)
            {
                insertIdx = i;
                break;
            }
        }
        _queue.Insert(insertIdx, customer);
    }

    private bool TryFindPreemptableServer(int arrivingPriority, out int serverIndex)
    {
        int worstPriority = arrivingPriority;
        int worstIdx = -1;
        for (int i = 0; i < _servers.Length; i++)
        {
            var cur = _servers[i].CurrentCustomer;
            if (cur is not null && cur.PriorityLevel > worstPriority)
            {
                worstPriority = cur.PriorityLevel;
                worstIdx = i;
            }
        }
        serverIndex = worstIdx;
        return worstIdx >= 0;
    }

    private void BuildPriorityCdf()
    {
        _priorityCdf.Clear();
        if (_config.QueuingInput.Discipline == QueueDiscipline.WithoutPriorityFIFO)
        {
            _priorityCdf.Add((1, "Standard (FIFO)", 1.0));
            return;
        }

        var classes = _config.QueuingInput.PriorityClasses
            .Where(c => c.ArrivalSharePercent > 0)
            .OrderBy(c => c.PriorityLevel)
            .ToList();
        double total = classes.Sum(c => c.ArrivalSharePercent);
        if (classes.Count == 0 || total <= 0)
        {
            _priorityCdf.Add((1, "Standard (FIFO)", 1.0));
            return;
        }

        double cum = 0.0;
        foreach (var cls in classes)
        {
            cum += cls.ArrivalSharePercent / total;
            _priorityCdf.Add((cls.PriorityLevel, cls.Name, cum));
        }
        var last = _priorityCdf[^1];
        _priorityCdf[^1] = (last.Level, last.Name, 1.0);
    }

    private (int Level, string Name) SamplePriorityClass()
    {
        if (_priorityCdf.Count == 1) return (_priorityCdf[0].Level, _priorityCdf[0].Name);
        double u = _priorityRng.NextDouble();
        foreach (var item in _priorityCdf)
        {
            if (u <= item.CumProb) return (item.Level, item.Name);
        }
        return (_priorityCdf[^1].Level, _priorityCdf[^1].Name);
    }

    private void RecordCustomerCompletion(SimCustomer c, double wq, double w)
    {
        if (_classStats.TryGetValue(c.PriorityLevel, out var st))
        {
            _classStats[c.PriorityLevel] = (
                st.Name,
                st.Served + 1,
                st.SumWq + wq,
                st.SumW + w,
                Math.Max(st.MaxWq, wq),
                st.Preemptions
            );
        }
        else
        {
            _classStats[c.PriorityLevel] = (c.PriorityName, 1, wq, w, wq, 0);
        }
    }

    private void RecordPreemption(int level, string name)
    {
        if (_classStats.TryGetValue(level, out var st))
        {
            _classStats[level] = (st.Name, st.Served, st.SumWq, st.SumW, st.MaxWq, st.Preemptions + 1);
        }
        else
        {
            _classStats[level] = (name, 0, 0, 0, 0, 1);
        }
    }

    private List<SimPriorityClassStats> BuildPriorityStats()
    {
        return _classStats
            .OrderBy(kv => kv.Key)
            .Select(kv => new SimPriorityClassStats
            {
                PriorityLevel = kv.Key,
                Name = kv.Value.Name,
                ServedCount = kv.Value.Served,
                AvgWq = kv.Value.Served > 0 ? kv.Value.SumWq / kv.Value.Served : 0.0,
                AvgW = kv.Value.Served > 0 ? kv.Value.SumW / kv.Value.Served : 0.0,
                MaxWq = kv.Value.MaxWq,
                Preemptions = kv.Value.Preemptions
            })
            .ToList();
    }

    private static List<WaitTimeBucket> BuildWaitBuckets(List<SimCustomerRow> rows)
    {
        int total = rows.Count;
        var defs = new (string Label, Func<double, bool> Match)[]
        {
            ("0 – 1 min", w => w < 1.0),
            ("1 – 2 min", w => w >= 1.0 && w < 2.0),
            ("2 – 5 min", w => w >= 2.0 && w < 5.0),
            ("5 – 10 min", w => w >= 5.0 && w < 10.0),
            ("10+ min", w => w >= 10.0)
        };

        return defs.Select(d =>
        {
            int count = rows.Count(r => d.Match(r.WaitingTime));
            return new WaitTimeBucket
            {
                Label = d.Label,
                Count = count,
                Percentage = total > 0 ? (count * 100.0) / total : 0.0
            };
        }).ToList();
    }

    private static List<PeriodBreakdownRow> BuildPeriodBreakdown(
        List<SimCustomerRow> rows,
        double totalClockTime,
        int serverCount)
    {
        double horizon = Math.Max(60.0, totalClockTime);
        double periodLen = horizon <= 120.0 ? 20.0 : 60.0;
        int numPeriods = Math.Clamp((int)Math.Ceiling(horizon / periodLen), 1, 12);

        var result = new List<PeriodBreakdownRow>(numPeriods);
        for (int p = 0; p < numPeriods; p++)
        {
            double start = p * periodLen;
            double end = start + periodLen;

            var arrived = rows.Where(r => r.ArrivalTime >= start && r.ArrivalTime < end).ToList();
            var departed = rows.Where(r => r.ServiceEnd >= start && r.ServiceEnd < end).ToList();

            double busyOverlap = 0.0;
            foreach (var r in rows)
            {
                double ovStart = Math.Max(start, r.ServiceStart);
                double ovEnd = Math.Min(end, r.ServiceEnd);
                if (ovEnd > ovStart) busyOverlap += ovEnd - ovStart;
            }

            result.Add(new PeriodBreakdownRow
            {
                PeriodLabel = $"Period {p + 1} ({start:0}–{end:0} min)",
                Arrivals = arrived.Count,
                Departures = departed.Count,
                AvgWait = arrived.Count > 0 ? arrived.Average(r => r.WaitingTime) : 0.0,
                PeakQueue = arrived.Count > 0 ? arrived.Max(r => r.QueueLength) : 0,
                ServerUtilPercent = Math.Clamp((busyOverlap / (serverCount * periodLen)) * 100.0, 0.0, 100.0)
            });
        }
        return result;
    }

    private int FindIdleServerIndex()
    {
        for (int i = 0; i < _servers.Length; i++)
        {
            if (!_servers[i].IsBusy) return i;
        }
        return -1;
    }

    private int CountBusyServers()
    {
        int count = 0;
        for (int i = 0; i < _servers.Length; i++)
        {
            if (_servers[i].IsBusy) count++;
        }
        return count;
    }

    private string GetNextEventSummary()
    {
        if (_fel.Count == 0) return "None";
        var next = _fel.Peek();
        string typeStr = next.Type == SimEventType.Arrival ? "Arr" : "Dep";
        return $"{typeStr} C{next.Customer.Id} @ {next.Time:F2}m";
    }

    private void RecordTimeSeriesPoint(bool force = false)
    {
        if (!force && (_eventsProcessed % _tsStride != 0))
            return;

        if (_timeSeries.Count >= _config.MaxTimeSeriesPoints * 2 && !force)
            return;

        int busy = CountBusyServers();
        double runningWq = _totalServed > 0 ? _sumWaitInQueue / _totalServed : 0.0;

        _timeSeries.Add(new TimeSeriesPoint
        {
            Time = _clock,
            QueueLength = _queue.Count,
            SystemLength = _queue.Count + busy,
            BusyServers = busy,
            RunningWq = runningWq
        });
    }

    private SimulationMetrics BuildMetrics()
    {
        double obsTime = Math.Max(0.0, _clock - _statsStartTime);
        int c = _servers.Length;
        double safeObs = obsTime > 1e-9 ? obsTime : 1.0;

        return new SimulationMetrics
        {
            Rho = obsTime > 1e-9 ? _areaBusy / (c * safeObs) : 0.0,
            P0 = obsTime > 1e-9 ? _areaEmpty / safeObs : 1.0,
            PWait = _totalServed > 0 ? (double)_waitedCustomers / _totalServed : 0.0,
            L = obsTime > 1e-9 ? _areaL / safeObs : 0.0,
            Lq = obsTime > 1e-9 ? _areaQ / safeObs : 0.0,
            W = _totalServed > 0 ? _sumTimeInSystem / _totalServed : 0.0,
            Wq = _totalServed > 0 ? _sumWaitInQueue / _totalServed : 0.0,
            TotalArrivals = _totalArrivals,
            TotalServed = _totalServed,
            WaitedCustomers = _waitedCustomers,
            RemainingInQueue = _queue.Count,
            RemainingInServers = CountBusyServers(),
            ObservationTime = obsTime,
            TotalClockTime = _clock,
            MaxQueueLength = _maxQueueLength,
            MaxWaitInQueue = _maxWaitInQueue,
            ThroughputPerMin = obsTime > 1e-9 ? _totalServed / safeObs : 0.0
        };
    }
}

/// <summary>
/// Orchestrates single-run interactive sessions and multi-replication Monte Carlo batches
/// with 95% Student-t confidence intervals and analytical comparisons.
/// </summary>
public class DiscreteEventSimulatorService
{
    private readonly QueuingCalculatorService _calcService;

    public DiscreteEventSimulatorService(QueuingCalculatorService calcService)
    {
        _calcService = calcService;
    }

    public SimulationSession CreateSession(SimulationConfig config, int replicationIndex = 0, int? overrideSeed = null)
    {
        return new SimulationSession(config, replicationIndex, overrideSeed);
    }

    public SimulationBatchResult RunBatch(SimulationConfig config)
    {
        var sw = Stopwatch.StartNew();
        int reps = Math.Clamp(config.Replications, 1, 100);
        int baseSeed = config.Seed ?? Environment.TickCount;

        var runs = new List<SimulationRunResult>(reps);
        for (int r = 0; r < reps; r++)
        {
            var session = new SimulationSession(config, replicationIndex: r + 1, overrideSeed: baseSeed + r * 997);
            runs.Add(session.RunToCompletion());
        }

        sw.Stop();
        return BuildBatchResult(config, runs, sw.Elapsed.TotalMilliseconds);
    }

    public async Task<SimulationBatchResult> RunBatchAsync(SimulationConfig config, IProgress<int>? progress = null)
    {
        var sw = Stopwatch.StartNew();
        int reps = Math.Clamp(config.Replications, 1, 100);
        int baseSeed = config.Seed ?? Environment.TickCount;

        var runs = new List<SimulationRunResult>(reps);
        for (int r = 0; r < reps; r++)
        {
            var session = new SimulationSession(config, replicationIndex: r + 1, overrideSeed: baseSeed + r * 997);
            runs.Add(session.RunToCompletion());
            progress?.Report((int)(((r + 1) / (double)reps) * 100));
            await Task.Yield();
        }

        sw.Stop();
        return BuildBatchResult(config, runs, sw.Elapsed.TotalMilliseconds);
    }

    private SimulationBatchResult BuildBatchResult(SimulationConfig config, List<SimulationRunResult> runs, double elapsedMs)
    {
        QueuingResult? analytical = null;
        try
        {
            var res = _calcService.Calculate(config.QueuingInput);
            analytical = res;
        }
        catch
        {
            // Leave analytical null if input is invalid for closed-form evaluation
        }

        bool hasStableAnalytical = analytical is { IsStable: true };
        bool isMultiServer = config.EffectiveServerCount > 1;

        var summary = new List<MetricConfidenceInterval>
        {
            ComputeCI("rho", "Utilization (ρ)", "", runs.Select(r => r.Metrics.Rho),
                hasStableAnalytical ? analytical!.Rho : null),
            ComputeCI("p0", "Idle Probability (P₀)", "", runs.Select(r => r.Metrics.P0),
                hasStableAnalytical ? analytical!.P0 : null),
            ComputeCI("pwait", "Delay Probability P(Wait > 0)", "", runs.Select(r => r.Metrics.PWait),
                hasStableAnalytical ? (isMultiServer ? analytical!.PWait : analytical!.Rho) : null),
            ComputeCI("l", "Avg in System (L)", "cust", runs.Select(r => r.Metrics.L),
                hasStableAnalytical ? analytical!.L : null),
            ComputeCI("lq", "Avg in Queue (Lq)", "cust", runs.Select(r => r.Metrics.Lq),
                hasStableAnalytical ? analytical!.Lq : null),
            ComputeCI("w", "Time in System (W)", "min", runs.Select(r => r.Metrics.W),
                hasStableAnalytical ? analytical!.W : null),
            ComputeCI("wq", "Wait in Queue (Wq)", "min", runs.Select(r => r.Metrics.Wq),
                hasStableAnalytical ? analytical!.Wq : null)
        };

        var avgMetrics = new SimulationMetrics
        {
            Rho = runs.Average(r => r.Metrics.Rho),
            P0 = runs.Average(r => r.Metrics.P0),
            PWait = runs.Average(r => r.Metrics.PWait),
            L = runs.Average(r => r.Metrics.L),
            Lq = runs.Average(r => r.Metrics.Lq),
            W = runs.Average(r => r.Metrics.W),
            Wq = runs.Average(r => r.Metrics.Wq),
            TotalArrivals = (int)Math.Round(runs.Average(r => r.Metrics.TotalArrivals)),
            TotalServed = (int)Math.Round(runs.Average(r => r.Metrics.TotalServed)),
            WaitedCustomers = (int)Math.Round(runs.Average(r => r.Metrics.WaitedCustomers)),
            ObservationTime = runs.Average(r => r.Metrics.ObservationTime),
            TotalClockTime = runs.Average(r => r.Metrics.TotalClockTime),
            MaxQueueLength = runs.Max(r => r.Metrics.MaxQueueLength),
            MaxWaitInQueue = runs.Max(r => r.Metrics.MaxWaitInQueue),
            ThroughputPerMin = runs.Average(r => r.Metrics.ThroughputPerMin)
        };

        var prioritySummary = new List<SimPriorityClassStats>();
        if (config.QueuingInput.Discipline != QueueDiscipline.WithoutPriorityFIFO)
        {
            var levels = runs.SelectMany(r => r.PriorityStats.Select(p => p.PriorityLevel)).Distinct().OrderBy(l => l);
            foreach (var lvl in levels)
            {
                var samples = runs
                    .SelectMany(r => r.PriorityStats.Where(p => p.PriorityLevel == lvl))
                    .ToList();
                var anaCls = hasStableAnalytical
                    ? analytical!.PriorityResults.FirstOrDefault(p => p.PriorityLevel == lvl)
                    : null;

                prioritySummary.Add(new SimPriorityClassStats
                {
                    PriorityLevel = lvl,
                    Name = samples[0].Name,
                    ServedCount = (int)Math.Round(samples.Average(s => s.ServedCount)),
                    AvgWq = samples.Average(s => s.AvgWq),
                    AvgW = samples.Average(s => s.AvgW),
                    MaxWq = samples.Max(s => s.MaxWq),
                    Preemptions = (int)Math.Round(samples.Average(s => s.Preemptions)),
                    AnalyticalWq = anaCls?.WqK,
                    AnalyticalW = anaCls?.WK
                });
            }
        }

        return new SimulationBatchResult
        {
            Config = config,
            ReplicationCount = runs.Count,
            Replications = runs,
            RepresentativeRun = runs[0],
            AnalyticalResult = analytical,
            SummaryMetrics = summary,
            AverageMetrics = avgMetrics,
            PrioritySummary = prioritySummary,
            ElapsedMilliseconds = elapsedMs
        };
    }

    private static MetricConfidenceInterval ComputeCI(
        string key,
        string label,
        string unit,
        IEnumerable<double> values,
        double? analyticalValue)
    {
        var list = values.ToList();
        int n = list.Count;
        double mean = n > 0 ? list.Average() : 0.0;
        double variance = n > 1 ? list.Sum(v => (v - mean) * (v - mean)) / (n - 1) : 0.0;
        double stdDev = Math.Sqrt(Math.Max(0.0, variance));

        double halfWidth = 0.0;
        if (n > 1)
        {
            double tCrit = GetTCritical95(n - 1);
            halfWidth = tCrit * (stdDev / Math.Sqrt(n));
        }

        return new MetricConfidenceInterval
        {
            MetricKey = key,
            Label = label,
            Unit = unit,
            Mean = mean,
            StdDev = stdDev,
            Lower95 = Math.Max(0.0, mean - halfWidth),
            Upper95 = mean + halfWidth,
            AnalyticalValue = analyticalValue
        };
    }

    /// <summary>
    /// Two-tailed 95% Student-t critical values (alpha = 0.05).
    /// </summary>
    private static double GetTCritical95(int df) => df switch
    {
        1 => 12.706,
        2 => 4.303,
        3 => 3.182,
        4 => 2.776,
        5 => 2.571,
        6 => 2.447,
        7 => 2.365,
        8 => 2.306,
        9 => 2.262,
        10 => 2.228,
        11 => 2.201,
        12 => 2.179,
        13 => 2.160,
        14 => 2.145,
        15 => 2.131,
        <= 20 => 2.086,
        <= 25 => 2.060,
        <= 30 => 2.042,
        _ => 1.960
    };
}

