namespace TollFee.Domain;

public sealed class TollCalculation
{
    internal TollCalculation(
        DateOnly date,
        VehicleType vehicleType,
        IEnumerable<PassageAssessment> passages,
        IEnumerable<ChargeWindow> windows,
        int appliedDailyCapSek)
    {
        Date = date;
        VehicleType = vehicleType;
        Passages = Array.AsReadOnly(passages.ToArray());
        Windows = Array.AsReadOnly(windows.ToArray());
        AppliedDailyCapSek = appliedDailyCapSek;
        UncappedTotalSek = Windows.Sum(window => window.MaximumFeeSek);
        TotalSek = Windows.Sum(window => window.ChargedFeeSek);
    }

    public DateOnly Date { get; }
    public VehicleType VehicleType { get; }
    public IReadOnlyList<PassageAssessment> Passages { get; }
    public IReadOnlyList<ChargeWindow> Windows { get; }
    public int AppliedDailyCapSek { get; }
    public int UncappedTotalSek { get; }
    public int TotalSek { get; }
    public int DailyCapReductionSek => UncappedTotalSek - TotalSek;
    public bool IsDailyCapReached => TotalSek >= AppliedDailyCapSek;
}
