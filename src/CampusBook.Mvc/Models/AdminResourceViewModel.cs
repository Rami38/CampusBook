using CampusBook.Core.Dtos;
using System.ComponentModel.DataAnnotations;

namespace CampusBook.Mvc.Models;

// Values entered in the resource form and the dropdown choices.
public class AdminResourceViewModel
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
    [Range(1, 500)] public int? Capacity { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")] public int CategoryId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose a building.")] public int BuildingId { get; set; }
    public List<CategoryDto> Categories { get; set; } = new();
    public List<BuildingDto> Buildings { get; set; } = new();
}
