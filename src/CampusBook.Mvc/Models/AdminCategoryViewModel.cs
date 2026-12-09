using System.ComponentModel.DataAnnotations;
using CampusBook.Core.Entities;

namespace CampusBook.Mvc.Models;

public class AdminCategoryViewModel
{
    public int Id { get; set; }
    [Required, StringLength(60)] public string Name { get; set; } = "";
    [Required, EnumDataType(typeof(ResourceKind))] public ResourceKind Kind { get; set; }
}
