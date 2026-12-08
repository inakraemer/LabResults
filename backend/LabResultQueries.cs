namespace LabResults.Api;

// Response for GET /api/lab-results/summary: the row count and the patient IDs for the dropdown.
public record LabResultsSummary(int ImportedCount, IReadOnlyList<string> PatientIds);

// Query building blocks. They work on IQueryable, so EF Core turns them into SQL
// and the filtering happens in the database. Tests can run them on an in-memory list.
public static class LabResultQueries
{
    // No patientId (null or empty) means all patients.
    public static IQueryable<LabResult> ForPatient(this IQueryable<LabResult> results, string? patientId) =>
        string.IsNullOrWhiteSpace(patientId)
            ? results
            : results.Where(r => r.PatientId == patientId);

    // Unique patient IDs in numeric order. The IDs are strings, so sort by length first:
    // "650" before "1000", which plain alphabetical order would get wrong.
    public static IQueryable<string> PatientIds(this IQueryable<LabResult> results) =>
        results
            .Select(r => r.PatientId)
            .Distinct()
            .OrderBy(id => id.Length)
            .ThenBy(id => id);
}
