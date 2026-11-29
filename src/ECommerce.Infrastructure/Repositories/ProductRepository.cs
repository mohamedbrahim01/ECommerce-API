using ECommerce.Core.Common;
using ECommerce.Core.Entities;
using ECommerce.Core.Interfaces;
using ECommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext context) : base(context)
    {
    }

    public Task<Product?> GetByIdWithCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        Set.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        return Set.Where(p => idList.Contains(p.Id)).ToListAsync(cancellationToken);
    }

    public Task<bool> SkuExistsAsync(string sku, int? excludeId, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(p => p.Sku == sku && (excludeId == null || p.Id != excludeId), cancellationToken);

    public async Task<PagedResult<Product>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = Set.AsNoTracking().Include(p => p.Category);

        if (!filter.IncludeInactive)
            query = query.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                p.Sku.Contains(term) ||
                (p.Description != null && p.Description.Contains(term)));
        }

        if (filter.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);

        if (filter.MinPrice.HasValue)
            query = query.Where(p => p.Price >= filter.MinPrice.Value);

        if (filter.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= filter.MaxPrice.Value);

        if (filter.InStockOnly)
            query = query.Where(p => p.StockQuantity > 0);

        var descending = filter.SortDescending;
        IOrderedQueryable<Product> ordered = filter.SortBy?.ToLowerInvariant() switch
        {
            "price" => descending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "created" => descending ? query.OrderByDescending(p => p.CreatedAtUtc) : query.OrderBy(p => p.CreatedAtUtc),
            _ => descending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
        };

        // Id as a tie-breaker keeps pagination deterministic.
        ordered = ordered.ThenBy(p => p.Id);

        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>(items, filter.Page, filter.PageSize, totalCount);
    }
}
