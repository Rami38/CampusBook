using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using CampusBook.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusBook.Data;

public static class DependencyInjection
{
    // Registers the DbContext, repositories and Core services.
    public static IServiceCollection AddCampusBook(this IServiceCollection services, string connectionString)
    {
        // retry transient errors and sql deadlocks (1205) so serializable retries return 409 cleanly
        services.AddDbContext<CampusBookDbContext>(o =>
            o.UseSqlServer(connectionString, sql =>
                sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: [1205])));

        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IResourceRepository, ResourceRepository>();
        services.AddScoped<ILookupRepository, LookupRepository>();
        services.AddSingleton<IClock, SystemClock>();

        services.AddScoped<ReservationService>();
        services.AddScoped<ResourceService>();
        services.AddScoped<CategoryService>();
        return services;
    }
}
