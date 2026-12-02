using CampusBook.Mvc.Models;
using CampusBook.Mvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Mvc.Controllers;

/// <summary>
/// Example of the pattern: the controller only calls the API through CampusBookApiClient
/// and turns ApiException into a friendly message. No business rules here.
/// </summary>
[Authorize]
public class ResourcesController(CampusBookApiClient api) : Controller
{
    public async Task<IActionResult> Index([FromQuery] ResourceSearchViewModel vm)
    {
        try
        {
            vm.Buildings = await api.GetBuildingsAsync();
            vm.Categories = await api.GetCategoriesAsync();
            vm.Results = await api.SearchResourcesAsync(vm.CategoryId, vm.BuildingId, vm.MinCapacity, vm.From, vm.To);
        }
        catch (ApiException ex)
        {
            vm.Error = ex.Message;
        }
        return View(vm);
    }
}
