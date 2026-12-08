using System.Globalization;

namespace LabResults.Api;

// Request body for POST /api/lab-results (create) and PUT /api/lab-results/{id} (edit).
// The same 16 fields as LabResult, in the same order. A separate type, so callers can't set
// Id or IsImported themselves, and so missing fields (null) can be reported instead of crashing.
public record LabResultInput(
    string? ClinicNo,
    string? Barcode,
    string? PatientId,
    string? PatientName,
    string? DateOfBirth,
    string? Gender,
    string? CollectionDate,
    string? CollectionTime,
    string? TestCode,
    string? TestName,
    string? Result,
    string? Unit,
    string? RefRangeLow,
    string? RefRangeHigh,
    string? Note,
    string? NonSpecRefs)
{
    // Returns an error message per invalid field; empty if everything is valid.
    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        Required(nameof(PatientName), PatientName);
        Required(nameof(TestName), TestName);
        Required(nameof(Result), Result);

        // Patient IDs are numbers in the file, and the numeric sorting relies on that.
        if (Required(nameof(PatientId), PatientId) && !PatientId!.Trim().All(char.IsAsciiDigit))
        {
            errors[nameof(PatientId)] = ["Must contain only digits."];
        }

        // Same formats as the file, so dates and times sort correctly as text.
        if (Required(nameof(CollectionDate), CollectionDate) && !IsDate(CollectionDate))
        {
            errors[nameof(CollectionDate)] = ["Must be a date in the format yyyy-MM-dd."];
        }

        if (Required(nameof(CollectionTime), CollectionTime) &&
            !TimeOnly.TryParseExact(CollectionTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            errors[nameof(CollectionTime)] = ["Must be a time in the format HH:mm."];
        }

        // Date of birth is optional, but when it's given it must be a date like the others.
        if (!string.IsNullOrWhiteSpace(DateOfBirth) && !IsDate(DateOfBirth))
        {
            errors[nameof(DateOfBirth)] = ["Must be a date in the format yyyy-MM-dd."];
        }

        return errors;

        bool Required(string field, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            errors[field] = ["Is required."];
            return false;
        }

        static bool IsDate(string? value) =>
            DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    // Trims every field; fields that weren't sent become empty strings, like empty fields in the file.
    public LabResult ToLabResult() =>
        new(
            ClinicNo: Clean(ClinicNo),
            Barcode: Clean(Barcode),
            PatientId: Clean(PatientId),
            PatientName: Clean(PatientName),
            DateOfBirth: Clean(DateOfBirth),
            Gender: Clean(Gender),
            CollectionDate: Clean(CollectionDate),
            CollectionTime: Clean(CollectionTime),
            TestCode: Clean(TestCode),
            TestName: Clean(TestName),
            Result: Clean(Result),
            Unit: Clean(Unit),
            RefRangeLow: Clean(RefRangeLow),
            RefRangeHigh: Clean(RefRangeHigh),
            Note: Clean(Note),
            NonSpecRefs: Clean(NonSpecRefs));

    private static string Clean(string? value) => value?.Trim() ?? "";
}
