using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CampusBook.Data;

/// <summary>
/// Used only by "dotnet ef" so migrations can be added without starting the API (no secrets needed).
/// To point at another DB: set env var CAMPUSBOOK_DESIGN_CONNECTION.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CampusBookDbContext>
{
    public CampusBookDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("CAMPUSBOOK_DESIGN_CONNECTION")
                 ?? "Server=(localdb)\\mssqllocaldb;Database=CampusBook;Trusted_Connection=True;TrustServerCertificate=True";
        return new CampusBookDbContext(new DbContextOptionsBuilder<CampusBookDbContext>().UseSqlServer(cs).Options);
    }
}
