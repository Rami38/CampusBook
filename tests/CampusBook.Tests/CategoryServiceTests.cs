using CampusBook.Core.Dtos;
using CampusBook.Core.Entities;
using CampusBook.Core.Exceptions;
using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using CampusBook.Data;
using CampusBook.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Tests;

// unit tests for category service rules
public class CategoryServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0);

    private class FakeClock(DateTime now) : IClock
    {
        public DateTime Now { get; set; } = now;
    }

    private static (CategoryService service, ResourceService resources, CampusBookDbContext db, FakeClock clock) Create()
    {
        var db = new CampusBookDbContext(new DbContextOptionsBuilder<CampusBookDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Buildings.Add(new Building { Id = 1, Code = "A", Name = "Building A" });
        db.Categories.Add(new Category { Id = 1, Name = "Study Room", Kind = ResourceKind.Room });
        db.Categories.Add(new Category { Id = 2, Name = "Laptop", Kind = ResourceKind.Equipment });
        db.Resources.Add(new Resource { Id = 1, Name = "A-101", Capacity = 4, CategoryId = 1, BuildingId = 1 });
        db.SaveChanges();

        var clock = new FakeClock(Now);
        var lookups = new LookupRepository(db);
        var categories = new CategoryService(lookups, clock);
        var resources = new ResourceService(new ResourceRepository(db), new ReservationRepository(db), lookups, clock);
        return (categories, resources, db, clock);
    }

    [Fact]
    public async Task Create_ValidRequest_Succeeds()
    {
        var (service, _, db, _) = Create();

        var created = await service.CreateAsync(new UpsertCategoryRequest { Name = "  Audio  ", Kind = ResourceKind.Equipment });

        Assert.True(created.Id > 0);
        Assert.Equal("Audio", created.Name);
        Assert.Equal(ResourceKind.Equipment, created.Kind);
        Assert.Equal(3, await db.Categories.CountAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_EmptyName_ThrowsBusinessRule(string badName)
    {
        var (service, _, _, _) = Create();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new UpsertCategoryRequest { Name = badName, Kind = ResourceKind.Room }));
    }

    [Fact]
    public async Task Update_ValidRequest_ChangesNameAndKind()
    {
        var (service, _, db, _) = Create();

        var updated = await service.UpdateAsync(1, new UpsertCategoryRequest { Name = "Quiet Room", Kind = ResourceKind.Equipment });

        Assert.Equal("Quiet Room", updated.Name);
        Assert.Equal(ResourceKind.Equipment, updated.Kind);
        var saved = await db.Categories.FindAsync(1);
        Assert.Equal("Quiet Room", saved!.Name);
        Assert.Equal(ResourceKind.Equipment, saved.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_EmptyName_ThrowsBusinessRule(string badName)
    {
        var (service, _, _, _) = Create();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateAsync(1, new UpsertCategoryRequest { Name = badName, Kind = ResourceKind.Room }));
    }

    [Fact]
    public async Task Update_UnknownId_ThrowsNotFound()
    {
        var (service, _, _, _) = Create();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(999, new UpsertCategoryRequest { Name = "New Name", Kind = ResourceKind.Room }));
    }

    [Fact]
    public async Task Retire_SetsEndDateOnceAndNeverDeletes()
    {
        var (service, _, db, clock) = Create();

        await service.RetireAsync(1);
        var firstEndDate = (await db.Categories.FindAsync(1))!.EndDate;
        Assert.Equal(Now, firstEndDate);

        // calling retire again keeps the original end date
        clock.Now = Now.AddDays(5);
        await service.RetireAsync(1);
        Assert.Equal(firstEndDate, (await db.Categories.FindAsync(1))!.EndDate);

        // row is still in db, hidden from default list, visible with includeRetired
        Assert.Equal(2, await db.Categories.CountAsync());
        Assert.Single(await service.GetAllAsync(includeRetired: false));
        Assert.Equal(2, (await service.GetAllAsync(includeRetired: true)).Count);
    }

    [Fact]
    public async Task Retire_UnknownId_ThrowsNotFound()
    {
        var (service, _, _, _) = Create();

        await Assert.ThrowsAsync<NotFoundException>(() => service.RetireAsync(999));
    }

    [Fact]
    public async Task RetiredCategory_BlocksResourceCreateAndUpdate()
    {
        var (categories, resources, _, _) = Create();

        await categories.RetireAsync(2);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            resources.CreateAsync(new UpsertResourceRequest
            {
                Name = "Laptop #9",
                CategoryId = 2,
                BuildingId = 1
            }));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            resources.UpdateAsync(1, new UpsertResourceRequest
            {
                Name = "A-101",
                Capacity = 4,
                CategoryId = 2,
                BuildingId = 1
            }));
    }
}
