using CampusBook.Core.Dtos;
using CampusBook.Mvc.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Mvc.Controllers;

[Authorize]
public class ReservationsController(CampusBookApiClient api) : Controller
{
    // Shows the current user's bookings.
    public async Task<IActionResult> Index()
    {
        try
        {
            return View(await api.GetMyReservationsAsync());
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
            return View(new List<ReservationDto>());
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateReservationRequest req, bool fromDetails = false)
    {
        try
        {
            await api.CreateReservationAsync(req);
            TempData["Success"] = "Booking request submitted for approval.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            // 409 = already booked, 400 = bad times, etc. The API message is shown as-is.
            TempData["Error"] = ex.Message;
            if (fromDetails) return RedirectToAction("Details", "Resources", new { id = req.ResourceId });
            return RedirectToAction("Index", "Resources", new { from = req.Start, to = req.End });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await api.CancelReservationAsync(id);
            TempData["Success"] = "Booking cancelled.";
        }
        catch (ApiException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
