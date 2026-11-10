namespace TollFee.Domain;

public sealed class ChargeWindow
{
    internal ChargeWindow(
        int windowNumber,
        TimeOnly start,
        TimeOnly endInclusive,
        int maximumFeeSek,
        int chargedFeeSek)
    {
        WindowNumber = windowNumber;
        Start = start;
        EndInclusive = endInclusive;
        MaximumFeeSek = maximumFeeSek;
        ChargedFeeSek = chargedFeeSek;
    }

    public int WindowNumber { get; }
    public TimeOnly Start { get; }
    public TimeOnly EndInclusive { get; }
    public int MaximumFeeSek { get; }
    public int ChargedFeeSek { get; }
}
