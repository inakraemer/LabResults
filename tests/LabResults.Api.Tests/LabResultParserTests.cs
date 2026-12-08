namespace LabResults.Api.Tests;

public class LabResultParserTests
{
    private const string Header =
        "CLINIC_NO|BARCODE|PATIENT_ID|PATIENT_NAME|DOB|GENDER|COLLECTIONDATE|COLLECTIONTIME|" +
        "TESTCODE|TESTNAME|RESULT|UNIT|REFRANGELOW|REFRANGEHIGH|NOTE|NONSPECREFS";

    // Real line from the data file: empty fields and a non-numeric reference range ("<10").
    private const string AluminiumLine =
        "9003|4010000912|651|Mckayla Shannah|1956-01-09|F|2014-11-08|11:10|M5503|Aluminium (plasma)|8|ug/L||<10||";

    [Fact]
    public void Parse_MapsEachFieldToTheRightProperty()
    {
        var parsed = LabResultParser.Parse([Header, AluminiumLine]);

        var result = Assert.Single(parsed.Results);
        Assert.Equal("9003", result.ClinicNo);
        Assert.Equal("4010000912", result.Barcode);
        Assert.Equal("651", result.PatientId);
        Assert.Equal("Mckayla Shannah", result.PatientName);
        Assert.Equal("1956-01-09", result.DateOfBirth);
        Assert.Equal("F", result.Gender);
        Assert.Equal("2014-11-08", result.CollectionDate);
        Assert.Equal("11:10", result.CollectionTime);
        Assert.Equal("M5503", result.TestCode);
        Assert.Equal("Aluminium (plasma)", result.TestName);
        Assert.Equal("8", result.Result);
        Assert.Equal("ug/L", result.Unit);
        Assert.Equal("", result.RefRangeLow);
        Assert.Equal("<10", result.RefRangeHigh);
        Assert.Equal("", result.Note);
        Assert.Equal("", result.NonSpecRefs);
    }

    [Fact]
    public void Parse_SkipsTheHeaderRow()
    {
        var parsed = LabResultParser.Parse([Header]);

        Assert.Empty(parsed.Results);
        Assert.Empty(parsed.SkippedLineNumbers);
    }

    [Fact]
    public void Parse_ReportsLinesWithTheWrongNumberOfFields_AndKeepsTheValidOnes()
    {
        var parsed = LabResultParser.Parse([Header, AluminiumLine, "9003|too|few|fields", AluminiumLine]);

        Assert.Equal(2, parsed.Results.Count);
        Assert.Equal([3], parsed.SkippedLineNumbers); // line 1 = header, line 3 = the broken line
    }

    [Fact]
    public void Parse_IgnoresBlankLines_WithoutReportingThem()
    {
        var parsed = LabResultParser.Parse([Header, AluminiumLine, "", "   "]);

        Assert.Single(parsed.Results);
        Assert.Empty(parsed.SkippedLineNumbers);
    }

    [Fact]
    public void ParseFile_ReadsAllTenRowsFromTheRealDataFile()
    {
        var parsed = LabResultParser.ParseFile("Lab_result.txt");

        Assert.Equal(10, parsed.Results.Count);
        Assert.Empty(parsed.SkippedLineNumbers);
        Assert.Equal("650", parsed.Results[0].PatientId);
        Assert.Equal("Pending", parsed.Results[3].Result);
    }
}
