namespace CampusBook.Core.Entities;

/// <summary>A bookable thing: a room or a piece of equipment.</summary>
public class Resource
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Number of people for rooms; null for equipment.</summary>
    public int? Capacity { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int BuildingId { get; set; }
    public Building? Building { get; set; }

    /// <summary>Soft delete: set when the resource is retired. Retired resources can't be booked.</summary>
    public DateTime? EndDate { get; set; }

    public bool IsActive => EndDate is null;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
