namespace LabResults.Api.Models;

// One line of Lab_result.txt. Same order as the header row in the file.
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
    string NonSpecRefs);
