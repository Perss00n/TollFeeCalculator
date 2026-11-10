using System.Collections.ObjectModel;
using TollFee.Domain;

namespace TollFee.Application.Calculations;

public sealed class DailyTollResponse
{
    private DailyTollResponse(TollCalculation? calculation, IReadOnlyDictionary<string, string> errors)
    {
        Calculation = calculation;
        Errors = errors;
    }

    public TollCalculation? Calculation { get; }
    public IReadOnlyDictionary<string, string> Errors { get; }
    public bool IsSuccess => Calculation is not null;

    public static DailyTollResponse Success(TollCalculation calculation)
    {
        ArgumentNullException.ThrowIfNull(calculation);
        return new DailyTollResponse(calculation, ReadOnlyDictionary<string, string>.Empty);
    }

    public static DailyTollResponse Invalid(IReadOnlyDictionary<string, string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var snapshot = new Dictionary<string, string>(errors, StringComparer.Ordinal);
        if (snapshot.Count == 0)
        {
            throw new ArgumentException("Validation failure requires at least one field error.", nameof(errors));
        }

        foreach (KeyValuePair<string, string> error in snapshot)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(error.Key, nameof(errors));
            ArgumentException.ThrowIfNullOrWhiteSpace(error.Value, nameof(errors));
        }

        return new DailyTollResponse(null, new ReadOnlyDictionary<string, string>(snapshot));
    }
}
