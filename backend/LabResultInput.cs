using System.Globalization;

namespace LabResults.Api;

// Request body for POST /api/lab-results (create) and PUT /api/lab-results/{id} (edit).
// A separate type from LabResult, so callers can't set Id or IsImported themselves.
public record LabResultInput(
    string? PatientId,
    string? PatientName,
    string? TestName,
    string? Result,
    string? Unit,
    string? RefRangeLow,
    string? RefRangeHigh,
    string? CollectionDate,
    string? CollectionTime)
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
        if (Required(nameof(CollectionDate), CollectionDate) &&
            !DateOnly.TryParseExact(CollectionDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            errors[nameof(CollectionDate)] = ["Must be a date in the format yyyy-MM-dd."];
        }

        if (Required(nameof(CollectionTime), CollectionTime) &&
            !TimeOnly.TryParseExact(CollectionTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            errors[nameof(CollectionTime)] = ["Must be a time in the format HH:mm."];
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
    }

    // Fields that aren't in the form (clinic, barcode, test code, ...) are stored as empty strings,
    // the same way empty fields in the file are.
    public LabResult ToLabResult() =>
        new(
            ClinicNo: "",
            Barcode: "",
            PatientId: PatientId!.Trim(),
            PatientName: PatientName!.Trim(),
            DateOfBirth: "",
            Gender: "",
            CollectionDate: CollectionDate!,
            CollectionTime: CollectionTime!,
            TestCode: "",
            TestName: TestName!.Trim(),
            Result: Result!.Trim(),
            Unit: Unit?.Trim() ?? "",
            RefRangeLow: RefRangeLow?.Trim() ?? "",
            RefRangeHigh: RefRangeHigh?.Trim() ?? "",
            Note: "",
            NonSpecRefs: "");
}
