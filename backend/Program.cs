using LabResults.Api;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register the SQLite database (connection string in appsettings.json).
builder.Services.AddDbContext<LabResultsDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("LabResults")));

var app = builder.Build();

// On startup: create the database if it doesn't exist, and import the file if it's empty.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LabResultsDb>();
    db.Database.EnsureCreated();

    if (!db.LabResults.Any())
    {
        var filePath = Path.Combine(app.Environment.ContentRootPath, app.Configuration["LabResultsFile"]!);
        db.LabResults.AddRange(LabResultParser.ParseFile(filePath));
        db.SaveChanges();
    }
}

// GET /api/lab-results -> all lab results from the database as JSON
app.MapGet("/api/lab-results", (LabResultsDb db) =>
    db.LabResults.AsNoTracking().OrderBy(r => r.Id).ToListAsync());

app.Run();
