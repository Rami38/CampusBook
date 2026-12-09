using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Mvc.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options), IDataProtectionKeyContext
{
    // Keys that encrypt login cookies and form (antiforgery) tokens. Stored in the database so a
    // container restart or redeploy on Azure doesn't log everyone out or break open forms.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
}
