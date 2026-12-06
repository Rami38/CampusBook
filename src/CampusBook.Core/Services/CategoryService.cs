using CampusBook.Core.Dtos;
using CampusBook.Core.Entities;
using CampusBook.Core.Exceptions;
using CampusBook.Core.Interfaces;

namespace CampusBook.Core.Services;

// category business rules live here
public class CategoryService(ILookupRepository lookups, IClock clock)
{
    public Task<List<Category>> GetAllAsync(bool includeRetired = false) =>
        lookups.GetCategoriesAsync(includeRetired);

    public async Task<Category> GetAsync(int id) =>
        await lookups.GetCategoryAsync(id) ?? throw new NotFoundException($"Category {id} not found.");

    public async Task<Category> CreateAsync(UpsertCategoryRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new BusinessRuleException("Category name is required.");

        var c = new Category { Name = req.Name.Trim(), Kind = req.Kind };
        await lookups.AddCategoryAsync(c);
        await lookups.SaveChangesAsync();
        return c;
    }

    public async Task<Category> UpdateAsync(int id, UpsertCategoryRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new BusinessRuleException("Category name is required.");

        var c = await GetAsync(id);
        c.Name = req.Name.Trim();
        c.Kind = req.Kind;
        await lookups.SaveChangesAsync();
        return c;
    }

    // soft delete: sets end date once and keeps the row
    public async Task RetireAsync(int id)
    {
        var c = await GetAsync(id);
        c.EndDate ??= clock.Now;
        await lookups.SaveChangesAsync();
    }
}
