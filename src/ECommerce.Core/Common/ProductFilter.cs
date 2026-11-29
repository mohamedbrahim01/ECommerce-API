namespace ECommerce.Core.Common;

public sealed class ProductFilter
{
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public bool InStockOnly { get; init; }
    public bool IncludeInactive { get; init; }

    /// <summary>One of: name, price, created.</summary>
    public string? SortBy { get; init; }
    public bool SortDescending { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
