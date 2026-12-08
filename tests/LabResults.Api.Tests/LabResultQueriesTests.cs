namespace LabResults.Api.Tests;

public class LabResultQueriesTests
{
    // The queries run on IQueryable, so a plain list works the same way as the database here.
    private static readonly IQueryable<LabResult> Results = new[]
    {
        ResultFor("678"),
        ResultFor("653"),
        ResultFor("1000"),
        ResultFor("653"),
        ResultFor("650"),
        ResultFor("653"),
    }.AsQueryable();

    [Fact]
    public void ForPatient_ReturnsOnlyThatPatientsResults()
    {
        var filtered = Results.ForPatient("653").ToList();

        Assert.Equal(3, filtered.Count);
        Assert.All(filtered, r => Assert.Equal("653", r.PatientId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ForPatient_WithoutAPatientId_ReturnsAllResults(string? patientId)
    {
        Assert.Equal(6, Results.ForPatient(patientId).Count());
    }

    [Fact]
    public void ForPatient_WithAnUnknownPatientId_ReturnsNothing()
    {
        Assert.Empty(Results.ForPatient("999"));
    }

    [Fact]
    public void PatientIds_AreUniqueAndInNumericOrder()
    {
        // Alphabetical order would put "1000" first.
        Assert.Equal(["650", "653", "678", "1000"], Results.PatientIds().ToList());
    }

    private static LabResult ResultFor(string patientId) =>
        new("9003", "4010000907", patientId, "Test Patient", "1984-07-04", "F", "2014-11-08", "10:00",
            "T2511", "Thyrotropin", "2.0", "mIU/L", "0.40", "4.0", "", "");
}
