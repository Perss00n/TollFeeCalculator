using TollFee.Application.Calculations;
using TollFee.Domain;
using Xunit;

namespace TollFee.Application.Tests;

public sealed class CalculateDailyTollTests
{
    [Fact]
    public void Execute_ValidRequest_ReturnsCompleteDomainCalculation()
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        var date = new DateOnly(2026, 11, 9);
        var request = new DailyTollRequest(date, VehicleType.Car, [new(6, 0), new(6, 50), new(7, 40)]);

        // Act
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.True(response.IsSuccess);
        Assert.Empty(response.Errors);
        TollCalculation calculation = Assert.IsType<TollCalculation>(response.Calculation);
        Assert.Equal(date, calculation.Date);
        Assert.Equal(VehicleType.Car, calculation.VehicleType);
        Assert.Equal(31, calculation.TotalSek);
        Assert.Equal(3, calculation.Passages.Count);
        Assert.Equal([13, 18], calculation.Windows.Select(window => window.MaximumFeeSek));
        Assert.Equal([1, 1, 2], calculation.Passages.Select(passage => passage.WindowNumber));
    }

    [Fact]
    public void Execute_NullRequest_ReturnsRequestError()
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();

        // Act
        DailyTollResponse response = useCase.Execute(null);

        // Assert
        Assert.False(response.IsSuccess);
        Assert.Null(response.Calculation);
        KeyValuePair<string, string> error = Assert.Single(response.Errors);
        Assert.Equal("Request", error.Key);
        Assert.Equal("Beräkningsunderlag saknas.", error.Value);
    }

    [Theory]
    [InlineData("Date", "Ange datum.")]
    [InlineData("VehicleType", "Välj fordonstyp.")]
    [InlineData("PassageTimes", "Passagelistan saknas.")]
    public void Execute_MissingRequiredField_ReturnsMatchingFieldError(string field, string expectedMessage)
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        var request = new DailyTollRequest(
            field == "Date" ? null : new DateOnly(2026, 11, 9),
            field == "VehicleType" ? null : VehicleType.Car,
            field == "PassageTimes" ? null : [new(7, 0)]);

        // Act
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.False(response.IsSuccess);
        Assert.Null(response.Calculation);
        KeyValuePair<string, string> error = Assert.Single(response.Errors);
        Assert.Equal(field, error.Key);
        Assert.Equal(expectedMessage, error.Value);
    }

    [Theory]
    [InlineData(11, 9)]
    [InlineData(7, 8)]
    public void Execute_UndefinedVehicle_ReturnsErrorRegardlessOfDate(int month, int day)
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        var request = new DailyTollRequest(new DateOnly(2026, month, day), (VehicleType)999, [new(7, 0)]);

        // Act
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.False(response.IsSuccess);
        Assert.Null(response.Calculation);
        KeyValuePair<string, string> error = Assert.Single(response.Errors);
        Assert.Equal("VehicleType", error.Key);
        Assert.Equal("Välj en giltig fordonstyp.", error.Value);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void Execute_IncompleteTime_ReturnsOriginalRowIndexWithoutPartialResult(bool mixedTimes, int expectedIndex)
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        TimeOnly?[] times = mixedTimes ? [new(7, 40), null, new(6, 0)] : [null];
        var request = new DailyTollRequest(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Act
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.False(response.IsSuccess);
        Assert.Null(response.Calculation);
        KeyValuePair<string, string> error = Assert.Single(response.Errors);
        Assert.Equal($"PassageTimes[{expectedIndex}]", error.Key);
        Assert.Equal("Ange tid för passagen.", error.Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Execute_MultipleInvalidFields_ReturnsAllRelevantErrors(bool missingList)
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        var request = new DailyTollRequest(
            null, missingList ? null : (VehicleType)999,
            missingList ? null : [null, new(7, 0), null]);
        Dictionary<string, string> expected = missingList
            ? new()
            {
                ["Date"] = "Ange datum.",
                ["VehicleType"] = "Välj fordonstyp.",
                ["PassageTimes"] = "Passagelistan saknas."
            }
            : new()
            {
                ["Date"] = "Ange datum.",
                ["VehicleType"] = "Välj en giltig fordonstyp.",
                ["PassageTimes[0]"] = "Ange tid för passagen.",
                ["PassageTimes[2]"] = "Ange tid för passagen."
            };

        // Act
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.False(response.IsSuccess);
        Assert.Null(response.Calculation);
        Assert.Equal(expected.Count, response.Errors.Count);
        foreach (KeyValuePair<string, string> error in expected)
        {
            Assert.Equal(error.Value, response.Errors[error.Key]);
        }
    }

    [Fact]
    public void Execute_RequestSourceChanged_UsesOriginalSnapshot()
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        List<TimeOnly?> times = [new(7, 40), new(6, 0), new(6, 50)];
        var request = new DailyTollRequest(new DateOnly(2026, 11, 9), VehicleType.Car, times);

        // Act
        times.Clear();
        times.Add(null);
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.True(response.IsSuccess);
        Assert.Empty(response.Errors);
        TollCalculation calculation = Assert.IsType<TollCalculation>(response.Calculation);
        Assert.Equal(31, calculation.TotalSek);
        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(6, 50), new TimeOnly(7, 40)],
            calculation.Passages.Select(passage => passage.Time));
        Assert.Equal([1, 2, 0], calculation.Passages.Select(passage => passage.OriginalIndex));
    }

    public static TheoryData<VehicleType, TimeOnly?[], int> AdditionalValidRequests => new()
    {
        { VehicleType.Car, [], 0 },
        { VehicleType.Car, [new(5, 0), new(18, 30)], 0 },
        { VehicleType.Motorcycle, [new(7, 0)], 0 },
        { VehicleType.Car, [new(6, 0), new(7, 1), new(8, 2), new(9, 3), new(15, 30)], 60 }
    };

    [Theory]
    [MemberData(nameof(AdditionalValidRequests))]
    public void Execute_ValidBoundaryRequest_ReturnsDomainResultWithoutErrors(
        VehicleType vehicleType, TimeOnly?[] times, int expectedTotal)
    {
        // Arrange
        CalculateDailyToll useCase = CreateUseCase();
        var request = new DailyTollRequest(new DateOnly(2026, 11, 9), vehicleType, times);

        // Act
        DailyTollResponse response = useCase.Execute(request);

        // Assert
        Assert.True(response.IsSuccess);
        Assert.Empty(response.Errors);
        TollCalculation calculation = Assert.IsType<TollCalculation>(response.Calculation);
        Assert.Equal(expectedTotal, calculation.TotalSek);
        Assert.Equal(vehicleType, calculation.VehicleType);
        Assert.Equal(times.Length, calculation.Passages.Count);
    }

    private static CalculateDailyToll CreateUseCase() => new(new TollCalculator(new TollTariff(), new SwedishTollCalendar()));
}
