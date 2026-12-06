using CampusBook.Core.Dtos;
using CampusBook.Core.Entities;
using CampusBook.Core.Exceptions;
using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using CampusBook.Data;
using CampusBook.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Tests;

// unit tests for resource service rules
public class ResourceServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0);
    private static readonly DateTime Day = new(2026, 12, 10);

    private class FakeClock(DateTime now) : IClock
    {
        public DateTime Now { get; set; } = now;
    }

    private static DateTime At(int hour) => Day.AddHours(hour);

    private static (ResourceService service, CampusBookDbContext db, FakeClock clock) Create()
    {
        var db = new CampusBookDbContext(new DbContextOptionsBuilder<CampusBookDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        db.Buildings.AddRange(
            new Building { Id = 1, Code = "A", Name = "Building A" },
            new Building { Id = 2, Code = "B", Name = "Building B" });

        db.Categories.AddRange(
            new Category { Id = 1, Name = "Study Room", Kind = ResourceKind.Room },
            new Category { Id = 2, Name = "Laptop", Kind = ResourceKind.Equipment },
            new Category { Id = 3, Name = "Old Category", Kind = ResourceKind.Equipment, EndDate = Now.AddDays(-2) });

        db.Resources.AddRange(
            new Resource { Id = 1, Name = "A-101", Capacity = 4, CategoryId = 1, BuildingId = 1 },
            new Resource { Id = 2, Name = "B-201", Capacity = 20, CategoryId = 1, BuildingId = 2 },
            new Resource { Id = 3, Name = "Laptop #1", Capacity = null, CategoryId = 2, BuildingId = 1 },
            new Resource { Id = 4, Name = "Retired Room", Capacity = 10, CategoryId = 1, BuildingId = 1, EndDate = Now.AddDays(-1) });

        db.SaveChanges();

        var clock = new FakeClock(Now);
        var service = new ResourceService(
            new ResourceRepository(db),
            new ReservationRepository(db),
            new LookupRepository(db),
            clock);
        return (service, db, clock);
    }

    [Fact]
    public async Task Search_IgnoresRetiredResources()
    {
        var (service, _, _) = Create();

        var list = await service.SearchAsync(null, null, null, null, null);

        Assert.Equal(3, list.Count);
        Assert.DoesNotContain(list, r => r.Id == 4);
    }

    [Fact]
    public async Task Search_FiltersByCategoryBuildingAndMinCapacity()
    {
        var (service, _, _) = Create();

        var list = await service.SearchAsync(categoryId: 1, buildingId: 2, minCapacity: 10, from: null, to: null);

        var only = Assert.Single(list);
        Assert.Equal(2, only.Id);
    }

    [Fact]
    public async Task Search_WithTimeSlot_ReturnsOnlyResourcesFreeForWholeSlot()
    {
        var (service, db, _) = Create();

        // resource 1 has an active booking that overlaps 09:00-11:00
        db.Reservations.Add(new Reservation
        {
            ResourceId = 1,
            UserId = "u1",
            Start = At(10),
            End = At(12),
            CreatedAt = Now
        });
        // resource 2 has a cancelled booking in the same slot, so it is still free
        db.Reservations.Add(new Reservation
        {
            ResourceId = 2,
            UserId = "u1",
            Start = At(9),
            End = At(11),
            CreatedAt = Now,
            CancelledAt = Now.AddHours(1)
        });
        // resource 3 has a back-to-back booking right after 11:00, so it is still free for 09:00-11:00
        db.Reservations.Add(new Reservation
        {
            ResourceId = 3,
            UserId = "u1",
            Start = At(11),
            End = At(12),
            CreatedAt = Now
        });
        await db.SaveChangesAsync();

        var free = await service.SearchAsync(null, null, null, At(9), At(11));

        Assert.Equal([2, 3], free.Select(r => r.Id).OrderBy(id => id).ToArray());
    }

    [Fact]
    public async Task Search_EndNotAfterStart_ThrowsBusinessRule()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.SearchAsync(null, null, null, At(11), At(10)));
    }

    [Fact]
    public async Task Create_ValidRequest_Succeeds()
    {
        var (service, db, _) = Create();

        var created = await service.CreateAsync(new UpsertResourceRequest
        {
            Name = "A-105",
            Description = "small room",
            Capacity = 6,
            CategoryId = 1,
            BuildingId = 1
        });

        Assert.True(created.Id > 0);
        Assert.Equal(5, await db.Resources.CountAsync());
    }

    [Fact]
    public async Task Create_WithRetiredCategory_ThrowsBusinessRule()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new UpsertResourceRequest
            {
                Name = "Old Item",
                CategoryId = 3,
                BuildingId = 1
            }));
    }

    [Fact]
    public async Task Create_WithUnknownCategory_ThrowsNotFound()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CreateAsync(new UpsertResourceRequest
            {
                Name = "Bad Item",
                CategoryId = 999,
                BuildingId = 1
            }));
    }

    [Fact]
    public async Task Update_ValidRequest_UpdatesFields()
    {
        var (service, db, _) = Create();

        var updated = await service.UpdateAsync(1, new UpsertResourceRequest
        {
            Name = "A-101 Updated",
            Description = "new whiteboard",
            Capacity = 8,
            CategoryId = 1,
            BuildingId = 2
        });

        Assert.Equal("A-101 Updated", updated.Name);
        Assert.Equal(8, updated.Capacity);
        Assert.Equal(2, updated.BuildingId);
        var saved = await db.Resources.FindAsync(1);
        Assert.Equal("A-101 Updated", saved!.Name);
    }

    [Fact]
    public async Task Update_WithRetiredCategory_ThrowsBusinessRule()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateAsync(1, new UpsertResourceRequest
            {
                Name = "A-101",
                Capacity = 4,
                CategoryId = 3,
                BuildingId = 1
            }));
    }

    [Fact]
    public async Task Update_UnknownId_ThrowsNotFound()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(999, new UpsertResourceRequest
            {
                Name = "Missing",
                Capacity = 4,
                CategoryId = 1,
                BuildingId = 1
            }));
    }

    [Fact]
    public async Task Retire_SetsEndDateOnceAndKeepsBookings()
    {
        var (service, db, clock) = Create();
        db.Reservations.Add(new Reservation
        {
            ResourceId = 1,
            UserId = "u1",
            Start = At(9),
            End = At(10),
            CreatedAt = Now
        });
        await db.SaveChangesAsync();

        await service.RetireAsync(1);
        var firstEndDate = (await db.Resources.FindAsync(1))!.EndDate;
        Assert.Equal(Now, firstEndDate);

        // second retire call should not overwrite end date
        clock.Now = Now.AddDays(3);
        await service.RetireAsync(1);
        Assert.Equal(firstEndDate, (await db.Resources.FindAsync(1))!.EndDate);

        // resource and its booking stay in db, and resource disappears from search
        Assert.NotNull(await db.Resources.FindAsync(1));
        Assert.Equal(1, await db.Reservations.CountAsync(r => r.ResourceId == 1));
        var active = await service.SearchAsync(null, null, null, null, null);
        Assert.DoesNotContain(active, r => r.Id == 1);
    }

    [Fact]
    public async Task Retire_UnknownId_ThrowsNotFound()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<NotFoundException>(() => service.RetireAsync(999));
    }

    [Fact]
    public async Task Get_UnknownId_ThrowsNotFound()
    {
        var (service, _, _) = Create();

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(999));
    }
}
