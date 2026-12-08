namespace LabResults.Api;

// One line of Lab_result.txt (same order as the header row), and one row in the database.
// Id is the primary key; SQLite fills it in when the row is saved.
public record LabResult(
    string ClinicNo,
    string Barcode,
    string PatientId,
    string PatientName,
    string DateOfBirth,
    string Gender,
    string CollectionDate,
    string CollectionTime,
    string TestCode,
    string TestName,
    string Result,
    string Unit,
    string RefRangeLow,
    string RefRangeHigh,
    string Note,
    string NonSpecRefs)
{
    public int Id { get; set; }

    // True for rows imported from the file, false for rows added through the API.
    public bool IsImported { get; set; }
}
