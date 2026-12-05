using Microsoft.EntityFrameworkCore;

namespace LabResults.Api;

// The SQLite database. Each DbSet is a table.
public class LabResultsDb(DbContextOptions<LabResultsDb> options) : DbContext(options)
{
    public DbSet<LabResult> LabResults => Set<LabResult>();
}
