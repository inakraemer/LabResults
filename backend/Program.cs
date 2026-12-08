using LabResults.Api;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("LabResults")
    ?? throw new InvalidOperationException("Missing 'ConnectionStrings:LabResults' in appsettings.json.");
var labResultsFile = builder.Configuration["LabResultsFile"]
    ?? throw new InvalidOperationException("Missing 'LabResultsFile' in appsettings.json.");

builder.Services.AddDbContext<LabResultsDb>(options => options.UseSqlite(connectionString));

var app = builder.Build();

// On startup: create the database if it doesn't exist, and import the file if it's empty.
// Synchronous calls are fine here: this runs once, before the server accepts requests.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LabResultsDb>();
    db.Database.EnsureCreated();

    if (!db.LabResults.Any())
    {
        var filePath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, labResultsFile));
        var parsed = LabResultParser.ParseFile(filePath);

        if (parsed.SkippedLineNumbers.Count > 0)
        {
            app.Logger.LogWarning(
                "Skipped {Count} line(s) in {File} without {FieldCount} fields: lines {Lines}",
                parsed.SkippedLineNumbers.Count, filePath, LabResultParser.FieldCount,
                string.Join(", ", parsed.SkippedLineNumbers));
        }

        db.LabResults.AddRange(parsed.Results);
        db.SaveChanges();
        app.Logger.LogInformation("Imported {Count} lab results from {File}", parsed.Results.Count, filePath);
    }
}

// GET /api/lab-results                                -> all lab results, in file order
// GET /api/lab-results?patientId=653                  -> only that patient's results
// GET /api/lab-results?sortBy=testName&sortDir=desc   -> sorted (filtering and sorting happen in the database)
app.MapGet("/api/lab-results", async (LabResultsDb db, string? patientId, string? sortBy, string? sortDir) =>
{
    if (!string.IsNullOrEmpty(sortBy) && !LabResultQueries.SortColumns.Contains(sortBy))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["sortBy"] = [$"Must be one of: {string.Join(", ", LabResultQueries.SortColumns)}."],
        });
    }

    if (!string.IsNullOrEmpty(sortDir) && sortDir is not ("asc" or "desc"))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["sortDir"] = ["Must be 'asc' or 'desc'."],
        });
    }

    var results = await db.LabResults
        .AsNoTracking()
        .ForPatient(patientId)
        .SortBy(sortBy, descending: sortDir == "desc")
        .ToListAsync();
    return Results.Ok(results);
});

// GET /api/lab-results/summary -> number of imported rows and the patient IDs (for the dropdown)
app.MapGet("/api/lab-results/summary", async (LabResultsDb db) =>
    new LabResultsSummary(
        ImportedCount: await db.LabResults.CountAsync(),
        PatientIds: await db.LabResults.PatientIds().ToListAsync()));

app.Run();
