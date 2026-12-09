using CampusBook.Core.Entities;
using CampusBook.Core.Exceptions;
using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using CampusBook.Data;
using CampusBook.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Tests;

/// <summary>
/// Tests the booking rules against a real (in-memory) EF context so the repository query
/// and the service rule are exercised together.
/// </summary>
public class ReservationServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0);
    private static readonly DateTime Day = new(2026, 12, 10);
    private const string Alice = "user-alice";
    private const string Bob = "user-bob";

    private class FixedClock(DateTime now) : IClock { public DateTime Now { get; } = now; }

    private static (ReservationService service, CampusBookDbContext db) Create()
    {
        var db = new CampusBookDbContext(new DbContextOptionsBuilder<CampusBookDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Buildings.Add(new Building { Id = 1, Code = "A", Name = "Building A" });
        db.Categories.Add(new Category { Id = 1, Name = "Study Room", Kind = ResourceKind.Room });
        db.Resources.Add(new Resource { Id = 1, Name = "A-101", Capacity = 4, CategoryId = 1, BuildingId = 1 });
        db.Resources.Add(new Resource { Id = 2, Name = "A-102", Capacity = 6, CategoryId = 1, BuildingId = 1 });
        db.Resources.Add(new Resource { Id = 3, Name = "Old room", CategoryId = 1, BuildingId = 1, EndDate = Now.AddDays(-1) });
        db.SaveChanges();

        var service = new ReservationService(new ReservationRepository(db), new ResourceRepository(db), new FixedClock(Now));
        return (service, db);
    }

    private static DateTime At(int hour, int minute = 0) => Day.AddHours(hour).AddMinutes(minute);

    // ---------- Overlaps() rule ----------

    [Theory]
    [InlineData(9, 10, 9, 10, true)]    // identical
    [InlineData(9, 11, 10, 12, true)]   // partial overlap at the end
    [InlineData(10, 12, 9, 11, true)]   // partial overlap at the start
    [InlineData(9, 12, 10, 11, true)]   // new contains existing
    [InlineData(10, 11, 9, 12, true)]   // existing contains new
    [InlineData(9, 10, 10, 11, false)]  // back-to-back (new before)
    [InlineData(11, 12, 10, 11, false)] // back-to-back (new after)
    [InlineData(8, 9, 10, 11, false)]   // completely separate
    public void Overlaps_FollowsTheConflictRule(int ns, int ne, int es, int ee, bool expected)
    {
        Assert.Equal(expected, ReservationService.Overlaps(At(ns), At(ne), At(es), At(ee)));
    }

    // ---------- CreateAsync ----------

    [Fact]
    public async Task Create_FreeSlot_Succeeds()
    {
        var (service, db) = Create();
        var r = await service.CreateAsync(Alice, 1, At(9), At(10), "study");
        Assert.True(r.Id > 0);
        Assert.Equal(1, await db.Reservations.CountAsync());
    }

    [Fact]
    public async Task Create_OverlappingSlot_ThrowsConflict()
    {
        var (service, _) = Create();
        await service.CreateAsync(Alice, 1, At(9), At(11), null);
        await Assert.ThrowsAsync<BookingConflictException>(() => service.CreateAsync(Bob, 1, At(10), At(12), null));
    }

    [Fact]
    public async Task Create_BackToBack_IsAllowed()
    {
        var (service, db) = Create();
        await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.CreateAsync(Bob, 1, At(10), At(11), null);
        Assert.Equal(2, await db.Reservations.CountAsync());
    }

    [Fact]
    public async Task Create_SameTimeDifferentResource_IsAllowed()
    {
        var (service, db) = Create();
        await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.CreateAsync(Bob, 2, At(9), At(10), null);
        Assert.Equal(2, await db.Reservations.CountAsync());
    }

    [Fact]
    public async Task Create_OverCancelledBooking_IsAllowed()
    {
        var (service, db) = Create();
        var first = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.CancelAsync(first.Id, Alice, isAdmin: false);

        await service.CreateAsync(Bob, 1, At(9), At(10), null);
        Assert.Equal(2, await db.Reservations.CountAsync());
    }

    [Fact]
    public async Task Create_EndBeforeStart_Throws()
    {
        var (service, _) = Create();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Alice, 1, At(10), At(9), null));
    }

    [Fact]
    public async Task Create_InThePast_Throws()
    {
        var (service, _) = Create();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Alice, 1, Now.AddHours(-2), Now.AddHours(-1), null));
    }

    [Fact]
    public async Task Create_TooLong_Throws()
    {
        var (service, _) = Create();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Alice, 1, At(8), At(17), null));
    }

    [Fact]
    public async Task Create_RetiredResource_Throws()
    {
        var (service, _) = Create();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Alice, 3, At(9), At(10), null));
    }

    [Fact]
    public async Task Create_UnknownResource_ThrowsNotFound()
    {
        var (service, _) = Create();
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(Alice, 999, At(9), At(10), null));
    }

    [Fact]
    public async Task Create_NewBooking_IsPending()
    {
        var (service, _) = Create();
        var booking = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        Assert.Equal("Pending", booking.Status);
    }

    [Fact]
    public async Task Decide_ApprovePendingBooking_SetsApproved()
    {
        var (service, _) = Create();
        var booking = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.DecideAsync(booking.Id, true);
        Assert.Equal("Approved", booking.Status);
    }

    [Fact]
    public async Task Decide_RejectPendingBooking_ReleasesSlot()
    {
        var (service, _) = Create();
        var booking = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.DecideAsync(booking.Id, false);
        Assert.Equal("Rejected", booking.Status);
        var next = await service.CreateAsync(Bob, 1, At(9), At(10), null);
        Assert.Equal("Pending", next.Status);
    }

    [Fact]
    public async Task Decide_AlreadyDecided_Throws()
    {
        var (service, _) = Create();
        var booking = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.DecideAsync(booking.Id, true);
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DecideAsync(booking.Id, false));
    }

    // ---------- CancelAsync ----------

    [Fact]
    public async Task Cancel_OwnBooking_SetsCancelledAt()
    {
        var (service, db) = Create();
        var r = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.CancelAsync(r.Id, Alice, isAdmin: false);
        Assert.NotNull((await db.Reservations.FindAsync(r.Id))!.CancelledAt);
    }

    [Fact]
    public async Task Cancel_SomeoneElsesBooking_AsMember_ThrowsForbidden()
    {
        var (service, _) = Create();
        var r = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.CancelAsync(r.Id, Bob, isAdmin: false));
    }

    [Fact]
    public async Task Cancel_SomeoneElsesBooking_AsAdmin_Succeeds()
    {
        var (service, db) = Create();
        var r = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.CancelAsync(r.Id, "admin", isAdmin: true);
        Assert.NotNull((await db.Reservations.FindAsync(r.Id))!.CancelledAt);
    }

    [Fact]
    public async Task Archive_KeepsRowButHidesItFromLists()
    {
        var (service, db) = Create();
        var r = await service.CreateAsync(Alice, 1, At(9), At(10), null);
        await service.ArchiveAsync(r.Id);

        Assert.Equal(1, await db.Reservations.CountAsync());            // never deleted
        Assert.Empty(await service.GetAllAsync(includeArchived: false));
        Assert.Single(await service.GetAllAsync(includeArchived: true));
        Assert.Empty(await service.GetMineAsync(Alice));
    }

    [Fact]
    public async Task Create_ConcurrentOverlappingRequests_OnlyOneSucceeds()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<CampusBookDbContext>()
            .UseInMemoryDatabase(dbName).Options;

        await using (var seedDb = new CampusBookDbContext(options))
        {
            seedDb.Buildings.Add(new Building { Id = 1, Code = "A", Name = "Building A" });
            seedDb.Categories.Add(new Category { Id = 1, Name = "Study Room", Kind = ResourceKind.Room });
            seedDb.Resources.Add(new Resource { Id = 1, Name = "A-101", Capacity = 4, CategoryId = 1, BuildingId = 1 });
            await seedDb.SaveChangesAsync();
        }

        // start two overlapping bookings at the exact same time
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<Exception?> TryBookAsync(string user, DateTime start, DateTime end)
        {
            await using var ctx = new CampusBookDbContext(options);
            var svc = new ReservationService(new ReservationRepository(ctx), new ResourceRepository(ctx), new FixedClock(Now));
            await gate.Task;
            try
            {
                await svc.CreateAsync(user, 1, start, end, "concurrent test");
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var t1 = Task.Run(() => TryBookAsync(Alice, At(9), At(11)));
        var t2 = Task.Run(() => TryBookAsync(Bob, At(10), At(12)));
        gate.SetResult();

        var results = await Task.WhenAll(t1, t2);

        // one succeeds, the other gets a conflict, and only one row exists
        Assert.Single(results, r => r is null);
        Assert.Single(results, r => r is BookingConflictException);

        await using var checkDb = new CampusBookDbContext(options);
        Assert.Equal(1, await checkDb.Reservations.CountAsync());
    }
}
