using CampusBook.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Mvc.Data;

/// <summary>
/// Applies the Identity migration and creates the Admin/Member roles plus the seed users
/// (1 admin, 3 members) with the fixed ids used by the API's sample bookings.
/// The password comes from config "Seed:DefaultPassword" (user-secrets / Key Vault), never from the repo.
/// </summary>
public static class IdentitySeeder
{
    private static readonly (string Id, string Email, string Role)[] Users =
    [
        (SeedIds.AdminUserId,   "admin@campusbook.test",   Roles.Admin),
        (SeedIds.Member1UserId, "member1@campusbook.test", Roles.Member),
        (SeedIds.Member2UserId, "member2@campusbook.test", Roles.Member),
        (SeedIds.Member3UserId, "member3@campusbook.test", Roles.Member),
    ];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        await sp.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Roles.Admin, Roles.Member })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        var password = config["Seed:DefaultPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:DefaultPassword not set - skipping seed users. See README.");
            return;
        }

        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var (id, email, role) in Users)
        {
            if (await users.FindByIdAsync(id) is not null) continue;
            var user = new IdentityUser { Id = id, UserName = email, Email = email, EmailConfirmed = true };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("Could not seed {Email}: {Errors}", email, string.Join("; ", result.Errors.Select(e => e.Description)));
                continue;
            }
            await users.AddToRoleAsync(user, role);
        }
    }
}
