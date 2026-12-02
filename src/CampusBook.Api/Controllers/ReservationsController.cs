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
    /// <summary>The logged-in user's bookings.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<ReservationDto>>> Mine() =>
        Ok((await service.GetMineAsync(User.UserId())).Select(r => r.ToDto()));

    /// <summary>Admin: all bookings.</summary>
    [HttpGet]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<IEnumerable<ReservationDto>>> All([FromQuery] bool includeArchived = false) =>
        Ok((await service.GetAllAsync(includeArchived)).Select(r => r.ToDto()));

    /// <summary>Book a slot. 409 if it overlaps an active booking.</summary>
    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create(CreateReservationRequest req)
    {
        var r = await service.CreateAsync(User.UserId(), req.ResourceId, req.Start, req.End, req.Purpose);
        return Created($"/api/reservations/{r.Id}", r.ToDto());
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
