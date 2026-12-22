namespace SimulationApp.Models;

public enum QueuingModelType
{
    MM1, // M/M/1
    MG1, // M/G/1
    GG1, // G/G/1
    MMC, // M/M/c
    MGC, // M/G/c
    GGC  // G/G/c
}

public enum DistributionType
{
    Exponential,
    Deterministic,
    Uniform,
    Normal,
    Gamma
}

public enum RateMeanMode
{
    Rate, // e.g. 5 arrivals per min
    Mean  // e.g. 0.2 min per arrival
}

public enum VariationMode
{
    StandardDeviation,
    Variance
}

public enum QueueDiscipline
{
    WithoutPriorityFIFO,
    WithPriorityNonPreemptive,
    WithPriorityPreemptive
}

public class PriorityClassConfig
{
    public int PriorityLevel { get; set; } = 1; // 1 = Highest
    public string Name { get; set; } = string.Empty;
    public double ArrivalSharePercent { get; set; } = 33.33;
}

public class PriorityClassMetrics
{
    public int PriorityLevel { get; set; }
    public string Name { get; set; } = string.Empty;
    public double ArrivalSharePercent { get; set; }
    public double LambdaK { get; set; }
    public double RhoK { get; set; }
    public double CumulativeRho { get; set; }
    public double LqK { get; set; }
    public double LK { get; set; }
    public double WqK { get; set; }
    public double WK { get; set; }
}

public class DistributionBlockData
{
    public DistributionType DistType { get; set; } = DistributionType.Exponential;
    public RateMeanMode Mode { get; set; } = RateMeanMode.Rate;
    public string Unit { get; set; } = "per min"; // "per min", "per hour", "per sec"
    public double Value { get; set; } = 3.0; // Raw input value

    // Uniform specific
    public double UniformMin { get; set; } = 1.0;
    public double UniformMax { get; set; } = 3.0;

    // Variation for Normal / General
    public VariationMode VarMode { get; set; } = VariationMode.StandardDeviation;
    public double VarValue { get; set; } = 0.5;

    // Gamma specific
    public double GammaShapeK { get; set; } = 2.0;

    /// <summary>
    /// Computes effective rate in per-minute units
    /// </summary>
    public double GetEffectiveRatePerMin()
    {
        if (DistType == DistributionType.Uniform)
        {
            double mean = (UniformMin + UniformMax) / 2.0;
            return mean > 0 ? (1.0 / mean) : 0;
        }

        if (Mode == RateMeanMode.Rate)
        {
            if (Unit.Contains("hour")) return Value / 60.0;
            if (Unit.Contains("sec")) return Value * 60.0;
            return Value;
        }
        else // Mean time per customer
        {
            double meanMin = Unit.Contains("hour") ? (Value * 60.0) : Unit.Contains("sec") ? (Value / 60.0) : Value;
            return meanMin > 0 ? (1.0 / meanMin) : 0;
        }
    }

    /// <summary>
    /// Computes variance of service / inter-arrival time (in minutes^2)
    /// </summary>
    public double GetVarianceMinSquared()
    {
        if (DistType == DistributionType.Exponential)
        {
            double rate = GetEffectiveRatePerMin();
            return rate > 0 ? Math.Pow(1.0 / rate, 2) : 0;
        }

        if (DistType == DistributionType.Deterministic)
        {
            return 0.0;
        }

        if (DistType == DistributionType.Uniform)
        {
            return Math.Pow(UniformMax - UniformMin, 2) / 12.0;
        }

        if (DistType == DistributionType.Normal)
        {
            double sd = VarMode == VariationMode.StandardDeviation ? VarValue : Math.Sqrt(Math.Max(0, VarValue));
            // Adjust sd for unit
            if (Unit.Contains("hour")) sd *= 60.0;
            else if (Unit.Contains("sec")) sd /= 60.0;
            return sd * sd;
        }

        if (DistType == DistributionType.Gamma)
        {
            double rate = GetEffectiveRatePerMin();
            double mean = rate > 0 ? 1.0 / rate : 0;
            double k = Math.Max(0.1, GammaShapeK);
            // In Gamma: Var = mean^2 / k
            return (mean * mean) / k;
        }

        return 0.0;
    }
}

public class DistributionOption
{
    public DistributionType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
    public double CustomVariance { get; set; } = 0.04;
}

public class MetricFilter
{
    public bool ShowRho { get; set; } = true;
    public bool ShowL { get; set; } = true;
    public bool ShowLq { get; set; } = true;
    public bool ShowW { get; set; } = true;
    public bool ShowWq { get; set; } = true;
    public bool ShowP0 { get; set; } = true;
    public bool ShowDistributionChart { get; set; } = true;
    public bool ShowFormulas { get; set; } = true;
}

