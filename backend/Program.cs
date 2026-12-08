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

// GET /api/lab-results -> all lab results from the database as JSON
app.MapGet("/api/lab-results", (LabResultsDb db) =>
    db.LabResults.AsNoTracking().OrderBy(r => r.Id).ToListAsync());

app.Run();
