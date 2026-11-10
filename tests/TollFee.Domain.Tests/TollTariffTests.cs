using Xunit;

namespace TollFee.Domain.Tests;

public sealed class TollTariffTests
{
    [Theory]
    [InlineData(9, 0)]
    [InlineData(12, 15)]
    [InlineData(14, 29)]
    public void GetRate_DuringDaytimeInterval_ReturnsEightSek(int hour, int minute)
    {
        // Arrange
        var tariff = new TollTariff();
        var time = new TimeOnly(hour, minute);

        // Act
        int actualFee = tariff.GetRate(time);

        // Assert
        Assert.Equal(8, actualFee);
    }

    [Theory]
    [InlineData(6, 0, 0, 8)]
    [InlineData(6, 30, 8, 13)]
    [InlineData(7, 0, 13, 18)]
    [InlineData(8, 0, 18, 13)]
    [InlineData(8, 30, 13, 8)]
    [InlineData(15, 0, 8, 13)]
    [InlineData(15, 30, 13, 18)]
    [InlineData(17, 0, 18, 13)]
    [InlineData(18, 0, 13, 8)]
    [InlineData(18, 30, 8, 0)]
    public void GetRate_AroundRateBoundary_ReturnsExpectedFees(
        int hour,
        int minute,
        int expectedBefore,
        int expectedFromBoundary)
    {
        // Arrange
        var tariff = new TollTariff();
        var boundary = new TimeOnly(hour, minute);

        // Act
        int feeBefore = tariff.GetRate(boundary.Add(TimeSpan.FromTicks(-1)));
        int feeAt = tariff.GetRate(boundary);
        int feeAfter = tariff.GetRate(boundary.Add(TimeSpan.FromTicks(1)));

        // Assert
        Assert.Equal(expectedBefore, feeBefore);
        Assert.Equal(expectedFromBoundary, feeAt);
        Assert.Equal(expectedFromBoundary, feeAfter);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(TimeSpan.TicksPerDay - 1)]
    public void GetRate_AtDayEndpoints_ReturnsZero(long ticksSinceMidnight)
    {
        // Arrange
        var tariff = new TollTariff();
        var time = new TimeOnly(ticksSinceMidnight);

        // Act
        int actualFee = tariff.GetRate(time);

        // Assert
        Assert.Equal(0, actualFee);
    }
}
