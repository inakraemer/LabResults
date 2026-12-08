namespace LabResults.Api.Tests;

public class LabResultInputTests
{
    private static readonly LabResultInput Valid = new(
        PatientId: "700",
        PatientName: "Test Person",
        TestName: "Glucose",
        Result: "5.4",
        Unit: "mmol/L",
        RefRangeLow: "4.0",
        RefRangeHigh: "6.0",
        CollectionDate: "2014-11-09",
        CollectionTime: "08:15");

    [Fact]
    public void Validate_AValidInput_HasNoErrors()
    {
        Assert.Empty(Valid.Validate());
    }

    [Fact]
    public void Validate_OptionalFieldsCanBeEmpty()
    {
        var input = Valid with { Unit = null, RefRangeLow = "", RefRangeHigh = null };

        Assert.Empty(input.Validate());
    }

    [Fact]
    public void Validate_AnEmptyInput_ReportsEveryRequiredField()
    {
        var input = new LabResultInput(null, null, null, null, null, null, null, null, null);

        Assert.Equal(
            ["CollectionDate", "CollectionTime", "PatientId", "PatientName", "Result", "TestName"],
            input.Validate().Keys.Order());
    }

    [Theory]
    [InlineData("65a")]
    [InlineData("-1")]
    [InlineData("6 5")]
    public void Validate_APatientIdWithNonDigits_IsAnError(string patientId)
    {
        var errors = (Valid with { PatientId = patientId }).Validate();

        Assert.Equal(["Must contain only digits."], errors["PatientId"]);
    }

    [Theory]
    [InlineData("09/11/2014")]
    [InlineData("2014-13-01")]
    [InlineData("2014-11-9")]
    public void Validate_ADateInAnotherFormat_IsAnError(string date)
    {
        Assert.Contains("CollectionDate", (Valid with { CollectionDate = date }).Validate().Keys);
    }

    [Theory]
    [InlineData("8am")]
    [InlineData("25:00")]
    [InlineData("08:15:00")]
    public void Validate_ATimeInAnotherFormat_IsAnError(string time)
    {
        Assert.Contains("CollectionTime", (Valid with { CollectionTime = time }).Validate().Keys);
    }

    [Fact]
    public void ToLabResult_TrimsTheInput_AndIsNotMarkedAsImported()
    {
        var result = (Valid with { PatientId = " 700 ", TestName = " Glucose " }).ToLabResult();

        Assert.Equal("700", result.PatientId);
        Assert.Equal("Glucose", result.TestName);
        Assert.False(result.IsImported);
        Assert.Equal("", result.Barcode); // fields that aren't in the form are empty, like in the file
    }
}
