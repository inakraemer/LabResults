using Microsoft.EntityFrameworkCore;

namespace LabResults.Api;

// The SQLite database. Each DbSet is a table.
public class LabResultsDb(DbContextOptions<LabResultsDb> options) : DbContext(options)
{
    public DbSet<LabResult> LabResults => Set<LabResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite compares text case-sensitively by default ("PTH" before "Potassium").
        // NOCASE makes sorting on the text columns alphabetical, ignoring upper/lower case.
        modelBuilder.Entity<LabResult>(entity =>
        {
            entity.Property(r => r.PatientName).UseCollation("NOCASE");
            entity.Property(r => r.TestName).UseCollation("NOCASE");
        });
    }
}
