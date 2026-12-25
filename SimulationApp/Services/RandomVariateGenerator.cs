using SimulationApp.Models;

namespace SimulationApp.Services;

/// <summary>
/// Seeded pseudo-random variate generator supporting all 5 distributions
/// used by QueueSim Studio. All returned durations are in minutes.
/// </summary>
public class RandomVariateGenerator
{
    private readonly Random _rng;
    private bool _hasSpareNormal;
    private double _spareNormal;

    public int Seed { get; }
    public double LastUniform { get; private set; }

    public RandomVariateGenerator(int? seed = null)
    {
        Seed = seed ?? Environment.TickCount;
        _rng = new Random(Seed);
    }

    public double NextUniform01()
    {
        // Avoid exact 0 or 1 so Log(1 - u) never produces Infinity/NaN.
        double u = _rng.NextDouble();
        if (u <= 1e-12) u = 1e-12;
        if (u >= 1.0 - 1e-12) u = 1.0 - 1e-12;
        LastUniform = u;
        return u;
    }

    public double Sample(DistributionBlockData block)
    {
        double ratePerMin = block.GetEffectiveRatePerMin();
        if (ratePerMin <= 0)
            throw new ArgumentException("Effective rate must be greater than zero.", nameof(block));

        double meanMin = 1.0 / ratePerMin;

        return block.DistType switch
        {
            DistributionType.Exponential => SampleExponential(ratePerMin),
            DistributionType.Deterministic => meanMin,
            DistributionType.Uniform => SampleUniform(block.UniformMin, block.UniformMax),
            DistributionType.Normal => SampleNormal(meanMin, Math.Sqrt(Math.Max(0.0, block.GetVarianceMinSquared()))),
            DistributionType.Gamma => SampleGammaByMeanAndShape(meanMin, Math.Max(0.1, block.GammaShapeK)),
            _ => SampleExponential(ratePerMin)
        };
    }

    public double SampleExponential(double ratePerMin)
    {
        if (ratePerMin <= 0)
            throw new ArgumentOutOfRangeException(nameof(ratePerMin), "Rate must be positive.");

        // Uses -ln(R) / rate = -mean * ln(R) so every row matches calculator checks directly.
        double u = NextUniform01();
        return -Math.Log(u) / ratePerMin;
    }

    public double SampleExponentialDirect(double multiplier)
    {
        if (multiplier <= 0)
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Value must be positive.");

        // Uses -value * ln(R) directly as requested for classroom formula checks.
        double u = NextUniform01();
        return -multiplier * Math.Log(u);
    }

    public double SampleUniform(double min, double max)
    {
        if (max <= min)
            throw new ArgumentException("Uniform max must be greater than min.");
        if (min < 0)
            throw new ArgumentException("Uniform min cannot be negative.");

        return min + (max - min) * _rng.NextDouble();
    }

    public double SampleNormal(double mean, double stdDev)
    {
        if (stdDev <= 0)
            return Math.Max(0.0001, mean);

        // Rejection loop to ensure physical non-negative durations (max 100 attempts).
        for (int attempt = 0; attempt < 100; attempt++)
        {
            double z = NextStandardNormal();
            double val = mean + stdDev * z;
            if (val > 0.0001) return val;
        }

        return Math.Max(0.0001, mean * 0.05);
    }

    private double NextStandardNormal()
    {
        if (_hasSpareNormal)
        {
            _hasSpareNormal = false;
            return _spareNormal;
        }

        double u1 = NextUniform01();
        double u2 = NextUniform01();
        double mag = Math.Sqrt(-2.0 * Math.Log(u1));
        _spareNormal = mag * Math.Sin(2.0 * Math.PI * u2);
        _hasSpareNormal = true;
        return mag * Math.Cos(2.0 * Math.PI * u2);
    }

    /// <summary>
    /// Samples Gamma(shape=k, scale=theta) where mean = k * theta = meanMin.
    /// Uses Marsaglia and Tsang's method with Ahrens-Dieter boost for k &lt; 1.
    /// </summary>
    public double SampleGammaByMeanAndShape(double meanMin, double shapeK)
    {
        if (meanMin <= 0)
            throw new ArgumentOutOfRangeException(nameof(meanMin), "Mean must be positive.");
        if (shapeK <= 0)
            throw new ArgumentOutOfRangeException(nameof(shapeK), "Shape k must be positive.");

        double scaleTheta = meanMin / shapeK;
        return SampleGamma(shapeK, scaleTheta);
    }

    public double SampleGamma(double shape, double scale)
    {
        if (shape < 1.0)
        {
            // Boost: Gamma(k) = Gamma(k + 1) * U^(1/k)
            double u = NextUniform01();
            return SampleGamma(shape + 1.0, scale) * Math.Pow(u, 1.0 / shape);
        }

        double d = shape - 1.0 / 3.0;
        double c = 1.0 / Math.Sqrt(9.0 * d);

        while (true)
        {
            double x;
            double v;
            do
            {
                x = NextStandardNormal();
                v = 1.0 + c * x;
            } while (v <= 0.0);

            v = v * v * v;
            double u = NextUniform01();

            if (u < 1.0 - 0.0331 * x * x * x * x)
                return d * v * scale;

            if (Math.Log(u) < 0.5 * x * x + d * (1.0 - v + Math.Log(v)))
                return d * v * scale;
        }
    }
}

