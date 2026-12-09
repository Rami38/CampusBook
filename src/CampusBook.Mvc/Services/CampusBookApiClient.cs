using System.Net;
using System.Net.Http.Json;
using CampusBook.Core.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Mvc.Services;

// Thrown when the API answers with an error; Message is the API's ProblemDetails title.
public class ApiException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}
// Typed HttpClient for the CampusBook API. Controllers call this; they never talk to the DB for business data.
public class CampusBookApiClient(HttpClient http)
{
    // ---- lookups ----
    public Task<List<BuildingDto>> GetBuildingsAsync() => GetAsync<List<BuildingDto>>("api/buildings");
    public Task<List<CategoryDto>> GetCategoriesAsync(bool includeRetired = false) =>
        GetAsync<List<CategoryDto>>($"api/categories?includeRetired={includeRetired}");
    public Task<CategoryDto> CreateCategoryAsync(UpsertCategoryRequest req) => SendAsync<CategoryDto>(HttpMethod.Post, "api/categories", req);
    public Task<CategoryDto> UpdateCategoryAsync(int id, UpsertCategoryRequest req) => SendAsync<CategoryDto>(HttpMethod.Put, $"api/categories/{id}", req);
    public Task RetireCategoryAsync(int id) => SendAsync(HttpMethod.Post, $"api/categories/{id}/retire");

    // ---- resources ----
    public Task<List<ResourceDto>> SearchResourcesAsync(int? categoryId, int? buildingId, int? minCapacity, DateTime? from, DateTime? to)
    {
        var q = new List<string>();
        if (categoryId is not null) q.Add($"categoryId={categoryId}");
        if (buildingId is not null) q.Add($"buildingId={buildingId}");
        if (minCapacity is not null) q.Add($"minCapacity={minCapacity}");
        if (from is not null) q.Add($"from={from:yyyy-MM-ddTHH:mm}");
        if (to is not null) q.Add($"to={to:yyyy-MM-ddTHH:mm}");
        return GetAsync<List<ResourceDto>>("api/resources" + (q.Count > 0 ? "?" + string.Join("&", q) : ""));
    }
    public Task<ResourceDto> GetResourceAsync(int id) => GetAsync<ResourceDto>($"api/resources/{id}");
    public Task<ResourceDto> CreateResourceAsync(UpsertResourceRequest req) => SendAsync<ResourceDto>(HttpMethod.Post, "api/resources", req);
    public Task<ResourceDto> UpdateResourceAsync(int id, UpsertResourceRequest req) => SendAsync<ResourceDto>(HttpMethod.Put, $"api/resources/{id}", req);
    public Task RetireResourceAsync(int id) => SendAsync(HttpMethod.Post, $"api/resources/{id}/retire");

    // ---- reservations ----
    public Task<List<ReservationDto>> GetMyReservationsAsync() => GetAsync<List<ReservationDto>>("api/reservations/mine");
    public Task<List<ReservationDto>> GetAllReservationsAsync(bool includeArchived = false) =>
        GetAsync<List<ReservationDto>>($"api/reservations?includeArchived={includeArchived}");
    public Task<ReservationDto> CreateReservationAsync(CreateReservationRequest req) => SendAsync<ReservationDto>(HttpMethod.Post, "api/reservations", req);
    public Task ApproveReservationAsync(int id) => SendAsync(HttpMethod.Post, $"api/reservations/{id}/approve");
    public Task RejectReservationAsync(int id) => SendAsync(HttpMethod.Post, $"api/reservations/{id}/reject");
    public Task CancelReservationAsync(int id) => SendAsync(HttpMethod.Post, $"api/reservations/{id}/cancel");
    public Task ArchiveReservationAsync(int id) => SendAsync(HttpMethod.Post, $"api/reservations/{id}/archive");

    // ---- plumbing ----
    private async Task<T> GetAsync<T>(string url)
    {
        using var res = await http.GetAsync(url);
        await EnsureSuccess(res);
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var res = await http.SendAsync(new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) });
        await EnsureSuccess(res);
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task SendAsync(HttpMethod method, string url)
    {
        using var res = await http.SendAsync(new HttpRequestMessage(method, url));
        await EnsureSuccess(res);
    }

    private static async Task EnsureSuccess(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return;
        string message = res.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "You need to log in.",
            HttpStatusCode.Forbidden => "You don't have permission to do that.",
            _ => "Something went wrong."
        };
        try
        {
            var problem = await res.Content.ReadFromJsonAsync<ProblemDetails>();
            if (!string.IsNullOrWhiteSpace(problem?.Title)) message = problem.Title;
        }
        catch { /* body wasn't ProblemDetails */ }
        throw new ApiException(res.StatusCode, message);
    }
}
