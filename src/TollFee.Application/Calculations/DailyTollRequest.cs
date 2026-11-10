using TollFee.Domain;

namespace TollFee.Application.Calculations;

public sealed class DailyTollRequest(DateOnly? date, VehicleType? vehicleType, IReadOnlyList<TimeOnly?>? passageTimes)
{
    public DateOnly? Date { get; } = date;
    public VehicleType? VehicleType { get; } = vehicleType;
    public IReadOnlyList<TimeOnly?>? PassageTimes { get; } =
        passageTimes is null ? null : Array.AsReadOnly(passageTimes.ToArray());
}
