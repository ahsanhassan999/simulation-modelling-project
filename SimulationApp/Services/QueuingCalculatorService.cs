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

        return input.ModelType switch
        {
            QueuingModelType.MM1 => CalculateMM1(input, lambda, mu),
            QueuingModelType.MG1 => CalculateMG1(input, lambda, mu),
            QueuingModelType.GG1 => CalculateGG1(input, lambda, mu),
            _ => throw new ArgumentOutOfRangeException(nameof(input.ModelType), "Unsupported model.")
        };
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
            result.ErrorMessage = $"System unstable (λ ≥ μ). Utilization ρ = {rho:F3}. Service rate must exceed arrival rate.";
            return result;
        }

        result.IsStable = true;
        result.P0 = 1.0 - rho;

        // Marchal / Kingman Approximation for G/G/1
        // Wq = [rho / (1 - rho)] * [(Ca^2 + Cs^2) / 2] * (1 / mu)
        result.Wq = (rho / (1.0 - rho)) * ((ca2 + cs2) / 2.0) * ms;
        result.Lq = lambda * result.Wq;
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
            Explanation = "Fraction of time the server is busy."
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
}
