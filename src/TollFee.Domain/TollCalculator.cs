namespace TollFee.Domain;

public sealed class TollCalculator(TollTariff tariff, SwedishTollCalendar calendar)
{
    private const int DailyCapSek = 60;
    private static readonly TimeSpan SingleChargeDuration = TimeSpan.FromMinutes(60);

    private readonly TollTariff _tariff = tariff ?? throw new ArgumentNullException(nameof(tariff));
    private readonly SwedishTollCalendar _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));

    public TollCalculation Calculate(
        DateOnly date,
        VehicleType vehicleType,
        IReadOnlyList<TimeOnly> passageTimes)
    {
        ArgumentNullException.ThrowIfNull(passageTimes);
        if (!Enum.IsDefined(vehicleType))
        {
            throw new ArgumentOutOfRangeException(nameof(vehicleType), vehicleType, "Unknown vehicle type.");
        }

        TollFreeReason? dayFreeReason = IsExemptVehicle(vehicleType)
            ? TollFreeReason.ExemptVehicle
            : _calendar.GetFreeReason(date);
        var sorted = passageTimes.Select((time, index) => (Time: time, OriginalIndex: index))
            .OrderBy(passage => passage.Time)
            .ToArray();
        var passages = new List<PassageAssessment>(sorted.Length);
        var windowFees = new List<(TimeOnly Start, int MaximumFeeSek)>();

        foreach ((TimeOnly time, int originalIndex) in sorted)
        {
            int fee = dayFreeReason.HasValue ? 0 : _tariff.GetRate(time);
            int? windowNumber = null;
            TollFreeReason? freeReason = dayFreeReason;
            if (fee > 0)
            {
                if (windowFees.Count == 0 || time.ToTimeSpan() - windowFees[^1].Start.ToTimeSpan() > SingleChargeDuration)
                {
                    windowFees.Add((time, fee));
                }
                else
                {
                    (TimeOnly start, int maximum) = windowFees[^1];
                    windowFees[^1] = (start, Math.Max(maximum, fee));
                }

                windowNumber = windowFees.Count;
            }
            else
            {
                freeReason ??= TollFreeReason.OutsideChargingHours;
            }

            passages.Add(new PassageAssessment(originalIndex, time, fee, freeReason, windowNumber));
        }

        List<ChargeWindow> windows = ApplyDailyCap(windowFees);
        return new TollCalculation(date, vehicleType, passages, windows, DailyCapSek);
    }

    private static List<ChargeWindow> ApplyDailyCap(List<(TimeOnly Start, int MaximumFeeSek)> windowFees)
    {
        var windows = new List<ChargeWindow>(windowFees.Count);
        int remaining = DailyCapSek;
        for (int index = 0; index < windowFees.Count; index++)
        {
            (TimeOnly start, int maximum) = windowFees[index];
            int charged = Math.Min(maximum, remaining);
            remaining -= charged;
            windows.Add(new ChargeWindow(index + 1, start, start.Add(SingleChargeDuration), maximum, charged));
        }

        return windows;
    }

    private static bool IsExemptVehicle(VehicleType vehicleType) => vehicleType switch
    {
        VehicleType.Motorcycle or VehicleType.Tractor or VehicleType.Emergency or
            VehicleType.Diplomatic or VehicleType.Foreign or VehicleType.Military => true,
        _ => false
    };
}
