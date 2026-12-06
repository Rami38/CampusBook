namespace CampusBook.Core.Entities;

// A bookable thing: a room or a piece of equipment.
public class Resource
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Number of people for rooms; null for equipment.
    public int? Capacity { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int BuildingId { get; set; }
    public Building? Building { get; set; }

    // Soft delete: set when the resource is retired. Retired resources can't be booked.
    public DateTime? EndDate { get; set; }

    public bool IsActive => EndDate is null;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
