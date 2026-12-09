using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

/// <summary>Rooms and equipment that can be booked.</summary>
[ApiController]
[Route("api/resources")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class ResourcesController(ResourceService service) : ControllerBase
{
    /// <summary>Search active resources.</summary>
    /// <remarks>
    /// Every filter is optional. When both <c>from</c> and <c>to</c> are given, only resources
    /// that are free for that whole slot are returned. Retired resources are never returned.
    /// </remarks>
    /// <param name="categoryId">Only this category (e.g. 1 = Study Room).</param>
    /// <param name="buildingId">Only this building (1 = A, 2 = B).</param>
    /// <param name="minCapacity">Rooms with at least this many seats.</param>
    /// <param name="from">Start of the slot, e.g. 2026-12-08T09:00.</param>
    /// <param name="to">End of the slot; must be after <c>from</c>.</param>
    /// <response code="200">The matching resources.</response>
    /// <response code="400">"to" is not after "from".</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ResourceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<ResourceDto>>> Search(
        [FromQuery] int? categoryId, [FromQuery] int? buildingId, [FromQuery] int? minCapacity,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var list = await service.SearchAsync(categoryId, buildingId, minCapacity, from, to);
        return Ok(list.Select(r => r.ToDto()));
    }

    /// <summary>Get one resource (including retired ones).</summary>
    /// <response code="200">The resource.</response>
    /// <response code="404">No resource with this id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ResourceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceDto>> Get(int id) => Ok((await service.GetAsync(id)).ToDto());

    /// <summary>Add a resource. Admin only.</summary>
    /// <response code="201">Created; the Location header points to the new resource.</response>
    /// <response code="400">Invalid data or the category is retired.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">The category does not exist.</response>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(ResourceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceDto>> Create(UpsertResourceRequest req)
    {
        var r = await service.CreateAsync(req);
        return CreatedAtAction(nameof(Get), new { id = r.Id }, (await service.GetAsync(r.Id)).ToDto());
    }

    /// <summary>Edit a resource. Admin only.</summary>
    /// <response code="200">The updated resource.</response>
    /// <response code="400">Invalid data or the category is retired.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">The resource or category does not exist.</response>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(ResourceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceDto>> Update(int id, UpsertResourceRequest req)
    {
        await service.UpdateAsync(id, req);
        return Ok((await service.GetAsync(id)).ToDto());
    }

    /// <summary>Retire a resource (soft delete). Admin only.</summary>
    /// <remarks>Sets an end date so it can no longer be found or booked. Nothing is removed from the database and existing bookings are kept.</remarks>
    /// <response code="204">Retired.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No resource with this id.</response>
    [HttpPost("{id:int}/retire")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Retire(int id)
    {
        await service.RetireAsync(id);
        return NoContent();
    }
}
