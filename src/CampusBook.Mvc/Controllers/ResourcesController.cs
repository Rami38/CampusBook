using CampusBook.Mvc.Models;
using CampusBook.Mvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Mvc.Controllers;
// Example of the pattern: the controller only calls the API through CampusBookApiClient
// and turns ApiException into a friendly message. No business rules here.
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
        // The API handles the other filters; filter the returned names here.
        if (!string.IsNullOrWhiteSpace(vm.Search))
            vm.Results = vm.Results.Where(r => r.Name.Contains(vm.Search, StringComparison.OrdinalIgnoreCase)).ToList();
        return View(vm);
    }
    public async Task<IActionResult> Details(int id)
    {
        try { return View(await api.GetResourceAsync(id)); }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index)); }
    }
}
