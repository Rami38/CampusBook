namespace CampusBook.Core.Entities;

public enum ResourceKind
{
    Room = 0,
    Equipment = 1
}

// e.g. Study Room, Computer Lab, Laptop, Projector.
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ResourceKind Kind { get; set; }

    // Soft delete: set when the category is retired.
    public DateTime? EndDate { get; set; }

    public ICollection<Resource> Resources { get; set; } = new List<Resource>();
}
