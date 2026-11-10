using TollFee.Application.Calculations;
using TollFee.Domain;
using Xunit;

namespace TollFee.Application.Tests;

public sealed class DailyTollResponseTests
{
    [Fact]
    public void Success_WithCalculation_PreservesOriginalInstance()
    {
        // Arrange
        var calculator = new TollCalculator(new TollTariff(), new SwedishTollCalendar());
        TollCalculation calculation = calculator.Calculate(new DateOnly(2026, 11, 9), VehicleType.Car, [new(7, 0)]);

        // Act
        DailyTollResponse response = DailyTollResponse.Success(calculation);

        // Assert
        Assert.True(response.IsSuccess);
        Assert.Same(calculation, response.Calculation);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void Success_NullCalculation_RejectsEmptySuccessState()
    {
        // Arrange
        TollCalculation? calculation = null;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => DailyTollResponse.Success(calculation!));

        // Assert
        Assert.Equal("calculation", exception.ParamName);
    }

    [Fact]
    public void Invalid_NullErrors_RejectsMissingFailureDetails()
    {
        // Arrange
        IReadOnlyDictionary<string, string>? errors = null;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => DailyTollResponse.Invalid(errors!));

        // Assert
        Assert.Equal("errors", exception.ParamName);
    }

    [Fact]
    public void Invalid_EmptyErrors_RejectsFailureWithoutErrors()
    {
        // Arrange
        var errors = new Dictionary<string, string>();

        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(() => DailyTollResponse.Invalid(errors));

        // Assert
        Assert.Equal("errors", exception.ParamName);
    }

    [Fact]
    public void Invalid_MutableErrorSource_KeepsReadOnlySnapshot()
    {
        // Arrange
        var errors = new Dictionary<string, string> { ["Date"] = "Ange datum." };
        DailyTollResponse response = DailyTollResponse.Invalid(errors);
        IDictionary<string, string> exposed = Assert.IsType<IDictionary<string, string>>(response.Errors, exactMatch: false);

        // Act
        errors["Date"] = "Ändrat meddelande.";
        errors.Clear();
        Exception? mutationError = Record.Exception(() => exposed["Date"] = "Ändrat meddelande.");

        // Assert
        Assert.IsType<NotSupportedException>(mutationError);
        Assert.False(response.IsSuccess);
        Assert.Null(response.Calculation);
        KeyValuePair<string, string> error = Assert.Single(response.Errors);
        Assert.Equal("Date", error.Key);
        Assert.Equal("Ange datum.", error.Value);
    }
}
