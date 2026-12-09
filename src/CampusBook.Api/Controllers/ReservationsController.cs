using CampusBook.Api.Infrastructure;
using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

/// <summary>Bookings of rooms and equipment.</summary>
[ApiController]
[Route("api/reservations")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ReservationsController(ReservationService service) : ControllerBase
{
    /// <summary>The logged-in user's bookings (newest first, archived ones hidden).</summary>
    /// <response code="200">The caller's bookings, including cancelled ones.</response>
    [HttpGet("mine")]
    [ProducesResponseType(typeof(IEnumerable<ReservationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ReservationDto>>> Mine() =>
        Ok((await service.GetMineAsync(User.UserId())).Select(r => r.ToDto()));

    /// <summary>All bookings of every user. Admin only.</summary>
    /// <param name="includeArchived">Also return archived bookings.</param>
    /// <response code="200">All bookings, newest first.</response>
    /// <response code="403">The caller is not an admin.</response>
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(IEnumerable<ReservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<ReservationDto>>> All([FromQuery] bool includeArchived = false) =>
        Ok((await service.GetAllAsync(includeArchived)).Select(r => r.ToDto()));

    /// <summary>Book a resource for a time slot.</summary>
    /// <remarks>
    /// Refused with 409 when the resource already has an active booking where
    /// <c>newStart &lt; existingEnd &amp;&amp; newEnd &gt; existingStart</c>.
    /// Back-to-back bookings (one ends at 10:00, the next starts at 10:00) are allowed,
    /// and cancelled, rejected or archived bookings don't block the slot.
    /// The new booking is <c>Pending</c> until an admin approves or rejects it; a pending booking already holds the slot.
    /// </remarks>
    /// <response code="201">Booking request created with status Pending.</response>
    /// <response code="400">End is not after start, the slot is in the past, longer than 8 hours, or the resource is retired.</response>
    /// <response code="404">No resource with this id.</response>
    /// <response code="409">The resource is already booked during that time.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationDto>> Create(CreateReservationRequest req)
    {
        var r = await service.CreateAsync(User.UserId(), req.ResourceId, req.Start, req.End, req.Purpose);
        return Created($"/api/reservations/{r.Id}", r.ToDto());
    }

    /// <summary>Approve a pending booking. Admin only.</summary>
    /// <response code="204">Approved.</response>
    /// <response code="400">The booking is not pending (already decided, cancelled or archived).</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No booking with this id.</response>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(int id)
    {
        await service.DecideAsync(id, true);
        return NoContent();
    }

    /// <summary>Reject a pending booking; its slot becomes free again. Admin only.</summary>
    /// <response code="204">Rejected.</response>
    /// <response code="400">The booking is not pending (already decided, cancelled or archived).</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No booking with this id.</response>
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(int id)
    {
        await service.DecideAsync(id, false);
        return NoContent();
    }

    /// <summary>Cancel a booking. Members can cancel only their own; admins can cancel any.</summary>
    /// <response code="204">Cancelled; the slot is free again.</response>
    /// <response code="400">Already cancelled.</response>
    /// <response code="403">A member tried to cancel someone else's booking.</response>
    /// <response code="404">No booking with this id.</response>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(int id)
    {
        await service.CancelAsync(id, User.UserId(), User.IsAdmin());
        return NoContent();
    }

    /// <summary>Archive a booking: hidden from lists but never deleted. Admin only.</summary>
    /// <response code="204">Archived.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No booking with this id.</response>
    [HttpPost("{id:int}/archive")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Archive(int id)
    {
        await service.ArchiveAsync(id);
        return NoContent();
    }
}
