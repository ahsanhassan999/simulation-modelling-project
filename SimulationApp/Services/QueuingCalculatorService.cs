using SimulationApp.Models;

namespace SimulationApp.Services;

public class QueuingCalculatorService
{
    public QueuingResult Calculate(QueuingInput input)
    {
        double lambda = input.ArrivalData.GetEffectiveRatePerMin();
        double mu = input.ServiceData.GetEffectiveRatePerMin();

        if (lambda <= 0)
        {
            return new QueuingResult
            {
                ModelType = input.ModelType,
                IsStable = false,
                ErrorMessage = "Arrival rate (λ) or mean must be greater than 0."
            };
        }

        if (mu <= 0)
        {
            return new QueuingResult
            {
                ModelType = input.ModelType,
                IsStable = false,
                ErrorMessage = "Service rate (μ) or mean must be greater than 0."
            };
        }

        var result = input.ModelType switch
        {
            QueuingModelType.MM1 => CalculateMM1(input, lambda, mu),
            QueuingModelType.MG1 => CalculateMG1(input, lambda, mu),
            QueuingModelType.GG1 => CalculateGG1(input, lambda, mu),
            QueuingModelType.MMC => CalculateMMC(input, lambda, mu),
            QueuingModelType.MGC => CalculateMGC(input, lambda, mu),
            QueuingModelType.GGC => CalculateGGC(input, lambda, mu),
            _ => throw new ArgumentOutOfRangeException(nameof(input.ModelType), "Unsupported model.")
        };

        result.Discipline = input.Discipline;
        if (result.IsStable && input.Discipline != QueueDiscipline.WithoutPriorityFIFO)
        {
            ComputePriorityBreakdown(input, result);
        }

        return result;
    }

