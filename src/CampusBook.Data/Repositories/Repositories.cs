using System.Data;
using CampusBook.Core.Entities;
using CampusBook.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Data.Repositories;

public class ReservationRepository(CampusBookDbContext db) : IReservationRepository
{
    // fallback lock when using ef in-memory provider in tests
    private static readonly SemaphoreSlim InMemoryLock = new(1, 1);

    public Task<Reservation?> GetByIdAsync(int id) =>
        db.Reservations.Include(r => r.Resource).FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<Reservation>> GetActiveOverlappingAsync(int resourceId, DateTime from, DateTime to) =>
        db.Reservations
            .Where(r => r.ResourceId == resourceId
                        && r.CancelledAt == null && r.ArchivedAt == null && r.Status != "Rejected"
                        && from < r.End && to > r.Start)
            .ToListAsync();

    public Task<List<Reservation>> GetForUserAsync(string userId) =>
        db.Reservations.Include(r => r.Resource)
            .Where(r => r.UserId == userId && r.ArchivedAt == null)
            .OrderByDescending(r => r.Start)
            .ToListAsync();

    public Task<List<Reservation>> GetAllAsync(bool includeArchived = false) =>
        db.Reservations.Include(r => r.Resource)
            .Where(r => includeArchived || r.ArchivedAt == null)
            .OrderByDescending(r => r.Start)
            .ToListAsync();

    public async Task AddAsync(Reservation reservation) => await db.Reservations.AddAsync(reservation);

    public Task SaveChangesAsync() => db.SaveChangesAsync();

    public async Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> action)
    {
        if (!db.Database.IsRelational())
        {
            await InMemoryLock.WaitAsync();
            try
            {
                return await action();
            }
            finally
            {
                InMemoryLock.Release();
            }
        }

        // wrap in execution strategy because sql retry-on-failure is enabled
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var result = await action();
                await tx.CommitAsync();
                return result;
            }
            catch
            {
                await tx.RollbackAsync();
                foreach (var entry in db.ChangeTracker.Entries<Reservation>().Where(e => e.State == EntityState.Added).ToList())
                    entry.State = EntityState.Detached;
                throw;
            }
        });
    }
}

public class ResourceRepository(CampusBookDbContext db) : IResourceRepository
{
    public Task<Resource?> GetByIdAsync(int id) =>
        db.Resources.Include(r => r.Category).Include(r => r.Building).FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<Resource>> SearchAsync(int? categoryId, int? buildingId, int? minCapacity, bool includeRetired = false)
    {
        var q = db.Resources.Include(r => r.Category).Include(r => r.Building).AsQueryable();
        if (!includeRetired) q = q.Where(r => r.EndDate == null);
        if (categoryId is not null) q = q.Where(r => r.CategoryId == categoryId);
        if (buildingId is not null) q = q.Where(r => r.BuildingId == buildingId);
        if (minCapacity is not null) q = q.Where(r => r.Capacity >= minCapacity);
        return q.OrderBy(r => r.Name).ToListAsync();
    }

    public async Task AddAsync(Resource resource) => await db.Resources.AddAsync(resource);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}

public class LookupRepository(CampusBookDbContext db) : ILookupRepository
{
    public Task<List<Building>> GetBuildingsAsync() =>
        db.Buildings.Where(b => b.EndDate == null).OrderBy(b => b.Code).ToListAsync();

    public Task<List<Category>> GetCategoriesAsync(bool includeRetired = false) =>
        db.Categories.Where(c => includeRetired || c.EndDate == null).OrderBy(c => c.Name).ToListAsync();

    public Task<Category?> GetCategoryAsync(int id) => db.Categories.FirstOrDefaultAsync(c => c.Id == id);

    public async Task AddCategoryAsync(Category category) => await db.Categories.AddAsync(category);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
