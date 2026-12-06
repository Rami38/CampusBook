using CampusBook.Core;
using CampusBook.Core.Dtos;
using CampusBook.Core.Entities;
using CampusBook.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class LookupsController(ILookupRepository lookups) : ControllerBase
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
        Ok((await lookups.GetCategoriesAsync(includeRetired)).Select(c => c.ToDto()));

    // TODO(Youcef): move category create/edit/retire into a CategoryService in Core.
    [HttpPost("categories")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CategoryDto>> CreateCategory(UpsertCategoryRequest req)
    {
        var c = new Category { Name = req.Name, Kind = req.Kind };
        await lookups.AddCategoryAsync(c);
        await lookups.SaveChangesAsync();
        return Created($"/api/categories/{c.Id}", c.ToDto());
    }
}
