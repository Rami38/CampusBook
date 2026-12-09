using CampusBook.Core.Entities;
using CampusBook.Core.Exceptions;
using CampusBook.Core.Interfaces;

namespace CampusBook.Core.Services;
// All booking rules live here (not in controllers).
// Conflict rule: refused if the resource already has an ACTIVE booking where
// newStart &lt; existingEnd &amp;&amp; newEnd &gt; existingStart. Back-to-back bookings are allowed.
public class ReservationService(
    IReservationRepository reservations,
    IResourceRepository resources,
    IClock clock)
{
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);

    public static bool Overlaps(DateTime newStart, DateTime newEnd, DateTime existingStart, DateTime existingEnd)
        => newStart < existingEnd && newEnd > existingStart;

    public async Task<Reservation> CreateAsync(string userId, int resourceId, DateTime start, DateTime end, string? purpose)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ForbiddenException("A logged-in user is required.");
        if (end <= start)
            throw new BusinessRuleException("End time must be after start time.");
        if (start < clock.Now)
            throw new BusinessRuleException("You can't book a slot in the past.");
        if (end - start > MaxDuration)
            throw new BusinessRuleException($"A booking can't be longer than {MaxDuration.TotalHours} hours.");

        var resource = await resources.GetByIdAsync(resourceId)
            ?? throw new NotFoundException($"Resource {resourceId} not found.");
        if (!resource.IsActive)
            throw new BusinessRuleException("This resource is retired and can't be booked.");

        // run overlap check and insert inside a serializable transaction
        return await reservations.ExecuteSerializableAsync(async () =>
        {
            var existing = await reservations.GetActiveOverlappingAsync(resourceId, start, end);
            if (existing.Any(r => r.IsActive && Overlaps(start, end, r.Start, r.End)))
                throw new BookingConflictException($"{resource.Name} is already booked during that time.");

            var reservation = new Reservation
            {
                ResourceId = resourceId,
                UserId = userId,
                Start = start,
                End = end,
                Purpose = purpose,
                CreatedAt = clock.Now,
                Status = "Pending"
            };
            await reservations.AddAsync(reservation);
            await reservations.SaveChangesAsync();
            return reservation;
        });
    }

    public async Task DecideAsync(int reservationId, bool approve)
    {
        var r = await reservations.GetByIdAsync(reservationId)
            ?? throw new NotFoundException("Booking not found.");
        if (r.Status != "Pending" || r.CancelledAt != null || r.ArchivedAt != null)
            throw new BusinessRuleException("Only pending bookings can be approved or rejected.");
        r.Status = approve ? "Approved" : "Rejected";
        await reservations.SaveChangesAsync();
    }

    // Members can cancel only their own bookings; admins can cancel any.
    public async Task CancelAsync(int reservationId, string userId, bool isAdmin)
    {
        var r = await reservations.GetByIdAsync(reservationId)
            ?? throw new NotFoundException($"Reservation {reservationId} not found.");
        if (!isAdmin && r.UserId != userId)
            throw new ForbiddenException("You can only cancel your own bookings.");
        if (r.CancelledAt is not null)
            throw new BusinessRuleException("This booking is already cancelled.");

        r.CancelledAt = clock.Now;
        await reservations.SaveChangesAsync();
    }

    // Admin only: hide a booking from views without deleting it.
    public async Task ArchiveAsync(int reservationId)
    {
        var r = await reservations.GetByIdAsync(reservationId)
            ?? throw new NotFoundException($"Reservation {reservationId} not found.");
        r.ArchivedAt ??= clock.Now;
        await reservations.SaveChangesAsync();
    }

    public Task<List<Reservation>> GetMineAsync(string userId) => reservations.GetForUserAsync(userId);

    public Task<List<Reservation>> GetAllAsync(bool includeArchived) => reservations.GetAllAsync(includeArchived);
}
