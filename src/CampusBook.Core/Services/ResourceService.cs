using CampusBook.Core.Dtos;
using CampusBook.Core.Entities;
using CampusBook.Core.Exceptions;
using CampusBook.Core.Interfaces;

namespace CampusBook.Core.Services;

public class ResourceService(
    IResourceRepository resources,
    IReservationRepository reservations,
    ILookupRepository lookups,
    IClock clock)
{
    /// <summary>
    /// Search by category / building / capacity. If from and to are both given,
    /// only resources that are free for that whole slot are returned.
    /// </summary>
    public async Task<List<Resource>> SearchAsync(int? categoryId, int? buildingId, int? minCapacity, DateTime? from, DateTime? to)
    {
        var list = await resources.SearchAsync(categoryId, buildingId, minCapacity);
        if (from is null || to is null) return list;
        if (to <= from) throw new BusinessRuleException("End time must be after start time.");

        var free = new List<Resource>();
        foreach (var r in list)
            if ((await reservations.GetActiveOverlappingAsync(r.Id, from.Value, to.Value)).Count == 0)
                free.Add(r);
        return free;
    }

    public async Task<Resource> GetAsync(int id) =>
        await resources.GetByIdAsync(id) ?? throw new NotFoundException($"Resource {id} not found.");

    public async Task<Resource> CreateAsync(UpsertResourceRequest req)
    {
        await EnsureCategoryActive(req.CategoryId);
        var r = new Resource
        {
            Name = req.Name, Description = req.Description, Capacity = req.Capacity,
            CategoryId = req.CategoryId, BuildingId = req.BuildingId
        };
        await resources.AddAsync(r);
        await resources.SaveChangesAsync();
        return r;
    }

    public async Task<Resource> UpdateAsync(int id, UpsertResourceRequest req)
    {
        var r = await GetAsync(id);
        await EnsureCategoryActive(req.CategoryId);
        r.Name = req.Name; r.Description = req.Description; r.Capacity = req.Capacity;
        r.CategoryId = req.CategoryId; r.BuildingId = req.BuildingId;
        await resources.SaveChangesAsync();
        return r;
    }

    /// <summary>Soft delete: give the resource an end date. Existing bookings are kept.</summary>
    public async Task RetireAsync(int id)
    {
        var r = await GetAsync(id);
        r.EndDate ??= clock.Now;
        await resources.SaveChangesAsync();
    }

    private async Task EnsureCategoryActive(int categoryId)
    {
        var c = await lookups.GetCategoryAsync(categoryId)
            ?? throw new NotFoundException($"Category {categoryId} not found.");
        if (c.EndDate is not null) throw new BusinessRuleException("That category is retired.");
    }
}
