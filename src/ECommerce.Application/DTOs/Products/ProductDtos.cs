using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.DTOs.Products;

public class ProductRequest
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required, StringLength(50, MinimumLength = 2)]
    public string Sku { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Url, StringLength(500)]
    public string? ImageUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be a positive integer.")]
    public int CategoryId { get; set; }

    public bool IsActive { get; set; } = true;
}

public class ProductQueryParameters
{
    /// <summary>Free-text search over name, description and SKU.</summary>
    [StringLength(100)]
    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal? MaxPrice { get; set; }

    public bool InStockOnly { get; set; }

    /// <summary>Admin only: include deactivated products. Ignored for other callers.</summary>
    public bool IncludeInactive { get; set; }

    /// <summary>name | price | created (default: name).</summary>
    [RegularExpression("(?i)^(name|price|created)$", ErrorMessage = "SortBy must be one of: name, price, created.")]
    public string? SortBy { get; set; }

    public bool SortDescending { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}

public record ProductResponse(
    int Id,
    string Name,
    string? Description,
    string Sku,
    decimal Price,
    int StockQuantity,
    string? ImageUrl,
    bool IsActive,
    int CategoryId,
    string CategoryName);
