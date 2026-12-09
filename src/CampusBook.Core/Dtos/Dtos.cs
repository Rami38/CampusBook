using System.ComponentModel.DataAnnotations;
using CampusBook.Core.Entities;

namespace CampusBook.Core.Dtos;

// Shared by the API (responses) and the MVC app (its typed HttpClient).

public record BuildingDto(int Id, string Code, string Name);

public record CategoryDto(int Id, string Name, ResourceKind Kind, bool IsRetired);

public record ResourceDto(
    int Id, string Name, string? Description, int? Capacity,
    int CategoryId, string CategoryName, ResourceKind Kind,
    int BuildingId, string BuildingCode, bool IsRetired);

public record ReservationDto(
    int Id, int ResourceId, string ResourceName, string UserId,
    DateTime Start, DateTime End, string? Purpose,
    DateTime CreatedAt, DateTime? CancelledAt, DateTime? ArchivedAt, string Status);

public class CreateReservationRequest
{
    [Required] public int ResourceId { get; set; }
    [Required] public DateTime Start { get; set; }
    [Required] public DateTime End { get; set; }
    [StringLength(200)] public string? Purpose { get; set; }
}

public class UpsertResourceRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [StringLength(500)] public string? Description { get; set; }
    [Range(1, 500)] public int? Capacity { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required] public int BuildingId { get; set; }
}

public class UpsertCategoryRequest
{
    [Required, StringLength(60)] public string Name { get; set; } = string.Empty;
    [Required] public ResourceKind Kind { get; set; }
}

public static class DtoMapping
{
    public static BuildingDto ToDto(this Building b) => new(b.Id, b.Code, b.Name);

    public static CategoryDto ToDto(this Category c) => new(c.Id, c.Name, c.Kind, c.EndDate is not null);

    public static ResourceDto ToDto(this Resource r) => new(
        r.Id, r.Name, r.Description, r.Capacity,
        r.CategoryId, r.Category?.Name ?? "", r.Category?.Kind ?? ResourceKind.Room,
        r.BuildingId, r.Building?.Code ?? "", r.EndDate is not null);

    public static ReservationDto ToDto(this Reservation x) => new(
        x.Id, x.ResourceId, x.Resource?.Name ?? "", x.UserId,
        x.Start, x.End, x.Purpose, x.CreatedAt, x.CancelledAt, x.ArchivedAt, x.Status);
}
