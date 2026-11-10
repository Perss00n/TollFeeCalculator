using Xunit;

namespace TollFee.Domain.Tests;

public sealed class TollCalculatorTests
{
    [Theory]
    [InlineData(6, 0, 6, 30, 6, 40, 13)]
    [InlineData(7, 30, 8, 0, 8, 15, 18)]
    public void Calculate_PassagesWithinOneWindow_ChargesMaximumOnce(
        int firstHour, int firstMinute,
        int secondHour, int secondMinute,
        int thirdHour, int thirdMinute,
        int expectedMaximum)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        var date = new DateOnly(2026, 11, 9);
        TimeOnly[] times =
        [
            new(firstHour, firstMinute),
            new(secondHour, secondMinute),
            new(thirdHour, thirdMinute)
        ];

        // Act
        TollCalculation result = calculator.Calculate(date, VehicleType.Car, times);

        // Assert
        Assert.Equal(expectedMaximum, result.TotalSek);
        Assert.Equal(expectedMaximum, result.UncappedTotalSek);
        Assert.Equal(date, result.Date);
        Assert.Equal(VehicleType.Car, result.VehicleType);
        ChargeWindow window = Assert.Single(result.Windows);
        Assert.Equal(1, window.WindowNumber);
        Assert.Equal(times[0], window.Start);
        Assert.Equal(times[0].AddHours(1), window.EndInclusive);
        Assert.Equal(expectedMaximum, window.MaximumFeeSek);
        Assert.Equal(expectedMaximum, window.ChargedFeeSek);
        Assert.Equal(3, result.Passages.Count);
        Assert.All(result.Passages, passage =>
        {
            Assert.Equal(1, passage.WindowNumber);
            Assert.Null(passage.FreeReason);
        });
    }

    [Theory]
    [InlineData(0L, 18, 1)]
    [InlineData(1L, 26, 2)]
    [InlineData(TimeSpan.TicksPerMinute, 26, 2)]
    public void Calculate_AroundSixtyMinuteBoundary_PreservesFullPrecision(
        long ticksAfterHour, int expectedTotal, int expectedWindowCount)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(6, 0), new TimeOnly(7, 0).Add(TimeSpan.FromTicks(ticksAfterHour))];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(expectedTotal, result.TotalSek);
        Assert.Equal(expectedWindowCount, result.Windows.Count);
        Assert.Equal(1, result.Passages[0].WindowNumber);
        Assert.Equal(expectedWindowCount, result.Passages[1].WindowNumber);
        Assert.Equal(new TimeOnly(6, 0), result.Windows[0].Start);
        if (expectedWindowCount == 2)
        {
            Assert.Equal(times[1], result.Windows[1].Start);
            Assert.Equal(8, result.Windows[0].MaximumFeeSek);
            Assert.Equal(18, result.Windows[1].MaximumFeeSek);
        }
    }

    [Fact]
    public void Calculate_PassagesAfterGap_StartsNewAnchoredWindow()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(6, 0), new(8, 0), new(8, 10)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(21, result.TotalSek);
        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(8, 0)], result.Windows.Select(window => window.Start));
        Assert.Equal([8, 13], result.Windows.Select(window => window.MaximumFeeSek));
        Assert.Equal([1, 2, 2], result.Passages.Select(passage => passage.WindowNumber));
    }

    [Fact]
    public void Calculate_ChainedPassages_KeepsFirstPassageAsAnchor()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(6, 0), new(6, 50), new(7, 40)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(31, result.TotalSek);
        Assert.Equal([13, 18], result.Windows.Select(window => window.MaximumFeeSek));
        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(7, 40)], result.Windows.Select(window => window.Start));
        Assert.Equal([1, 1, 2], result.Passages.Select(passage => passage.WindowNumber));
        Assert.Equal([8, 13, 18], result.Passages.Select(passage => passage.FeeBeforeGroupingSek));
    }

    [Fact]
    public void Calculate_SinglePassage_ReturnsOneExplainedWindow()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(7, 0)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(18, result.TotalSek);
        PassageAssessment passage = Assert.Single(result.Passages);
        Assert.Equal(0, passage.OriginalIndex);
        Assert.Equal(new TimeOnly(7, 0), passage.Time);
        Assert.Equal(18, passage.FeeBeforeGroupingSek);
        Assert.Equal(1, passage.WindowNumber);
        Assert.Null(passage.FreeReason);
        ChargeWindow window = Assert.Single(result.Windows);
        Assert.Equal(new TimeOnly(8, 0), window.EndInclusive);
        Assert.Equal(18, window.ChargedFeeSek);
    }

    [Fact]
    public void Calculate_EmptyList_ReturnsEmptyZeroResult()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, []);

        // Assert
        Assert.Empty(result.Passages);
        Assert.Empty(result.Windows);
        Assert.Equal(0, result.UncappedTotalSek);
        Assert.Equal(0, result.TotalSek);
        Assert.Equal(0, result.DailyCapReductionSek);
        Assert.Equal(60, result.AppliedDailyCapSek);
        Assert.False(result.IsDailyCapReached);
    }

    [Fact]
    public void Calculate_OnlyOutsideChargingHours_ReturnsFreePassagesWithoutWindows()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [TimeOnly.MinValue, new(5, 0), new(5, 30), new(18, 30), TimeOnly.MaxValue];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(0, result.TotalSek);
        Assert.Empty(result.Windows);
        Assert.Equal(times, result.Passages.Select(passage => passage.Time));
        Assert.All(result.Passages, passage =>
        {
            Assert.Equal(0, passage.FeeBeforeGroupingSek);
            Assert.Equal(TollFreeReason.OutsideChargingHours, passage.FreeReason);
            Assert.Null(passage.WindowNumber);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Calculate_FreePassageBeforeCharges_DoesNotChangeAnchor(bool includeFreePassage)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = includeFreePassage
            ? [new(5, 50), new(6, 10), new(6, 55)]
            : [new(6, 10), new(6, 55)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(13, result.TotalSek);
        ChargeWindow window = Assert.Single(result.Windows);
        Assert.Equal(new TimeOnly(6, 10), window.Start);
        Assert.Equal(new TimeOnly(7, 10), window.EndInclusive);
        Assert.Equal(times.Length, result.Passages.Count);
        if (includeFreePassage)
        {
            Assert.Equal(0, result.Passages[0].FeeBeforeGroupingSek);
            Assert.Equal(TollFreeReason.OutsideChargingHours, result.Passages[0].FreeReason);
            Assert.Null(result.Passages[0].WindowNumber);
        }

        Assert.All(result.Passages.Where(passage => passage.FeeBeforeGroupingSek > 0),
            passage => Assert.Equal(1, passage.WindowNumber));
    }

    [Fact]
    public void Calculate_FreePassageAfterCharge_DoesNotJoinWindow()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(17, 45), new(18, 30)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(13, result.TotalSek);
        ChargeWindow window = Assert.Single(result.Windows);
        Assert.Equal(new TimeOnly(17, 45), window.Start);
        Assert.Equal(new TimeOnly(18, 45), window.EndInclusive);
        Assert.Equal(2, result.Passages.Count);
        Assert.Equal(1, result.Passages[0].WindowNumber);
        Assert.Null(result.Passages[1].WindowNumber);
        Assert.Equal(0, result.Passages[1].FeeBeforeGroupingSek);
        Assert.Equal(TollFreeReason.OutsideChargingHours, result.Passages[1].FreeReason);
    }

    [Theory]
    [InlineData(2026, 11, 9)]
    [InlineData(2026, 7, 8)]
    public void Calculate_NullPassageList_ThrowsArgumentNullException(int year, int month, int day)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        var date = new DateOnly(year, month, day);

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => calculator.Calculate(date, VehicleType.Car, null!));

        // Assert
        Assert.Equal("passageTimes", exception.ParamName);
    }

    [Theory]
    [InlineData(999, false)]
    [InlineData(999, true)]
    [InlineData(-1, false)]
    [InlineData(-1, true)]
    public void Calculate_UndefinedVehicle_ThrowsEvenOnFreeDate(int vehicleValue, bool inJuly)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        DateOnly date = inJuly ? new(2026, 7, 8) : new(2026, 11, 9);

        // Act
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => calculator.Calculate(date, (VehicleType)vehicleValue, []));

        // Assert
        Assert.Equal("vehicleType", exception.ParamName);
        Assert.Equal((VehicleType)vehicleValue, exception.ActualValue);
    }

    [Theory]
    [InlineData(VehicleType.Car, 18, null)]
    [InlineData(VehicleType.Motorcycle, 0, TollFreeReason.ExemptVehicle)]
    [InlineData(VehicleType.Tractor, 0, TollFreeReason.ExemptVehicle)]
    [InlineData(VehicleType.Emergency, 0, TollFreeReason.ExemptVehicle)]
    [InlineData(VehicleType.Diplomatic, 0, TollFreeReason.ExemptVehicle)]
    [InlineData(VehicleType.Foreign, 0, TollFreeReason.ExemptVehicle)]
    [InlineData(VehicleType.Military, 0, TollFreeReason.ExemptVehicle)]
    public void Calculate_KnownVehicle_AppliesExemption(
        VehicleType vehicleType, int expectedFee, TollFreeReason? expectedReason)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), vehicleType, [new(7, 0)]);

        // Assert
        Assert.Equal(vehicleType, result.VehicleType);
        Assert.Equal(expectedFee, result.TotalSek);
        PassageAssessment passage = Assert.Single(result.Passages);
        Assert.Equal(expectedFee, passage.FeeBeforeGroupingSek);
        Assert.Equal(expectedReason, passage.FreeReason);
        if (expectedFee == 0)
        {
            Assert.Null(passage.WindowNumber);
            Assert.Empty(result.Windows);
        }
        else
        {
            Assert.Equal(1, passage.WindowNumber);
            Assert.Single(result.Windows);
        }
    }

    [Fact]
    public void Calculate_ExemptVehicleInJuly_PrioritizesVehicleOverDateAndTime()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(0, 0), new(7, 0)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 7, 8), VehicleType.Motorcycle, times);

        // Assert
        Assert.Equal(0, result.TotalSek);
        Assert.Empty(result.Windows);
        Assert.Equal(2, result.Passages.Count);
        Assert.All(result.Passages, passage =>
        {
            Assert.Equal(0, passage.FeeBeforeGroupingSek);
            Assert.Equal(TollFreeReason.ExemptVehicle, passage.FreeReason);
            Assert.Null(passage.WindowNumber);
        });
    }

    [Theory]
    [InlineData(2026, 7, 8, TollFreeReason.July)]
    [InlineData(2026, 11, 14, TollFreeReason.Weekend)]
    [InlineData(2026, 4, 3, TollFreeReason.PublicHoliday)]
    [InlineData(2026, 6, 5, TollFreeReason.DayBeforePublicHoliday)]
    public void Calculate_CalendarExemption_PreservesDateReasonForEveryPassage(
        int year, int month, int day, TollFreeReason expectedReason)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        var date = new DateOnly(year, month, day);
        TimeOnly[] times = [new(0, 0), new(7, 0), new(15, 30)];

        // Act
        TollCalculation result = calculator.Calculate(date, VehicleType.Car, times);

        // Assert
        Assert.Equal(date, result.Date);
        Assert.Equal(0, result.TotalSek);
        Assert.Empty(result.Windows);
        Assert.Equal(times, result.Passages.Select(passage => passage.Time));
        Assert.All(result.Passages, passage =>
        {
            Assert.Equal(0, passage.FeeBeforeGroupingSek);
            Assert.Equal(expectedReason, passage.FreeReason);
            Assert.Null(passage.WindowNumber);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Calculate_UnsortedPassages_PreservesInputIndicesAndDuplicateOrder(bool includeDuplicate)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        List<TimeOnly> times = [new(7, 40), new(6, 50), new(6, 0)];
        if (includeDuplicate)
        {
            times.Add(new TimeOnly(6, 50));
        }

        TimeOnly[] originalTimes = [.. times];
        int[] expectedIndices = includeDuplicate ? [2, 1, 3, 0] : [2, 1, 0];
        int?[] expectedWindows = includeDuplicate ? [1, 1, 1, 2] : [1, 1, 2];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(originalTimes, times);
        Assert.Equal(31, result.TotalSek);
        Assert.Equal(expectedIndices, result.Passages.Select(passage => passage.OriginalIndex));
        Assert.Equal(expectedWindows, result.Passages.Select(passage => passage.WindowNumber));
        Assert.Equal(expectedIndices.Select(index => originalTimes[index]), result.Passages.Select(passage => passage.Time));
        Assert.Equal([13, 18], result.Windows.Select(window => window.MaximumFeeSek));
        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(7, 40)], result.Windows.Select(window => window.Start));
    }

    [Fact]
    public void Calculate_InputChangedAfterCall_KeepsResultSnapshot()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        List<TimeOnly> times = [new(7, 40), new(6, 0), new(6, 50)];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);
        times[0] = new TimeOnly(12, 0);
        times.Clear();

        // Assert
        Assert.Equal(31, result.TotalSek);
        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(6, 50), new TimeOnly(7, 40)],
            result.Passages.Select(passage => passage.Time));
        Assert.Equal([1, 2, 0], result.Passages.Select(passage => passage.OriginalIndex));
        Assert.Equal([13, 18], result.Windows.Select(window => window.ChargedFeeSek));
    }

    [Fact]
    public void Calculate_ReturnedCollections_RejectMutationThroughListInterfaces()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TollCalculation result = calculator.Calculate(
            new DateOnly(2026, 11, 9), VehicleType.Car, [new(6, 0), new(7, 40)]);
        IList<PassageAssessment> passages = Assert.IsType<IList<PassageAssessment>>(result.Passages, exactMatch: false);
        IList<ChargeWindow> windows = Assert.IsType<IList<ChargeWindow>>(result.Windows, exactMatch: false);

        // Act
        Exception? passageError = Record.Exception(() => passages[0] = passages[1]);
        Exception? windowError = Record.Exception(() => windows.Clear());

        // Assert
        Assert.IsType<NotSupportedException>(passageError);
        Assert.IsType<NotSupportedException>(windowError);
        Assert.Equal(2, result.Passages.Count);
        Assert.Equal(2, result.Windows.Count);
        Assert.Equal(new TimeOnly(6, 0), result.Passages[0].Time);
        Assert.Equal(26, result.TotalSek);
    }

    public static TheoryData<TimeOnly[], int[], int[], int, int, int, bool> DailyCapCases => new()
    {
        {
            [new(6, 0), new(7, 1), new(8, 2), new(9, 3)],
            [8, 18, 13, 8], [8, 18, 13, 8], 47, 47, 0, false
        },
        {
            [new(6, 0), new(7, 1), new(8, 2), new(9, 3), new(17, 0)],
            [8, 18, 13, 8, 13], [8, 18, 13, 8, 13], 60, 60, 0, true
        },
        {
            [new(6, 0), new(7, 1), new(8, 2), new(9, 3), new(15, 30)],
            [8, 18, 13, 8, 18], [8, 18, 13, 8, 13], 65, 60, 5, true
        }
    };

    [Theory]
    [MemberData(nameof(DailyCapCases))]
    public void Calculate_AroundDailyCap_ReturnsConsistentChronologicalCharges(
        TimeOnly[] times, int[] expectedMaximums, int[] expectedCharges,
        int expectedUncapped, int expectedTotal, int expectedReduction, bool expectedCapReached)
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(expectedMaximums, result.Windows.Select(window => window.MaximumFeeSek));
        Assert.Equal(expectedCharges, result.Windows.Select(window => window.ChargedFeeSek));
        Assert.Equal(times, result.Windows.Select(window => window.Start));
        Assert.Equal(expectedUncapped, result.UncappedTotalSek);
        Assert.Equal(expectedTotal, result.TotalSek);
        Assert.Equal(expectedReduction, result.DailyCapReductionSek);
        Assert.Equal(expectedCapReached, result.IsDailyCapReached);
        Assert.Equal(60, result.AppliedDailyCapSek);
        Assert.Equal(result.UncappedTotalSek, result.Windows.Sum(window => window.MaximumFeeSek));
        Assert.Equal(result.TotalSek, result.Windows.Sum(window => window.ChargedFeeSek));
        Assert.InRange(result.TotalSek, 0, 60);
        Assert.Equal(times.Length, result.Passages.Count);
        Assert.Equal(Enumerable.Range(1, times.Length), result.Windows.Select(window => window.WindowNumber));
        Assert.Equal(Enumerable.Range(1, times.Length).Select(number => (int?)number),
            result.Passages.Select(passage => passage.WindowNumber));
    }

    [Fact]
    public void Calculate_PassagesAfterCap_KeepsTheirFeesAndWindows()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times =
        [
            new(6, 0), new(7, 1), new(8, 2), new(9, 3), new(15, 30),
            new(16, 31), new(18, 0), new(18, 30)
        ];

        // Act
        TollCalculation result = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Assert
        Assert.Equal(91, result.UncappedTotalSek);
        Assert.Equal(60, result.TotalSek);
        Assert.Equal(31, result.DailyCapReductionSek);
        Assert.True(result.IsDailyCapReached);
        Assert.Equal(times, result.Passages.Select(passage => passage.Time));
        Assert.Equal([8, 18, 13, 8, 18, 18, 8], result.Windows.Select(window => window.MaximumFeeSek));
        Assert.Equal([8, 18, 13, 8, 13, 0, 0], result.Windows.Select(window => window.ChargedFeeSek));
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, null], result.Passages.Select(passage => passage.WindowNumber));
        Assert.Equal(18, result.Passages[5].FeeBeforeGroupingSek);
        Assert.Null(result.Passages[5].FreeReason);
        Assert.Equal(8, result.Passages[6].FeeBeforeGroupingSek);
        Assert.Null(result.Passages[6].FreeReason);
        Assert.Equal(TollFreeReason.OutsideChargingHours, result.Passages[7].FreeReason);
    }

    [Fact]
    public void Calculate_NextDayAfterFreeTimes_StartsIndependentWindow()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();

        // Act
        TollCalculation first = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, [new(0, 0), new(23, 59)]);
        TollCalculation second = calculator.Calculate(new DateOnly(2026, 11, 10), VehicleType.Car, [new(6, 0)]);

        // Assert
        Assert.Equal(0, first.TotalSek);
        Assert.Empty(first.Windows);
        Assert.Equal(2, first.Passages.Count);
        Assert.Equal(8, second.TotalSek);
        ChargeWindow window = Assert.Single(second.Windows);
        Assert.Equal(1, window.WindowNumber);
        Assert.Equal(new TimeOnly(6, 0), window.Start);
        Assert.Equal(new DateOnly(2026, 11, 10), second.Date);
    }

    [Fact]
    public void Calculate_CappedRunsOnConsecutiveDays_HasSeparateDailyLimits()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        TimeOnly[] times = [new(6, 0), new(7, 1), new(8, 2), new(9, 3), new(15, 30)];

        // Act
        TollCalculation first = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, times);
        TollCalculation second = calculator.Calculate(new DateOnly(2026, 11, 10), VehicleType.Car, times);

        // Assert
        Assert.Equal(65, first.UncappedTotalSek);
        Assert.Equal(60, first.TotalSek);
        Assert.Equal(65, second.UncappedTotalSek);
        Assert.Equal(60, second.TotalSek);
        Assert.Equal([8, 18, 13, 8, 13], first.Windows.Select(window => window.ChargedFeeSek));
        Assert.Equal([8, 18, 13, 8, 13], second.Windows.Select(window => window.ChargedFeeSek));
        Assert.Equal(new DateOnly(2026, 11, 9), first.Date);
        Assert.Equal(new DateOnly(2026, 11, 10), second.Date);
    }

    [Fact]
    public void Calculate_VehicleChangesBetweenCalls_DoesNotRetainExemption()
    {
        // Arrange
        TollCalculator calculator = CreateCalculator();
        var date = new DateOnly(2026, 11, 9);
        TimeOnly[] times = [new(7, 0)];

        // Act
        TollCalculation car = calculator.Calculate(date, VehicleType.Car, times);
        TollCalculation motorcycle = calculator.Calculate(date, VehicleType.Motorcycle, times);
        TollCalculation carAgain = calculator.Calculate(date, VehicleType.Car, times);

        // Assert
        Assert.Equal(18, car.TotalSek);
        Assert.Equal(0, motorcycle.TotalSek);
        Assert.Empty(motorcycle.Windows);
        Assert.Equal(TollFreeReason.ExemptVehicle, Assert.Single(motorcycle.Passages).FreeReason);
        Assert.Equal(18, carAgain.TotalSek);
        Assert.Null(Assert.Single(car.Passages).FreeReason);
        Assert.Null(Assert.Single(carAgain.Passages).FreeReason);
    }

    private static TollCalculator CreateCalculator() => new(new TollTariff(), new SwedishTollCalendar());
}
