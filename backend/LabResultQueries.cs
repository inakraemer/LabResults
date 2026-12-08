using System.Linq.Expressions;

namespace LabResults.Api;

// Response for GET /api/lab-results/summary: row counts and the patient IDs for the dropdown.
// ImportedCount = rows from the file (still in the database); TotalCount also includes rows added through the API.
public record LabResultsSummary(int ImportedCount, int TotalCount, IReadOnlyList<string> PatientIds);

// Query building blocks. They work on IQueryable, so EF Core turns them into SQL
// and the filtering and sorting happen in the database. Tests can run them on an in-memory list.
public static class LabResultQueries
{
    // The columns the API can sort by (the values allowed in ?sortBy=).
    // Result and reference range are left out: they're text with different units ("2.0 mIU/L",
    // "Pending", "<10"), so sorting them wouldn't mean anything.
    public static readonly IReadOnlyList<string> SortColumns = ["patientId", "patientName", "testName", "collected"];

    // No patientId (null or empty) means all patients.
    public static IQueryable<LabResult> ForPatient(this IQueryable<LabResult> results, string? patientId) =>
        string.IsNullOrWhiteSpace(patientId)
            ? results
            : results.Where(r => r.PatientId == patientId);

    // Sorts by one of SortColumns; no sortBy keeps the file order (Id).
    // Id is always the last tie-breaker, so rows with equal values keep a stable order.
    public static IQueryable<LabResult> SortBy(this IQueryable<LabResult> results, string? sortBy, bool descending)
    {
        var sorted = sortBy switch
        {
            "patientId" => results.OrderBy(r => r.PatientId.Length, descending).ThenBy(r => r.PatientId, descending),
            "patientName" => results.OrderBy(r => r.PatientName, descending),
            "testName" => results.OrderBy(r => r.TestName, descending),
            // yyyy-MM-dd and HH:mm sort correctly as text.
            "collected" => results.OrderBy(r => r.CollectionDate, descending).ThenBy(r => r.CollectionTime, descending),
            null or "" => results.OrderBy(r => r.Id, descending),
            _ => throw new ArgumentException($"Can't sort by '{sortBy}'.", nameof(sortBy)),
        };
        return sorted.ThenBy(r => r.Id);
    }

    // Unique patient IDs in numeric order. The IDs are strings, so sort by length first:
    // "650" before "1000", which plain alphabetical order would get wrong.
    public static IQueryable<string> PatientIds(this IQueryable<LabResult> results) =>
        results
            .Select(r => r.PatientId)
            .Distinct()
            .OrderBy(id => id.Length)
            .ThenBy(id => id);

    // OrderBy / ThenBy with a direction, so SortBy doesn't need an if/else per column.
    private static IOrderedQueryable<T> OrderBy<T, TKey>(
        this IQueryable<T> source, Expression<Func<T, TKey>> key, bool descending) =>
        descending ? source.OrderByDescending(key) : source.OrderBy(key);

    private static IOrderedQueryable<T> ThenBy<T, TKey>(
        this IOrderedQueryable<T> source, Expression<Func<T, TKey>> key, bool descending) =>
        descending ? source.ThenByDescending(key) : source.ThenBy(key);
}
