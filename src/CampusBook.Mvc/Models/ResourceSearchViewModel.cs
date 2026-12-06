using CampusBook.Core.Dtos;

namespace CampusBook.Mvc.Models;

public class ResourceSearchViewModel
{
    // filters (query string)
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? BuildingId { get; set; }
    public int? MinCapacity { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    // data for the page
    public List<BuildingDto> Buildings { get; set; } = [];
    public List<CategoryDto> Categories { get; set; } = [];
    public List<ResourceDto> Results { get; set; } = [];
    public string? Error { get; set; }

    public bool HasSlot => From is not null && To is not null;
}
