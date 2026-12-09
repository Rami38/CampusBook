using CampusBook.Core.Dtos;
using CampusBook.Mvc.Models;
using CampusBook.Mvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusBook.Mvc.Controllers;

// Only admins can use these pages.
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly CampusBookApiClient api;
    private readonly UserManager<IdentityUser> users;
    public AdminController(CampusBookApiClient api, UserManager<IdentityUser> users)
    {
        this.api = api;
        this.users = users;
    }

    public async Task<IActionResult> Index()
    {
        try { return View(await api.SearchResourcesAsync(null, null, null, null, null)); }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return View(new List<ResourceDto>()); }
    }

    public async Task<IActionResult> Create()
    {
        var model = new AdminResourceViewModel();
        try { await LoadLists(model); return View("Edit", model); }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index)); }
    }

    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var resource = await api.GetResourceAsync(id);
            var model = new AdminResourceViewModel { Id = resource.Id, Name = resource.Name, Description = resource.Description, Capacity = resource.Capacity, CategoryId = resource.CategoryId, BuildingId = resource.BuildingId };
            await LoadLists(model);
            return View(model);
        }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index)); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminResourceViewModel model)
    {
        try
        {
            // The same form handles both new and existing resources.
            if (ModelState.IsValid)
            {
                var request = new UpsertResourceRequest { Name = model.Name, Description = model.Description, Capacity = model.Capacity, CategoryId = model.CategoryId, BuildingId = model.BuildingId };
                if (model.Id == 0) await api.CreateResourceAsync(request);
                else await api.UpdateResourceAsync(model.Id, request);
                TempData["Success"] = "Resource saved.";
                return RedirectToAction(nameof(Index));
            }
            await LoadLists(model);
            return View(model);
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError("", ex.Message);
            try { await LoadLists(model); }
            catch (ApiException) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index)); }
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Retire(int id)
    {
        try { await api.RetireResourceAsync(id); TempData["Success"] = "Resource retired."; }
        catch (ApiException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Bookings()
    {
        try
        {
            var bookings = await api.GetAllReservationsAsync();
            var ids = bookings.Select(b => b.UserId).Distinct().ToList();
            ViewBag.Emails = await users.Users.Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? "Unknown member");
            return View(bookings);
        }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return View(new List<ReservationDto>()); }
    }

    public async Task<IActionResult> Calendar(int? year, int? month)
    {
        DateTime first;
        try { first = new DateTime(year ?? DateTime.Today.Year, month ?? DateTime.Today.Month, 1); }
        catch (ArgumentOutOfRangeException) { first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); }
        ViewBag.Month = first;
        try { return View(await api.GetAllReservationsAsync()); }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return View(new List<ReservationDto>()); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try { await api.CancelReservationAsync(id); TempData["Success"] = "Booking cancelled."; }
        catch (ApiException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Bookings));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, bool approve)
    {
        try
        {
            if (approve) await api.ApproveReservationAsync(id);
            else await api.RejectReservationAsync(id);
            TempData["Success"] = approve ? "Booking approved." : "Booking rejected.";
        }
        catch (ApiException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Bookings));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id)
    {
        try { await api.ArchiveReservationAsync(id); TempData["Success"] = "Booking archived."; }
        catch (ApiException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Bookings));
    }

    public async Task<IActionResult> Categories()
    {
        try { return View(await api.GetCategoriesAsync(true)); }
        catch (ApiException ex) { TempData["Error"] = ex.Message; return View(new List<CategoryDto>()); }
    }

    public async Task<IActionResult> CategoryEdit(int id = 0)
    {
        var model = new CampusBook.Mvc.Models.AdminCategoryViewModel();
        if (id != 0)
        {
            try
            {
                var category = (await api.GetCategoriesAsync()).FirstOrDefault(c => c.Id == id);
                if (category == null) { TempData["Error"] = "Category not found."; return RedirectToAction(nameof(Categories)); }
                model.Id = category.Id; model.Name = category.Name; model.Kind = category.Kind;
            }
            catch (ApiException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Categories)); }
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CategoryEdit(AdminCategoryViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var request = new UpsertCategoryRequest { Name = model.Name, Kind = model.Kind };
            if (model.Id == 0) await api.CreateCategoryAsync(request);
            else await api.UpdateCategoryAsync(model.Id, request);
            TempData["Success"] = "Category saved.";
            return RedirectToAction(nameof(Categories));
        }
        catch (ApiException ex) { ModelState.AddModelError("", ex.Message); return View(model); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RetireCategory(int id)
    {
        try { await api.RetireCategoryAsync(id); TempData["Success"] = "Category retired."; }
        catch (ApiException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Categories));
    }

    // Fill the dropdowns when the form is first shown or needs to be shown again.
    private async Task LoadLists(AdminResourceViewModel model)
    {
        model.Categories = await api.GetCategoriesAsync();
        model.Buildings = await api.GetBuildingsAsync();
    }
}
