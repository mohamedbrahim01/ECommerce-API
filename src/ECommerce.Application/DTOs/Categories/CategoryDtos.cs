using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.DTOs.Categories;

public class CategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public record CategoryResponse(int Id, string Name, string? Description);
