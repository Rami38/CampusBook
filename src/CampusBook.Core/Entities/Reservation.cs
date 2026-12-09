namespace CampusBook.Core.Entities;

public class Reservation
{
    public int Id { get; set; }

    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }

    // ASP.NET Identity user id (lives in the MVC Identity tables; carried in the JWT "sub" claim).
    public string UserId { get; set; } = string.Empty;

    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Purpose { get; set; }

    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "Approved";

    // Set when the member or an admin cancels. A cancelled booking no longer blocks the slot.
    public DateTime? CancelledAt { get; set; }

    // Set when an admin archives the booking (hidden from views, never deleted).
    public DateTime? ArchivedAt { get; set; }

    public bool IsActive => CancelledAt is null && ArchivedAt is null && Status != "Rejected";
}