public class QueuingInput
{
    public QueuingModelType ModelType { get; set; } = QueuingModelType.MM1;

    /// <summary>
    /// Queue discipline: Without Priority (FIFO) or With Priority (Non-Preemptive / Preemptive).
    /// </summary>
    public QueueDiscipline Discipline { get; set; } = QueueDiscipline.WithoutPriorityFIFO;

    /// <summary>
    /// Priority classes used when Discipline != WithoutPriorityFIFO.
    /// Level 1 = Highest priority. Shares are normalized to 100%.
    /// </summary>
    public List<PriorityClassConfig> PriorityClasses { get; set; } = new()
    {
        new PriorityClassConfig { PriorityLevel = 1, Name = "High (VIP)", ArrivalSharePercent = 20 },
        new PriorityClassConfig { PriorityLevel = 2, Name = "Medium", ArrivalSharePercent = 30 },
        new PriorityClassConfig { PriorityLevel = 3, Name = "Low (Regular)", ArrivalSharePercent = 50 }
    };

    /// <summary>
    /// Number of parallel identical servers (c >= 1).
    /// Used for M/M/c, M/G/c, G/G/c. Defaults to 2 when switching to a multi-server model.
    /// </summary>
    public int NumberOfServers { get; set; } = 2;

    public DistributionBlockData ArrivalData { get; set; } = new()
    {
        DistType = DistributionType.Exponential,
        Mode = RateMeanMode.Rate,
        Unit = "per min",
        Value = 3.0
    };

    public DistributionBlockData ServiceData { get; set; } = new()
    {
        DistType = DistributionType.Exponential,
        Mode = RateMeanMode.Rate,
        Unit = "per min",
        Value = 5.0
    };

    /// <summary>
    /// Service distributions available for multi-selection checkmarks
    /// </summary>
    public List<DistributionOption> ServiceDistributions { get; set; } = new()
    {
        new DistributionOption { Type = DistributionType.Exponential, Name = "Exponential (Markovian)", Symbol = "Exp", IsSelected = true },
        new DistributionOption { Type = DistributionType.Deterministic, Name = "Deterministic (Constant)", Symbol = "Det", IsSelected = false },
        new DistributionOption { Type = DistributionType.Uniform, Name = "Uniform U[a,b]", Symbol = "Uni", IsSelected = false },
        new DistributionOption { Type = DistributionType.Normal, Name = "Normal (Gaussian)", Symbol = "Norm", IsSelected = false },
        new DistributionOption { Type = DistributionType.Gamma, Name = "Gamma / Erlang", Symbol = "Gamma", IsSelected = false }
    };

    public MetricFilter Filter { get; set; } = new();
}

public class StateProbability
{
    public int StateN { get; set; }
    public double Probability { get; set; }
    public double CumulativeProbability { get; set; }
}

public class FormulaStep
{
    public string Name { get; set; } = string.Empty;
    public string Formula { get; set; } = string.Empty;
    public string Substitution { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
}

public class DistributionComparisonItem
{
    public string DistributionName { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public double CvSquared { get; set; }
    public double Rho { get; set; }
    public double L { get; set; }
    public double Lq { get; set; }
    public double W { get; set; }
    public double Wq { get; set; }
    public double P0 { get; set; }
}

public class QueuingResult
{
    public QueuingModelType ModelType { get; set; }
    public int NumberOfServers { get; set; } = 1;
    public bool IsStable { get; set; } = true;
    public string? ErrorMessage { get; set; }

    // Rates in standard per-minute
    public double Lambda { get; set; }
    public double Mu { get; set; }
    public double TotalServiceCapacity { get; set; } // c * mu
    public double MeanArrivalMin { get; set; }
    public double MeanServiceMin { get; set; }

    // Core Metrics
    public double Rho { get; set; } // Traffic intensity = lambda / (c * mu)
    public double P0 { get; set; } // Probability all servers idle
    public double PWait { get; set; } // Erlang-C delay probability (probability an arrival must wait in queue)
    public double L { get; set; }
    public double Lq { get; set; }
    public double W { get; set; }
    public double Wq { get; set; }

    // Variation coefficients
    public double CaSquared { get; set; } = 1.0;
    public double CsSquared { get; set; } = 1.0;

    // State Probabilities
    public List<StateProbability> StateProbabilities { get; set; } = new();

    // Step-by-step breakdown
    public List<FormulaStep> CalculationSteps { get; set; } = new();

    // Multi-distribution comparison results
    public List<DistributionComparisonItem> ComparisonResults { get; set; } = new();

    // Priority class analytics (populated when Discipline != WithoutPriorityFIFO)
    public QueueDiscipline Discipline { get; set; } = QueueDiscipline.WithoutPriorityFIFO;
    public List<PriorityClassMetrics> PriorityResults { get; set; } = new();
}
