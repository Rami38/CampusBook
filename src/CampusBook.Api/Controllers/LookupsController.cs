using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Interfaces;
using CampusBook.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

/// <summary>Buildings and resource categories.</summary>
[ApiController]
[Route("api")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class LookupsController(ILookupRepository lookups, CategoryService categories) : ControllerBase
{
    /// <summary>All active buildings (A, B).</summary>
    [HttpGet("buildings")]
    [ProducesResponseType(typeof(IEnumerable<BuildingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<BuildingDto>>> Buildings() =>
        Ok((await lookups.GetBuildingsAsync()).Select(b => b.ToDto()));

    /// <summary>Resource categories (Study Room, Laptop, ...).</summary>
    /// <param name="includeRetired">Also return retired categories.</param>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(IEnumerable<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> Categories([FromQuery] bool includeRetired = false) =>
        Ok((await categories.GetAllAsync(includeRetired)).Select(c => c.ToDto()));

    /// <summary>Add a category. Admin only.</summary>
    /// <response code="201">Created.</response>
    /// <response code="400">The name is empty.</response>
    /// <response code="403">The caller is not an admin.</response>
    [HttpPost("categories")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CategoryDto>> CreateCategory(UpsertCategoryRequest req)
    {
        var c = await categories.CreateAsync(req);
        return Created($"/api/categories/{c.Id}", c.ToDto());
    }

    /// <summary>Rename a category or change its kind (Room / Equipment). Admin only.</summary>
    /// <response code="200">Updated.</response>
    /// <response code="400">The name is empty.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No category with this id.</response>
    [HttpPut("categories/{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(int id, UpsertCategoryRequest req)
    {
        var c = await categories.UpdateAsync(id, req);
        return Ok(c.ToDto());
    }

    /// <summary>Retire a category (soft delete: sets its end date, never deletes). Admin only.</summary>
    /// <remarks>A retired category is hidden from lists and can't be used for new or edited resources.</remarks>
    /// <response code="204">Retired.</response>
    /// <response code="403">The caller is not an admin.</response>
    /// <response code="404">No category with this id.</response>
    [HttpPost("categories/{id:int}/retire")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RetireCategory(int id)
    {
        await categories.RetireAsync(id);
        return NoContent();
    }
}
