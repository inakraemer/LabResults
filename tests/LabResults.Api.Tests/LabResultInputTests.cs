namespace LabResults.Api.Tests;

public class LabResultInputTests
{
    private static readonly LabResultInput Valid = new(
        ClinicNo: "9003",
        Barcode: "4010000999",
        PatientId: "700",
        PatientName: "Test Person",
        DateOfBirth: "1980-05-01",
        Gender: "F",
        CollectionDate: "2014-11-09",
        CollectionTime: "08:15",
        TestCode: "B1000",
        TestName: "Glucose",
        Result: "5.4",
        Unit: "mmol/L",
        RefRangeLow: "4.0",
        RefRangeHigh: "6.0",
        Note: "",
        NonSpecRefs: "");

    private static readonly LabResultInput Empty =
        new(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);

    [Fact]
    public void Validate_AValidInput_HasNoErrors()
    {
        Assert.Empty(Valid.Validate());
    }

    [Fact]
    public void Validate_OptionalFieldsCanBeEmpty()
    {
        var input = Valid with
        {
            ClinicNo = null,
            Barcode = "",
            DateOfBirth = null,
            Gender = "",
            TestCode = null,
            Unit = null,
            RefRangeLow = "",
            RefRangeHigh = null,
            Note = null,
            NonSpecRefs = "",
        };

        Assert.Empty(input.Validate());
    }

    [Fact]
    public void Validate_AnEmptyInput_ReportsEveryRequiredField()
    {
        Assert.Equal(
            ["CollectionDate", "CollectionTime", "PatientId", "PatientName", "Result", "TestName"],
            Empty.Validate().Keys.Order());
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
    [InlineData("01/05/1980")]
    [InlineData("1980-5-1")]
    public void Validate_ADateOfBirthInAnotherFormat_IsAnError(string date)
    {
        Assert.Contains("DateOfBirth", (Valid with { DateOfBirth = date }).Validate().Keys);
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
    }

    [Fact]
    public void ToLabResult_FieldsThatWereNotSent_BecomeEmptyStrings()
    {
        var result = (Valid with { Barcode = null, Note = null }).ToLabResult();

        Assert.Equal("", result.Barcode); // like empty fields in the file
        Assert.Equal("", result.Note);
    }
}
