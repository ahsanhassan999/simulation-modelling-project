using SimulationApp.Models;

namespace SimulationApp.Services;

/// <summary>
/// Holds an optional hand-off QueuingInput when navigating from
/// the Queuing Calculator directly into the Discrete-Event Simulator.
/// </summary>
public class SimulationStateService
{
    public QueuingInput? PendingInput { get; private set; }

    public void SetPendingInput(QueuingInput input)
    {
        PendingInput = CloneInput(input);
    }

    public QueuingInput? ConsumePendingInput()
    {
        var input = PendingInput;
        PendingInput = null;
        return input;
    }

    public static QueuingInput CloneInput(QueuingInput src)
    {
        return new QueuingInput
        {
            ModelType = src.ModelType,
            NumberOfServers = src.NumberOfServers,
            Discipline = src.Discipline,
            PriorityClasses = src.PriorityClasses.Select(p => new PriorityClassConfig
            {
                PriorityLevel = p.PriorityLevel,
                Name = p.Name,
                ArrivalSharePercent = p.ArrivalSharePercent
            }).ToList(),
            ArrivalData = new DistributionBlockData
            {
                DistType = src.ArrivalData.DistType,
                Mode = src.ArrivalData.Mode,
                Unit = src.ArrivalData.Unit,
                Value = src.ArrivalData.Value,
                UniformMin = src.ArrivalData.UniformMin,
                UniformMax = src.ArrivalData.UniformMax,
                VarMode = src.ArrivalData.VarMode,
                VarValue = src.ArrivalData.VarValue,
                GammaShapeK = src.ArrivalData.GammaShapeK
            },
            ServiceData = new DistributionBlockData
            {
                DistType = src.ServiceData.DistType,
                Mode = src.ServiceData.Mode,
                Unit = src.ServiceData.Unit,
                Value = src.ServiceData.Value,
                UniformMin = src.ServiceData.UniformMin,
                UniformMax = src.ServiceData.UniformMax,
                VarMode = src.ServiceData.VarMode,
                VarValue = src.ServiceData.VarValue,
                GammaShapeK = src.ServiceData.GammaShapeK
            }
        };
    }
}

