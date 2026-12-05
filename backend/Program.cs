using LabResults.Api;

var app = WebApplication.Create(args);

// Path to the data file, relative to this project folder (set in appsettings.json).
var filePath = Path.Combine(app.Environment.ContentRootPath, app.Configuration["LabResultsFile"]!);

// GET /api/lab-results -> all lab results as JSON
app.MapGet("/api/lab-results", () => LabResultParser.ParseFile(filePath));

app.Run();
