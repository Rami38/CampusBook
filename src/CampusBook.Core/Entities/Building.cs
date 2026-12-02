namespace CampusBook.Core.Entities;

public class Building
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;   // "A", "B"
    public string Name { get; set; } = string.Empty;

    /// <summary>Soft delete: set when the building is retired. Never hard-delete.</summary>
    public DateTime? EndDate { get; set; }

    public ICollection<Resource> Resources { get; set; } = new List<Resource>();
}
