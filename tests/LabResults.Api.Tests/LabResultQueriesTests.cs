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

    // Rows for the sorting tests. Ids are given in file order.
    private static readonly IQueryable<LabResult> Unsorted = new[]
    {
        ResultFor("678", id: 1, name: "Linden Robena", test: "Sodium", date: "2014-11-08", time: "10:30"),
        ResultFor("650", id: 2, name: "Benjy Odetta", test: "PTH", date: "2014-11-09", time: "09:00"),
        ResultFor("1000", id: 3, name: "Anna Andersson", test: "Potassium", date: "2014-11-08", time: "11:10"),
        ResultFor("650", id: 4, name: "Benjy Odetta", test: "Iron", date: "2014-11-08", time: "10:00"),
    }.AsQueryable();

    [Fact]
    public void SortBy_WithoutAColumn_KeepsTheFileOrder()
    {
        Assert.Equal([1, 2, 3, 4], Unsorted.SortBy(null, descending: false).Select(r => r.Id));
    }

    [Fact]
    public void SortBy_PatientId_SortsNumerically()
    {
        var ids = Unsorted.SortBy("patientId", descending: false).Select(r => r.PatientId);

        Assert.Equal(["650", "650", "678", "1000"], ids);
    }

    [Fact]
    public void SortBy_TestName_Descending_SortsZToA()
    {
        var tests = Unsorted.SortBy("testName", descending: true).Select(r => r.TestName);

        Assert.Equal(["Sodium", "PTH", "Potassium", "Iron"], tests);
    }

    [Fact]
    public void SortBy_Collected_SortsByDateThenTime()
    {
        var ids = Unsorted.SortBy("collected", descending: false).Select(r => r.Id);

        Assert.Equal([4, 1, 3, 2], ids); // 11-08 10:00, 11-08 10:30, 11-08 11:10, 11-09 09:00
    }

    [Fact]
    public void SortBy_EqualValues_AreOrderedById()
    {
        var ids = Unsorted.SortBy("patientName", descending: false).Select(r => r.Id);

        Assert.Equal([3, 2, 4, 1], ids); // both "Benjy Odetta" rows: Id 2 before Id 4
    }

    [Fact]
    public void SortBy_AnUnknownColumn_Throws()
    {
        Assert.Throws<ArgumentException>(() => Unsorted.SortBy("result", descending: false));
    }

    [Fact]
    public void SortColumns_AreAllSupportedBySortBy()
    {
        Assert.All(LabResultQueries.SortColumns, column => Unsorted.SortBy(column, descending: false).ToList());
    }

    private static LabResult ResultFor(
        string patientId,
        int id = 0,
        string name = "Test Patient",
        string test = "Thyrotropin",
        string date = "2014-11-08",
        string time = "10:00") =>
        new("9003", "4010000907", patientId, name, "1984-07-04", "F", date, time,
            "T2511", test, "2.0", "mIU/L", "0.40", "4.0", "", "")
        {
            Id = id,
        };
}
