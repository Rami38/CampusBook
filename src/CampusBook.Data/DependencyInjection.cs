using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using CampusBook.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusBook.Data;

public static class DependencyInjection
{
    /// <summary>Registers the DbContext, repositories and Core services.</summary>
    public static IServiceCollection AddCampusBook(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CampusBookDbContext>(o =>
            o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IResourceRepository, ResourceRepository>();
        services.AddScoped<ILookupRepository, LookupRepository>();
        services.AddSingleton<IClock, SystemClock>();

        services.AddScoped<ReservationService>();
        services.AddScoped<ResourceService>();
        return services;
    }
}
