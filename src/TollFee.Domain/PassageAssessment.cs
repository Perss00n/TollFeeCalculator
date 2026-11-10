namespace TollFee.Domain;

public sealed class PassageAssessment
{
    internal PassageAssessment(
        int originalIndex,
        TimeOnly time,
        int feeBeforeGroupingSek,
        TollFreeReason? freeReason,
        int? windowNumber)
    {
        OriginalIndex = originalIndex;
        Time = time;
        FeeBeforeGroupingSek = feeBeforeGroupingSek;
        FreeReason = freeReason;
        WindowNumber = windowNumber;
    }

    public int OriginalIndex { get; }
    public TimeOnly Time { get; }
    public int FeeBeforeGroupingSek { get; }
    public TollFreeReason? FreeReason { get; }
    public int? WindowNumber { get; }
}