    private static void ComputePriorityBreakdown(QueuingInput input, QueuingResult result)
    {
        var classes = input.PriorityClasses
            .Where(c => c.ArrivalSharePercent > 0)
            .OrderBy(c => c.PriorityLevel)
            .ToList();

        if (classes.Count == 0) return;

        double totalShare = classes.Sum(c => c.ArrivalSharePercent);
        if (totalShare <= 0) return;

        int cServers = Math.Max(1, result.NumberOfServers);
        double cap = cServers * result.Mu;
        double ms = 1.0 / result.Mu;
        double rho = result.Rho;

        // Effective residual work W0 matched to baseline FIFO Wq via conservation law:
        // W0 = Wq_FIFO * (1 - rho).
        // For M/M/1: Wq_FIFO = rho / (mu - lambda) => W0 = rho / mu = lambda / mu^2 (exact Cobham W0!).
        double w0 = result.Wq * (1.0 - rho);

        double prevSigma = 0.0;
        double weightedWq = 0.0;
        double weightedW = 0.0;
        double totalLq = 0.0;
        double totalL = 0.0;

        result.PriorityResults.Clear();

        foreach (var cls in classes)
        {
            double frac = cls.ArrivalSharePercent / totalShare;
            double lambdaK = result.Lambda * frac;
            double rhoK = lambdaK / cap;
            double sigmaK = Math.Min(0.999999, prevSigma + rhoK);

            double wqK;
            if (input.Discipline == QueueDiscipline.WithPriorityNonPreemptive)
            {
                // Cobham's non-preemptive priority formula:
                // Wq_k = W0 / ((1 - sigma_{k-1}) * (1 - sigma_k))
                wqK = w0 / ((1.0 - prevSigma) * (1.0 - sigmaK));
            }
            else
            {
                // Preemptive-resume priority formula:
                // Class k only experiences work from classes 1..k (scaled from baseline FIFO W0).
                double w0k = rho > 1e-12 ? w0 * (sigmaK / rho) : 0.0;
                wqK = w0k / ((1.0 - prevSigma) * (1.0 - sigmaK));
            }

            double wK = wqK + ms;
            double lqK = lambdaK * wqK;
            double lK = lambdaK * wK;

            weightedWq += frac * wqK;
            weightedW += frac * wK;
            totalLq += lqK;
            totalL += lK;

            result.PriorityResults.Add(new PriorityClassMetrics
            {
                PriorityLevel = cls.PriorityLevel,
                Name = cls.Name,
                ArrivalSharePercent = frac * 100.0,
                LambdaK = lambdaK,
                RhoK = rhoK,
                CumulativeRho = sigmaK,
                WqK = wqK,
                WK = wK,
                LqK = lqK,
                LK = lK
            });

            prevSigma = sigmaK;
        }

        string modeLabel = input.Discipline == QueueDiscipline.WithPriorityNonPreemptive
            ? "Non-Preemptive Priority (Cobham's Law)"
            : "Preemptive-Resume Priority";

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = $"Priority Discipline: {modeLabel}",
            Formula = input.Discipline == QueueDiscipline.WithPriorityNonPreemptive
                ? "Wq,k = W₀ / [(1 − σₖ₋₁)(1 − σₖ)]"
                : "Wq,k = W₀(σₖ/ρ) / [(1 − σₖ₋₁)(1 − σₖ)]",
            Substitution = $"W₀ = {w0:F4} min across {result.PriorityResults.Count} priority classes",
            Result = $"Avg Wq = {weightedWq:F3} min (ΣLq = {totalLq:F3})",
            Explanation = "Higher-priority classes experience shorter waits while lower-priority classes absorb more delay."
        });

        // Update overall weighted averages if preemptive (non-preemptive already conserves FIFO average)
        if (input.Discipline == QueueDiscipline.WithPriorityPreemptive)
        {
            result.Wq = weightedWq;
            result.W = weightedW;
            result.Lq = totalLq;
            result.L = totalL;
        }
    }

    private QueuingResult CalculateMM1(QueuingInput input, double lambda, double mu)
    {
        double rho = lambda / mu;

        var result = new QueuingResult
        {
            ModelType = QueuingModelType.MM1,
            Lambda = lambda,
            Mu = mu,
            MeanArrivalMin = 1.0 / lambda,
            MeanServiceMin = 1.0 / mu,
            Rho = rho,
            CaSquared = 1.0,
            CsSquared = 1.0
        };

        if (mu <= lambda)
        {
            result.IsStable = false;
            result.ErrorMessage = $"System unstable (λ ≥ μ). Traffic intensity ρ = {rho:F3}. The queue will grow indefinitely.";
            return result;
        }

        result.IsStable = true;
        result.P0 = 1.0 - rho;
        result.Lq = (rho * rho) / (1.0 - rho);
        result.Wq = result.Lq / lambda;
        result.W = result.Wq + (1.0 / mu);
        result.L = lambda * result.W;

        // State probabilities
        double cum = 0.0;
        for (int n = 0; n <= 15; n++)
        {
            double pn = result.P0 * Math.Pow(rho, n);
            cum += pn;
            result.StateProbabilities.Add(new StateProbability
            {
                StateN = n,
                Probability = pn,
                CumulativeProbability = Math.Min(1.0, cum)
            });
        }

        // Derivations
        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Server Utilization (ρ)",
            Formula = "ρ = λ / μ",
            Substitution = $"ρ = {lambda:F3} / {mu:F3}",
            Result = $"{rho:F4} ({rho * 100:F1}%)",
            Explanation = "Proportion of time the server is busy."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Idle Probability (P₀)",
            Formula = "P₀ = 1 - ρ",
            Substitution = $"P₀ = 1 - {rho:F4}",
            Result = $"{result.P0:F4} ({result.P0 * 100:F1}%)",
            Explanation = "Probability of having zero customers in the system."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Avg in System (L)",
            Formula = "L = λ / (μ - λ)",
            Substitution = $"L = {lambda:F3} / ({mu:F3} - {lambda:F3})",
            Result = $"{result.L:F2} customers",
            Explanation = "Average number of customers in the system."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Avg in Queue (Lq)",
            Formula = "Lq = ρ² / (1 - ρ)",
            Substitution = $"Lq = ({rho:F4})² / (1 - {rho:F4})",
            Result = $"{result.Lq:F2} customers",
            Explanation = "Average number of customers waiting in the queue."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Wait in System (W)",
            Formula = "W = Wq + 1/μ",
            Substitution = $"W = {result.Wq:F3} + (1 / {mu:F3})",
            Result = $"{result.W:F2} min",
            Explanation = "Average waiting time of customers in the system."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Wait in Queue (Wq)",
            Formula = "Wq = Lq / λ",
            Substitution = $"Wq = {result.Lq:F3} / {lambda:F3}",
            Result = $"{result.Wq:F2} min",
            Explanation = "Average waiting time of customers in the queue."
        });

        return result;
    }

    private QueuingResult CalculateMG1(QueuingInput input, double lambda, double mu)
    {
        double ms = 1.0 / mu;
        double vs = input.ServiceData.GetVarianceMinSquared();
        double rho = lambda / mu;

        var result = new QueuingResult
        {
            ModelType = QueuingModelType.MG1,
            Lambda = lambda,
            Mu = mu,
            MeanArrivalMin = 1.0 / lambda,
            MeanServiceMin = ms,
            Rho = rho,
            CaSquared = 1.0,
            CsSquared = vs * (mu * mu)
        };

        if (mu <= lambda)
        {
            result.IsStable = false;
            result.ErrorMessage = $"System unstable (λ ≥ μ). Utilization ρ = {rho:F3}. Service rate must exceed arrival rate.";
            return result;
        }

        result.IsStable = true;
        result.P0 = 1.0 - rho;

        // Pollaczek–Khinchine: Lq = (lambda^2 * vs + rho^2) / (2 * (1 - rho))
        result.Lq = (Math.Pow(lambda, 2) * vs + Math.Pow(rho, 2)) / (2.0 * (1.0 - rho));
        result.Wq = result.Lq / lambda;
        result.W = result.Wq + ms;
        result.L = lambda * result.W;

        // State probabilities
        double cum = 0.0;
        for (int n = 0; n <= 15; n++)
        {
            double pn = (n == 0) ? result.P0 : (1.0 - result.P0) * Math.Pow(rho, n);
            cum += pn;
            result.StateProbabilities.Add(new StateProbability
            {
                StateN = n,
                Probability = pn,
                CumulativeProbability = Math.Min(1.0, cum)
            });
        }

        // Steps
        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Server Utilization (ρ)",
            Formula = "ρ = λ / μ",
            Substitution = $"ρ = {lambda:F3} / {mu:F3}",
            Result = $"{rho:F4} ({rho * 100:F1}%)",
            Explanation = "Fraction of time the server is actively serving."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Service CV² (Cs²)",
            Formula = "Cs² = Var(S) × μ²",
            Substitution = $"Cs² = {vs:F5} × ({mu:F3})²",
            Result = $"{result.CsSquared:F4}",
            Explanation = "Coefficient of variation squared of the service distribution."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "P-K Queue Length (Lq)",
            Formula = "Lq = [λ²Var(S) + ρ²] / [2(1 - ρ)]",
            Substitution = $"Lq = [({lambda:F3})² × {vs:F4} + ({rho:F4})²] / [2(1 - {rho:F4})]",
            Result = $"{result.Lq:F2} customers",
            Explanation = "Pollaczek-Khinchine formula for general service time variance."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Wait in Queue (Wq)",
            Formula = "Wq = Lq / λ",
            Substitution = $"Wq = {result.Lq:F3} / {lambda:F3}",
            Result = $"{result.Wq:F2} min",
            Explanation = "Average waiting time in queue."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Wait in System (W)",
            Formula = "W = Wq + 1/μ",
            Substitution = $"W = {result.Wq:F3} + {ms:F3}",
            Result = $"{result.W:F2} min",
            Explanation = "Total turnaround time."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Avg in System (L)",
            Formula = "L = λ × W",
            Substitution = $"L = {lambda:F3} × {result.W:F3}",
            Result = $"{result.L:F2} customers",
            Explanation = "Average number of customers in the system."
        });

        // Multi-distribution comparison items
        var selectedDists = input.ServiceDistributions.Where(d => d.IsSelected).ToList();
        if (selectedDists.Count > 1)
        {
            foreach (var dist in selectedDists)
            {
                double distVs = dist.Type switch
                {
                    DistributionType.Exponential => Math.Pow(ms, 2),
                    DistributionType.Deterministic => 0.0,
                    DistributionType.Uniform => Math.Pow(ms * 0.8, 2) / 12.0,
                    DistributionType.Normal => Math.Pow(ms * 0.25, 2),
                    DistributionType.Gamma => Math.Pow(ms, 2) / 3.0,
                    _ => vs
                };
                double distCs2 = distVs * (mu * mu);
                double distLq = (Math.Pow(lambda, 2) * distVs + Math.Pow(rho, 2)) / (2.0 * (1.0 - rho));
                double distWq = distLq / lambda;
                double distW = distWq + ms;
                double distL = lambda * distW;

                result.ComparisonResults.Add(new DistributionComparisonItem
                {
                    DistributionName = dist.Name,
                    Symbol = dist.Symbol,
                    CvSquared = distCs2,
                    Rho = rho,
                    L = distL,
                    Lq = distLq,
                    W = distW,
                    Wq = distWq,
                    P0 = 1.0 - rho
                });
            }
        }

        return result;
    }

    private QueuingResult CalculateGG1(QueuingInput input, double lambda, double mu)
    {
        double ma = 1.0 / lambda;
        double va = input.ArrivalData.GetVarianceMinSquared();
        double ms = 1.0 / mu;
        double vs = input.ServiceData.GetVarianceMinSquared();
        double rho = lambda / mu;

        double ca2 = va * (lambda * lambda);
        double cs2 = vs * (mu * mu);

        var result = new QueuingResult
        {
            ModelType = QueuingModelType.GG1,
            Lambda = lambda,
            Mu = mu,
            MeanArrivalMin = ma,
            MeanServiceMin = ms,
            Rho = rho,
            CaSquared = ca2,
            CsSquared = cs2
        };

        if (mu <= lambda)
        {
            result.IsStable = false;
            result.ErrorMessage = $"System unstable (λ ≥ μ). Traffic intensity ρ = {rho:F3}. The queue will grow indefinitely.";
            return result;
        }

        result.IsStable = true;

        // Kingman universal heavy-traffic approximation for G/G/1
        double wq = (rho / (1.0 - rho)) * ((ca2 + cs2) / 2.0) * ms;
        result.Wq = wq;
        result.Lq = lambda * wq;
        result.W = wq + ms;
        result.L = lambda * result.W;
        result.P0 = 1.0 - rho;

        // State probabilities approximated from M/M/1 geometric decay
        double cum = 0.0;
        for (int n = 0; n <= 15; n++)
        {
            double pn = result.P0 * Math.Pow(rho, n);
            cum += pn;
            result.StateProbabilities.Add(new StateProbability
            {
                StateN = n,
                Probability = pn,
                CumulativeProbability = Math.Min(1.0, cum)
            });
        }

        // Calculation Steps
        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Server Utilization (ρ)",
            Formula = "ρ = λ / μ",
            Substitution = $"ρ = {lambda:F3} / {mu:F3}",
            Result = $"{rho:F4} ({rho * 100:F1}%)",
            Explanation = "Fraction of time server is busy."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Arrival CV² (Ca²)",
            Formula = "Ca² = Var(A) × λ²",
            Substitution = $"Ca² = {va:F5} × ({lambda:F3})²",
            Result = $"{ca2:F4}",
            Explanation = "Variability in inter-arrival times."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Service CV² (Cs²)",
            Formula = "Cs² = Var(S) × μ²",
            Substitution = $"Cs² = {vs:F5} × ({mu:F3})²",
            Result = $"{cs2:F4}",
            Explanation = "Variability in service duration."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Kingman Approximation Wait in Queue (Wq)",
            Formula = "Wq ≈ [ρ / (1 - ρ)] × [(Ca² + Cs²) / 2] × (1 / μ)",
            Substitution = $"Wq ≈ [{rho:F3} / (1 - {rho:F3})] × [({ca2:F3} + {cs2:F3}) / 2] × {ms:F3}",
            Result = $"{result.Wq:F2} min",
            Explanation = "Kingman universal approximation for general queues."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Avg in Queue (Lq)",
            Formula = "Lq = λ × Wq",
            Substitution = $"Lq = {lambda:F3} × {result.Wq:F3}",
            Result = $"{result.Lq:F2} customers",
            Explanation = "Average customers in queue."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Wait in System (W)",
            Formula = "W = Wq + 1/μ",
            Substitution = $"W = {result.Wq:F3} + {ms:F3}",
            Result = $"{result.W:F2} min",
            Explanation = "Total customer turnaround time."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Avg in System (L)",
            Formula = "L = λ × W",
            Substitution = $"L = {lambda:F3} × {result.W:F3}",
            Result = $"{result.L:F2} customers",
            Explanation = "Total customers in system."
        });

        // Multi-distribution comparison items
        var selectedDists = input.ServiceDistributions.Where(d => d.IsSelected).ToList();
        if (selectedDists.Count > 1)
        {
            foreach (var dist in selectedDists)
            {
                double distVs = dist.Type switch
                {
                    DistributionType.Exponential => Math.Pow(ms, 2),
                    DistributionType.Deterministic => 0.0,
                    DistributionType.Uniform => Math.Pow(ms * 0.8, 2) / 12.0,
                    DistributionType.Normal => Math.Pow(ms * 0.25, 2),
                    DistributionType.Gamma => Math.Pow(ms, 2) / 3.0,
                    _ => vs
                };
                double distCs2 = distVs * (mu * mu);
                double distWq = (rho / (1.0 - rho)) * ((ca2 + distCs2) / 2.0) * ms;
                double distLq = lambda * distWq;
                double distW = distWq + ms;
                double distL = lambda * distW;

                result.ComparisonResults.Add(new DistributionComparisonItem
                {
                    DistributionName = dist.Name,
                    Symbol = dist.Symbol,
                    CvSquared = distCs2,
                    Rho = rho,
                    L = distL,
                    Lq = distLq,
                    W = distW,
                    Wq = distWq,
                    P0 = 1.0 - rho
                });
            }
        }

        return result;
    }

    #region Multi-Server Models (M/M/c, M/G/c, G/G/c)

    /// <summary>
    /// Computes P0 and Erlang-C C(c, r) delay probability for c servers and offered load r = lambda/mu.
    /// </summary>
    private static (double P0, double ErlangC) ComputeErlangC(int c, double r, double rho)
    {
        double sum = 0.0;
        double term = 1.0; // r^0 / 0!
        sum += term;

        for (int n = 1; n < c; n++)
        {
            term *= (r / n);
            sum += term;
        }

        // term for n = c is (r^c / c!)
        double termC = term * (r / c);
        double geometricTail = termC / (1.0 - rho);
        double p0 = 1.0 / (sum + geometricTail);

        double erlangC = geometricTail * p0; // P(Wait > 0)
        return (p0, erlangC);
    }

    private QueuingResult CalculateMMC(QueuingInput input, double lambda, double mu)
    {
        int c = Math.Max(1, input.NumberOfServers);
        double totalCapacity = c * mu;
        double rho = lambda / totalCapacity;
        double r = lambda / mu; // offered load (Erlangs)

        var result = new QueuingResult
        {
            ModelType = QueuingModelType.MMC,
            NumberOfServers = c,
            Lambda = lambda,
            Mu = mu,
            TotalServiceCapacity = totalCapacity,
            MeanArrivalMin = 1.0 / lambda,
            MeanServiceMin = 1.0 / mu,
            Rho = rho,
            CaSquared = 1.0,
            CsSquared = 1.0
        };

        if (lambda >= totalCapacity)
        {
            result.IsStable = false;
            result.ErrorMessage = $"System unstable (λ ≥ c × μ). Total capacity c×μ = {c} × {mu:F3} = {totalCapacity:F3}/min, arrival rate λ = {lambda:F3}/min. Utilization ρ = {rho:F3}. The queue will grow indefinitely.";
            return result;
        }

        result.IsStable = true;
        var (p0, erlangC) = ComputeErlangC(c, r, rho);
        result.P0 = p0;
        result.PWait = erlangC;

        // Classical Erlang C formulas:
        // Lq = C(c, r) * rho / (1 - rho)
        // Wq = Lq / lambda = C(c, r) / (c*mu - lambda)
        result.Lq = (erlangC * rho) / (1.0 - rho);
        result.Wq = result.Lq / lambda;
        result.W = result.Wq + (1.0 / mu);
        result.L = result.Lq + r; // L = Lq + lambda/mu

        // State probabilities P_n
        double termN = 1.0;
        double cum = p0;
        result.StateProbabilities.Add(new StateProbability
        {
            StateN = 0,
            Probability = p0,
            CumulativeProbability = p0
        });

        int maxN = Math.Max(c + 15, 20);
        for (int n = 1; n <= maxN; n++)
        {
            double pn;
            if (n <= c)
            {
                termN *= (r / n);
                pn = p0 * termN;
            }
            else
            {
                // For n > c: P_n = P_c * rho^(n - c)
                pn = result.StateProbabilities[c].Probability * Math.Pow(rho, n - c);
            }

            cum += pn;
            result.StateProbabilities.Add(new StateProbability
            {
                StateN = n,
                Probability = pn,
                CumulativeProbability = Math.Min(1.0, cum)
            });
        }

        // Calculation Steps
        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "System Traffic Intensity (ρ)",
            Formula = "ρ = λ / (c × μ)",
            Substitution = $"ρ = {lambda:F3} / ({c} × {mu:F3}) = {lambda:F3} / {totalCapacity:F3}",
            Result = $"{rho:F4} ({rho * 100:F1}%)",
            Explanation = $"Average utilization per server across all {c} parallel servers."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Offered Load (r)",
            Formula = "r = λ / μ",
            Substitution = $"r = {lambda:F3} / {mu:F3}",
            Result = $"{r:F3} Erlangs",
            Explanation = "Expected number of active busy servers in steady state."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Empty System Probability (P₀)",
            Formula = "P₀ = [ ∑_{n=0}^{c-1} (rⁿ / n!) + (r^c / (c! × (1 - ρ))) ]⁻¹",
            Substitution = $"P₀ evaluated for c = {c}, r = {r:F3}, ρ = {rho:F3}",
            Result = $"{p0:F4} ({p0 * 100:F2}%)",
            Explanation = "Probability that every single server is idle and queue is empty."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Erlang-C Delay Probability P(Wait > 0)",
            Formula = "C(c, r) = [ (r^c / c!) / (1 - ρ) ] × P₀",
            Substitution = $"C({c}, {r:F3}) evaluated with ρ = {rho:F3}",
            Result = $"{erlangC:F4} ({erlangC * 100:F2}%)",
            Explanation = "Probability an arriving customer finds all servers busy and must wait in queue."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Customers in Queue (Lq)",
            Formula = "Lq = C(c, r) × ρ / (1 - ρ)",
            Substitution = $"Lq = {erlangC:F4} × {rho:F4} / (1 - {rho:F4})",
            Result = $"{result.Lq:F3} customers",
            Explanation = "Expected number of customers waiting in line for an available server."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Waiting Time in Queue (Wq)",
            Formula = "Wq = Lq / λ = C(c, r) / (c×μ - λ)",
            Substitution = $"Wq = {result.Lq:F3} / {lambda:F3}",
            Result = $"{result.Wq:F3} min",
            Explanation = "Expected waiting duration in queue before service begins."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Time in System (W)",
            Formula = "W = Wq + 1/μ",
            Substitution = $"W = {result.Wq:F3} + {1.0 / mu:F3}",
            Result = $"{result.W:F3} min",
            Explanation = "Total customer turnaround time (queue wait + service duration)."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Customers in System (L)",
            Formula = "L = Lq + (λ / μ) = λ × W",
            Substitution = $"L = {result.Lq:F3} + {r:F3}",
            Result = $"{result.L:F3} customers",
            Explanation = "Expected total customers either in queue or actively being served."
        });

        return result;
    }

    private QueuingResult CalculateMGC(QueuingInput input, double lambda, double mu)
    {
        int c = Math.Max(1, input.NumberOfServers);
        double totalCapacity = c * mu;
        double rho = lambda / totalCapacity;
        double r = lambda / mu;
        double ms = 1.0 / mu;
        double vs = input.ServiceData.GetVarianceMinSquared();
        double cs2 = vs * (mu * mu); // Cs^2 = Var(S) / E[S]^2 = Var(S) * mu^2

        var result = new QueuingResult
        {
            ModelType = QueuingModelType.MGC,
            NumberOfServers = c,
            Lambda = lambda,
            Mu = mu,
            TotalServiceCapacity = totalCapacity,
            MeanArrivalMin = 1.0 / lambda,
            MeanServiceMin = ms,
            Rho = rho,
            CaSquared = 1.0,
            CsSquared = cs2
        };

        if (lambda >= totalCapacity)
        {
            result.IsStable = false;
            result.ErrorMessage = $"System unstable (λ ≥ c × μ). Total capacity c×μ = {c} × {mu:F3} = {totalCapacity:F3}/min, arrival rate λ = {lambda:F3}/min. Utilization ρ = {rho:F3}. The queue will grow indefinitely.";
            return result;
        }

        result.IsStable = true;
        var (p0, erlangC) = ComputeErlangC(c, r, rho);
        result.P0 = p0;
        result.PWait = erlangC;

        // Lee-Longton / Boxma approximation for M/G/c:
        // Wq(M/G/c) ≈ Wq(M/M/c) * (1 + Cs^2) / 2
        double mmcWq = (erlangC * rho) / (lambda * (1.0 - rho));
        result.Wq = mmcWq * ((1.0 + cs2) / 2.0);
        result.Lq = lambda * result.Wq;
        result.W = result.Wq + ms;
        result.L = lambda * result.W;

        // Approximate state probabilities based on M/M/c baseline
        var mmcRes = CalculateMMC(input, lambda, mu);
        result.StateProbabilities = mmcRes.StateProbabilities;

        // Calculation Steps
        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "System Traffic Intensity (ρ)",
            Formula = "ρ = λ / (c × μ)",
            Substitution = $"ρ = {lambda:F3} / ({c} × {mu:F3}) = {lambda:F3} / {totalCapacity:F3}",
            Result = $"{rho:F4} ({rho * 100:F1}%)",
            Explanation = $"Total traffic intensity shared across {c} parallel servers."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Service Variance & CV² (Cs²)",
            Formula = "Cs² = Var(S) × μ²",
            Substitution = $"Cs² = {vs:F5} × ({mu:F3})²",
            Result = $"{cs2:F4}",
            Explanation = "Squared coefficient of variation of the service time distribution."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Baseline M/M/c Delay Probability C(c, r)",
            Formula = $"C(c, r) = Erlang-C({c}, {r:F2})",
            Substitution = $"Offered load r = {r:F3}, c = {c}",
            Result = $"{erlangC:F4} ({erlangC * 100:F2}%)",
            Explanation = "Baseline Markovian probability that all c servers are busy."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Lee-Longton Approximation Wait in Queue (Wq)",
            Formula = "Wq(M/G/c) ≈ Wq(M/M/c) × [(1 + Cs²) / 2]",
            Substitution = $"Wq ≈ {mmcWq:F4} × [(1 + {cs2:F4}) / 2]",
            Result = $"{result.Wq:F3} min",
            Explanation = "Lee & Longton heavy-traffic correction factor for multi-server general service."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Customers in Queue (Lq)",
            Formula = "Lq = λ × Wq",
            Substitution = $"Lq = {lambda:F3} × {result.Wq:F3}",
            Result = $"{result.Lq:F3} customers",
            Explanation = "Little's Law applied to the queue."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Time in System (W)",
            Formula = "W = Wq + 1/μ",
            Substitution = $"W = {result.Wq:F3} + {ms:F3}",
            Result = $"{result.W:F3} min",
            Explanation = "Total turnaround time."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Customers in System (L)",
            Formula = "L = λ × W = Lq + (λ / μ)",
            Substitution = $"L = {result.Lq:F3} + {r:F3}",
            Result = $"{result.L:F3} customers",
            Explanation = "Total system population."
        });

        // Multi-distribution comparison
        var selectedDists = input.ServiceDistributions.Where(d => d.IsSelected).ToList();
        if (selectedDists.Count > 1)
        {
            foreach (var dist in selectedDists)
            {
                double distVs = dist.Type switch
                {
                    DistributionType.Exponential => Math.Pow(ms, 2),
                    DistributionType.Deterministic => 0.0,
                    DistributionType.Uniform => Math.Pow(ms * 0.8, 2) / 12.0,
                    DistributionType.Normal => Math.Pow(ms * 0.25, 2),
                    DistributionType.Gamma => Math.Pow(ms, 2) / 3.0,
                    _ => vs
                };
                double distCs2 = distVs * (mu * mu);
                double distWq = mmcWq * ((1.0 + distCs2) / 2.0);
                double distLq = lambda * distWq;
                double distW = distWq + ms;
                double distL = lambda * distW;

                result.ComparisonResults.Add(new DistributionComparisonItem
                {
                    DistributionName = dist.Name,
                    Symbol = dist.Symbol,
                    CvSquared = distCs2,
                    Rho = rho,
                    L = distL,
                    Lq = distLq,
                    W = distW,
                    Wq = distWq,
                    P0 = p0
                });
            }
        }

        return result;
    }

    private QueuingResult CalculateGGC(QueuingInput input, double lambda, double mu)
    {
        int c = Math.Max(1, input.NumberOfServers);
        double totalCapacity = c * mu;
        double rho = lambda / totalCapacity;
        double r = lambda / mu;
        double ms = 1.0 / mu;

        double va = input.ArrivalData.GetVarianceMinSquared();
        double vs = input.ServiceData.GetVarianceMinSquared();
        double ca2 = va * (lambda * lambda); // Ca^2 = Var(A) * lambda^2
        double cs2 = vs * (mu * mu);         // Cs^2 = Var(S) * mu^2

        var result = new QueuingResult
        {
            ModelType = QueuingModelType.GGC,
            NumberOfServers = c,
            Lambda = lambda,
            Mu = mu,
            TotalServiceCapacity = totalCapacity,
            MeanArrivalMin = 1.0 / lambda,
            MeanServiceMin = ms,
            Rho = rho,
            CaSquared = ca2,
            CsSquared = cs2
        };

        if (lambda >= totalCapacity)
        {
            result.IsStable = false;
            result.ErrorMessage = $"System unstable (λ ≥ c × μ). Total capacity c×μ = {c} × {mu:F3} = {totalCapacity:F3}/min, arrival rate λ = {lambda:F3}/min. Utilization ρ = {rho:F3}. The queue will grow indefinitely.";
            return result;
        }

        result.IsStable = true;
        var (p0, erlangC) = ComputeErlangC(c, r, rho);
        result.P0 = p0;
        result.PWait = erlangC;

        // Whitt / Kingman-Köllerström multi-server general queue approximation:
        // Wq(G/G/c) ≈ Wq(M/M/c) * [(Ca^2 + Cs^2) / 2]
        // where Wq(M/M/c) = C(c, r) / (c*mu - lambda)
        double mmcWq = (erlangC * rho) / (lambda * (1.0 - rho));
        result.Wq = mmcWq * ((ca2 + cs2) / 2.0);
        result.Lq = lambda * result.Wq;
        result.W = result.Wq + ms;
        result.L = lambda * result.W;

        var mmcRes = CalculateMMC(input, lambda, mu);
        result.StateProbabilities = mmcRes.StateProbabilities;

        // Calculation Steps
        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "System Traffic Intensity (ρ)",
            Formula = "ρ = λ / (c × μ)",
            Substitution = $"ρ = {lambda:F3} / ({c} × {mu:F3}) = {lambda:F3} / {totalCapacity:F3}",
            Result = $"{rho:F4} ({rho * 100:F1}%)",
            Explanation = $"Traffic intensity across all {c} parallel servers."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Arrival Variation Coefficient (Ca²)",
            Formula = "Ca² = Var(A) × λ²",
            Substitution = $"Ca² = {va:F5} × ({lambda:F3})²",
            Result = $"{ca2:F4}",
            Explanation = "Variability in inter-arrival intervals."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Service Variation Coefficient (Cs²)",
            Formula = "Cs² = Var(S) × μ²",
            Substitution = $"Cs² = {vs:F5} × ({mu:F3})²",
            Result = $"{cs2:F4}",
            Explanation = "Variability in service duration."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Baseline M/M/c Delay Probability C(c, r)",
            Formula = "C(c, r) = Erlang-C(c, r)",
            Substitution = $"Offered load r = {r:F3}, c = {c}, ρ = {rho:F3}",
            Result = $"{erlangC:F4} ({erlangC * 100:F2}%)",
            Explanation = "Markovian probability that arriving customer must wait."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Whitt / Köllerström Approximation Wait in Queue (Wq)",
            Formula = "Wq(G/G/c) ≈ Wq(M/M/c) × [(Ca² + Cs²) / 2]",
            Substitution = $"Wq ≈ {mmcWq:F4} × [({ca2:F4} + {cs2:F4}) / 2]",
            Result = $"{result.Wq:F3} min",
            Explanation = "Multi-server general queue approximation combining arrival and service variance."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Customers in Queue (Lq)",
            Formula = "Lq = λ × Wq",
            Substitution = $"Lq = {lambda:F3} × {result.Wq:F3}",
            Result = $"{result.Lq:F3} customers",
            Explanation = "Little's Law applied to queue."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Time in System (W)",
            Formula = "W = Wq + 1/μ",
            Substitution = $"W = {result.Wq:F3} + {ms:F3}",
            Result = $"{result.W:F3} min",
            Explanation = "Total customer turnaround time."
        });

        result.CalculationSteps.Add(new FormulaStep
        {
            Name = "Average Customers in System (L)",
            Formula = "L = λ × W = Lq + (λ / μ)",
            Substitution = $"L = {result.Lq:F3} + {r:F3}",
            Result = $"{result.L:F3} customers",
            Explanation = "Total customers in system."
        });

        // Multi-distribution comparison
        var selectedDists = input.ServiceDistributions.Where(d => d.IsSelected).ToList();
        if (selectedDists.Count > 1)
        {
            foreach (var dist in selectedDists)
            {
                double distVs = dist.Type switch
                {
                    DistributionType.Exponential => Math.Pow(ms, 2),
                    DistributionType.Deterministic => 0.0,
                    DistributionType.Uniform => Math.Pow(ms * 0.8, 2) / 12.0,
                    DistributionType.Normal => Math.Pow(ms * 0.25, 2),
                    DistributionType.Gamma => Math.Pow(ms, 2) / 3.0,
                    _ => vs
                };
                double distCs2 = distVs * (mu * mu);
                double distWq = mmcWq * ((ca2 + distCs2) / 2.0);
                double distLq = lambda * distWq;
                double distW = distWq + ms;
                double distL = lambda * distW;

                result.ComparisonResults.Add(new DistributionComparisonItem
                {
                    DistributionName = dist.Name,
                    Symbol = dist.Symbol,
                    CvSquared = distCs2,
                    Rho = rho,
                    L = distL,
                    Lq = distLq,
                    W = distW,
                    Wq = distWq,
                    P0 = p0
                });
            }
        }

        return result;
    }

    #endregion
}
