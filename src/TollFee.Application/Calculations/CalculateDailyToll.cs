using TollFee.Domain;

namespace TollFee.Application.Calculations;

public sealed class CalculateDailyToll(TollCalculator calculator)
{
    private readonly TollCalculator _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));

    public DailyTollResponse Execute(DailyTollRequest? request)
    {
        if (request is null)
        {
            return DailyTollResponse.Invalid(new Dictionary<string, string>
            {
                ["Request"] = "Beräkningsunderlag saknas."
            });
        }

        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!request.Date.HasValue)
        {
            errors.Add(nameof(request.Date), "Ange datum.");
        }

        if (!request.VehicleType.HasValue)
        {
            errors.Add(nameof(request.VehicleType), "Välj fordonstyp.");
        }
        else if (!Enum.IsDefined(request.VehicleType.Value))
        {
            errors.Add(nameof(request.VehicleType), "Välj en giltig fordonstyp.");
        }

        var times = new List<TimeOnly>();
        if (request.PassageTimes is null)
        {
            errors.Add(nameof(request.PassageTimes), "Passagelistan saknas.");
        }
        else
        {
            for (int index = 0; index < request.PassageTimes.Count; index++)
            {
                if (request.PassageTimes[index] is TimeOnly time)
                {
                    times.Add(time);
                }
                else
                {
                    errors.Add($"{nameof(request.PassageTimes)}[{index}]", "Ange tid för passagen.");
                }
            }
        }

        if (errors.Count > 0)
        {
            return DailyTollResponse.Invalid(errors);
        }

        TollCalculation calculation = _calculator.Calculate(
            request.Date.GetValueOrDefault(), request.VehicleType.GetValueOrDefault(), times);
        return DailyTollResponse.Success(calculation);
    }
}
