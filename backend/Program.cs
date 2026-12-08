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

        db.LabResults.AddRange(parsed.Results.Select(r => r with { IsImported = true }));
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

// GET /api/lab-results/summary -> row counts and the patient IDs (for the dropdown)
app.MapGet("/api/lab-results/summary", async (LabResultsDb db) =>
    new LabResultsSummary(
        ImportedCount: await db.LabResults.CountAsync(r => r.IsImported),
        TotalCount: await db.LabResults.CountAsync(),
        PatientIds: await db.LabResults.PatientIds().ToListAsync()));

// POST /api/lab-results -> add a lab result; 201 with the saved row, or 400 with an error per field
app.MapPost("/api/lab-results", async (LabResultsDb db, LabResultInput input) =>
{
    var errors = input.Validate();
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var labResult = input.ToLabResult();
    db.LabResults.Add(labResult);
    await db.SaveChangesAsync();
    return Results.Created($"/api/lab-results/{labResult.Id}", labResult);
});

// PUT /api/lab-results/5 -> edit the fields in the form; 200 with the updated row, 400 with an error per field,
// or 404 if there is no row with that id. Other fields (clinic, barcode, ...) and IsImported are kept as they are.
app.MapPut("/api/lab-results/{id:int}", async (LabResultsDb db, int id, LabResultInput input) =>
{
    var errors = input.Validate();
    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    // ToLabResult trims the input the same way as when creating a row.
    var values = input.ToLabResult();
    var updated = await db.LabResults
        .Where(r => r.Id == id)
        .ExecuteUpdateAsync(set => set
            .SetProperty(r => r.PatientId, values.PatientId)
            .SetProperty(r => r.PatientName, values.PatientName)
            .SetProperty(r => r.TestName, values.TestName)
            .SetProperty(r => r.Result, values.Result)
            .SetProperty(r => r.Unit, values.Unit)
            .SetProperty(r => r.RefRangeLow, values.RefRangeLow)
            .SetProperty(r => r.RefRangeHigh, values.RefRangeHigh)
            .SetProperty(r => r.CollectionDate, values.CollectionDate)
            .SetProperty(r => r.CollectionTime, values.CollectionTime));

    if (updated == 0)
    {
        return Results.NotFound();
    }

    return Results.Ok(await db.LabResults.AsNoTracking().SingleAsync(r => r.Id == id));
});

// DELETE /api/lab-results/5 -> delete one lab result; 204 if deleted, 404 if there is no row with that id
app.MapDelete("/api/lab-results/{id:int}", async (LabResultsDb db, int id) =>
{
    var deleted = await db.LabResults.Where(r => r.Id == id).ExecuteDeleteAsync();
    return deleted > 0 ? Results.NoContent() : Results.NotFound();
});

app.Run();
