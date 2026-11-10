using Xunit;

namespace TollFee.Domain.Tests;

public sealed class SwedishTollCalendarTests
{
    [Theory]
    [InlineData(2025, 7, 8)]
    [InlineData(2026, 7, 8)]
    [InlineData(2027, 7, 8)]
    [InlineData(2026, 7, 11)]
    [InlineData(2026, 7, 12)]
    public void GetFreeReason_InJuly_ReturnsJulyBeforeOtherReasons(int year, int month, int day)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(TollFreeReason.July, reason);
    }

    [Theory]
    [InlineData(2026, 11, 9, null)]
    [InlineData(2026, 11, 14, TollFreeReason.Weekend)]
    [InlineData(2026, 11, 15, TollFreeReason.Weekend)]
    public void GetFreeReason_OnOrdinaryWeekdaysAndWeekends_ReturnsExpectedReason(
        int year, int month, int day, TollFreeReason? expectedReason)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(2026, 1, 1, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 1, 6, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 5, 1, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 6, 6, TollFreeReason.Weekend)]
    [InlineData(2026, 12, 25, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 12, 26, TollFreeReason.Weekend)]
    public void GetFreeReason_OnFixedPublicHolidays_ReturnsExpectedPriority(
        int year, int month, int day, TollFreeReason expectedReason)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(2026, 1, 5, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 6, 5, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 12, 24, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 12, 31, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2027, 1, 1, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 6, 30, null)]
    [InlineData(2026, 11, 13, null)]
    [InlineData(2026, 12, 30, null)]
    [InlineData(2024, 2, 29, null)]
    public void GetFreeReason_OnHolidayEvesAndControlDays_ReturnsExpectedReason(
        int year, int month, int day, TollFreeReason? expectedReason)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(2026, 4, 2, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 4, 3, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 4, 5, TollFreeReason.Weekend)]
    [InlineData(2026, 4, 6, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 5, 13, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 5, 14, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 5, 24, TollFreeReason.Weekend)]
    [InlineData(2027, 3, 25, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2027, 3, 26, TollFreeReason.PublicHoliday)]
    [InlineData(2027, 3, 28, TollFreeReason.Weekend)]
    [InlineData(2027, 3, 29, TollFreeReason.PublicHoliday)]
    [InlineData(2027, 5, 5, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2027, 5, 6, TollFreeReason.PublicHoliday)]
    [InlineData(2027, 5, 16, TollFreeReason.Weekend)]
    public void GetFreeReason_AroundEasterHolidays_ReturnsExpectedReason(
        int year, int month, int day, TollFreeReason expectedReason)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(2026, 6, 19, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 6, 20, TollFreeReason.Weekend)]
    [InlineData(2027, 6, 25, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2027, 6, 26, TollFreeReason.Weekend)]
    [InlineData(2026, 10, 30, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2026, 10, 31, TollFreeReason.Weekend)]
    [InlineData(2027, 11, 5, TollFreeReason.DayBeforePublicHoliday)]
    [InlineData(2027, 11, 6, TollFreeReason.Weekend)]
    [InlineData(2026, 6, 18, null)]
    [InlineData(2026, 6, 26, null)]
    [InlineData(2026, 11, 6, null)]
    public void GetFreeReason_AroundSaturdayPublicHolidays_ReturnsExpectedReason(
        int year, int month, int day, TollFreeReason? expectedReason)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(1900, 4, 13, TollFreeReason.PublicHoliday)]
    [InlineData(1900, 4, 20, null)]
    [InlineData(1954, 4, 16, TollFreeReason.PublicHoliday)]
    [InlineData(1954, 4, 23, null)]
    [InlineData(1981, 4, 17, TollFreeReason.PublicHoliday)]
    [InlineData(1981, 4, 24, null)]
    [InlineData(2000, 4, 21, TollFreeReason.PublicHoliday)]
    [InlineData(2000, 4, 28, null)]
    [InlineData(2038, 4, 23, TollFreeReason.PublicHoliday)]
    [InlineData(2038, 4, 16, null)]
    public void GetFreeReason_AroundIndependentEasterFixtures_ReturnsExpectedReason(
        int year, int month, int day, TollFreeReason? expectedReason)
    {
        // Arrange
        // Published Easter dates cover century corrections, epact exceptions and a late Easter.
        // Independent sources and the corresponding Good Fridays are listed in docs/M3_VERIFICATION.md.
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(1497, 3, 26, TollFreeReason.PublicHoliday)]
    [InlineData(1497, 4, 2, null)]
    public void GetFreeReason_BeforeGregorianAdoption_UsesProlepticEaster(
        int year, int month, int day, TollFreeReason? expectedReason)
    {
        // Arrange
        // Independent PTB computation gives Easter on March 28, not April 4, in 1497.
        // This tests the proleptic model, not historical Swedish observances.
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }

    [Theory]
    [InlineData(1, 1, 1, TollFreeReason.PublicHoliday)]
    [InlineData(1, 1, 2, null)]
    [InlineData(9999, 12, 30, null)]
    [InlineData(9999, 12, 31, TollFreeReason.DayBeforePublicHoliday)]
    public void GetFreeReason_AtSupportedDateBounds_ReturnsExpectedReason(
        int year, int month, int day, TollFreeReason? expectedReason)
    {
        // Arrange
        var calendar = new SwedishTollCalendar();
        var date = new DateOnly(year, month, day);

        // Act
        TollFreeReason? reason = calendar.GetFreeReason(date);

        // Assert
        Assert.Equal(expectedReason, reason);
    }
}
