using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

[ApiController]
[Route("api/resources")]
[Authorize]
public class ResourcesController(ResourceService service) : ControllerBase
{
    /// <summary>Search resources. Give from+to to only get the ones free for that slot.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ResourceDto>>> Search(
        [FromQuery] int? categoryId, [FromQuery] int? buildingId, [FromQuery] int? minCapacity,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var list = await service.SearchAsync(categoryId, buildingId, minCapacity, from, to);
        return Ok(list.Select(r => r.ToDto()));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ResourceDto>> Get(int id) => Ok((await service.GetAsync(id)).ToDto());

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<ResourceDto>> Create(UpsertResourceRequest req)
    {
        var r = await service.CreateAsync(req);
        return CreatedAtAction(nameof(Get), new { id = r.Id }, (await service.GetAsync(r.Id)).ToDto());
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<ResourceDto>> Update(int id, UpsertResourceRequest req)
    {
        await service.UpdateAsync(id, req);
        return Ok((await service.GetAsync(id)).ToDto());
    }

    /// <summary>Soft delete (sets EndDate). Nothing is ever removed from the database.</summary>
    [HttpPost("{id:int}/retire")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Retire(int id)
    {
        await service.RetireAsync(id);
        return NoContent();
    }
}
