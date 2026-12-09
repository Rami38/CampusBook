using CampusBook.Api.Infrastructure;
using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

[ApiController]
[Route("api/reservations")]
[Authorize]
public class ReservationsController(ReservationService service) : ControllerBase
{
    // The logged-in user's bookings.
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<ReservationDto>>> Mine() =>
        Ok((await service.GetMineAsync(User.UserId())).Select(r => r.ToDto()));

    // Admin: all bookings.
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IEnumerable<ReservationDto>>> All([FromQuery] bool includeArchived = false) =>
        Ok((await service.GetAllAsync(includeArchived)).Select(r => r.ToDto()));

    // Book a slot. 409 if it overlaps an active booking.
    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create(CreateReservationRequest req)
    {
        var r = await service.CreateAsync(User.UserId(), req.ResourceId, req.Start, req.End, req.Purpose);
        return Created($"/api/reservations/{r.Id}", r.ToDto());
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Approve(int id)
    {
        await service.DecideAsync(id, true);
        return NoContent();
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Reject(int id)
    {
        await service.DecideAsync(id, false);
        return NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        await service.CancelAsync(id, User.UserId(), User.IsAdmin());
        return NoContent();
    }

    [HttpPost("{id:int}/archive")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Archive(int id)
    {
        await service.ArchiveAsync(id);
        return NoContent();
    }
}
