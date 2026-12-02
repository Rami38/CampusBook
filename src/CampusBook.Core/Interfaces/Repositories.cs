using CampusBook.Core.Entities;

namespace CampusBook.Core.Interfaces;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id);

    /// <summary>Active (not cancelled / archived) bookings of a resource that overlap [from, to).</summary>
    Task<List<Reservation>> GetActiveOverlappingAsync(int resourceId, DateTime from, DateTime to);

    Task<List<Reservation>> GetForUserAsync(string userId);
    Task<List<Reservation>> GetAllAsync(bool includeArchived = false);

    Task AddAsync(Reservation reservation);
    Task SaveChangesAsync();
}

public interface IResourceRepository
{
    Task<Resource?> GetByIdAsync(int id);

    /// <summary>Search resources. Any filter left null is ignored. Retired ones are excluded unless asked.</summary>
    Task<List<Resource>> SearchAsync(int? categoryId, int? buildingId, int? minCapacity, bool includeRetired = false);

    Task AddAsync(Resource resource);
    Task SaveChangesAsync();
}

/// <summary>Buildings and categories (small reference tables).</summary>
public interface ILookupRepository
{
    Task<List<Building>> GetBuildingsAsync();
    Task<List<Category>> GetCategoriesAsync(bool includeRetired = false);
    Task<Category?> GetCategoryAsync(int id);
    Task AddCategoryAsync(Category category);
    Task SaveChangesAsync();
}

/// <summary>Injected so tests can control "now".</summary>
public interface IClock
{
    DateTime Now { get; }
}

public class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
