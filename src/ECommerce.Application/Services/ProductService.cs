using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Mappings;
using ECommerce.Core.Common;
using ECommerce.Core.Entities;
using ECommerce.Core.Exceptions;
using ECommerce.Core.Interfaces;

namespace ECommerce.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IProductRepository products, ICategoryRepository categories, IUnitOfWork unitOfWork)
    {
        _products = products;
        _categories = categories;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<ProductResponse>> SearchAsync(ProductQueryParameters query, CancellationToken cancellationToken = default)
    {
        if (query.MinPrice.HasValue && query.MaxPrice.HasValue && query.MinPrice > query.MaxPrice)
            throw new ValidationException(nameof(query.MinPrice), "MinPrice cannot be greater than MaxPrice.");

        var filter = new ProductFilter
        {
            Search = query.Search,
            CategoryId = query.CategoryId,
            MinPrice = query.MinPrice,
            MaxPrice = query.MaxPrice,
            InStockOnly = query.InStockOnly,
            IncludeInactive = query.IncludeInactive,
            SortBy = query.SortBy,
            SortDescending = query.SortDescending,
            Page = query.Page,
            PageSize = query.PageSize
        };

        var result = await _products.SearchAsync(filter, cancellationToken);
        return result.Map(p => p.ToResponse());
    }

    public async Task<ProductResponse> GetByIdAsync(int id, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdWithCategoryAsync(id, cancellationToken);
        if (product is null || (!product.IsActive && !includeInactive))
            throw new NotFoundException(nameof(Product), id);

        return product.ToResponse();
    }

    public async Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(request.CategoryId, cancellationToken)
                       ?? throw new ValidationException(nameof(request.CategoryId), $"Category {request.CategoryId} does not exist.");

        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await _products.SkuExistsAsync(sku, null, cancellationToken))
            throw new ConflictException($"A product with SKU '{sku}' already exists.");

        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Sku = sku,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            ImageUrl = request.ImageUrl?.Trim(),
            IsActive = request.IsActive,
            CategoryId = category.Id,
            Category = category
        };

        await _products.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> UpdateAsync(int id, ProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdWithCategoryAsync(id, cancellationToken)
                      ?? throw new NotFoundException(nameof(Product), id);

        var category = await _categories.GetByIdAsync(request.CategoryId, cancellationToken)
                       ?? throw new ValidationException(nameof(request.CategoryId), $"Category {request.CategoryId} does not exist.");

        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await _products.SkuExistsAsync(sku, id, cancellationToken))
            throw new ConflictException($"A product with SKU '{sku}' already exists.");

        product.Name = request.Name.Trim();
        product.Description = request.Description?.Trim();
        product.Sku = sku;
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.ImageUrl = request.ImageUrl?.Trim();
        product.IsActive = request.IsActive;
        product.CategoryId = category.Id;
        product.Category = category;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return product.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(id, cancellationToken)
                      ?? throw new NotFoundException(nameof(Product), id);

        // Soft delete keeps referential integrity with historical orders and carts.
        product.IsActive = false;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
