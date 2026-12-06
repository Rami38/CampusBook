using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class LookupsController(ILookupRepository lookups, CategoryService categories) : ControllerBase
{
    [HttpGet("buildings")]
    public async Task<ActionResult<IEnumerable<BuildingDto>>> Buildings() =>
        Ok((await lookups.GetBuildingsAsync()).Select(b => b.ToDto()));

    [HttpGet("categories")]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> Categories([FromQuery] bool includeRetired = false) =>
        Ok((await categories.GetAllAsync(includeRetired)).Select(c => c.ToDto()));

    [HttpPost("categories")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CategoryDto>> CreateCategory(UpsertCategoryRequest req)
    {
        var c = await categories.CreateAsync(req);
        return Created($"/api/categories/{c.Id}", c.ToDto());
    }

    [HttpPut("categories/{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(int id, UpsertCategoryRequest req)
    {
        var c = await categories.UpdateAsync(id, req);
        return Ok(c.ToDto());
    }

    // soft delete category
    [HttpPost("categories/{id:int}/retire")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> RetireCategory(int id)
    {
        await categories.RetireAsync(id);
        return NoContent();
    }
}
