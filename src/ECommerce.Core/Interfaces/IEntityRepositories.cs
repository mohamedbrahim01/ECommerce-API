using ECommerce.Core.Common;
using ECommerce.Core.Entities;
using ECommerce.Core.Enums;

namespace ECommerce.Core.Interfaces;

public interface ICategoryRepository : IRepository<Category>
{
    Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken = default);
    Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken = default);
}

public interface IProductRepository : IRepository<Product>
{
    /// <summary>Returns the (tracked) product including its category.</summary>
    Task<Product?> GetByIdWithCategoryAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Returns tracked products for the given ids (used when adjusting stock).</summary>
    Task<List<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);

    Task<bool> SkuExistsAsync(string sku, int? excludeId, CancellationToken cancellationToken = default);

    Task<PagedResult<Product>> SearchAsync(ProductFilter filter, CancellationToken cancellationToken = default);
}

public interface ICartRepository : IRepository<Cart>
{
    /// <summary>Returns the user's tracked cart with items and products, or null if none exists.</summary>
    Task<Cart?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    void RemoveItem(CartItem item);
    void RemoveItems(IEnumerable<CartItem> items);
}

public interface IOrderRepository : IRepository<Order>
{
    /// <summary>Returns the tracked order including its items.</summary>
    Task<Order?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default);

    /// <param name="userId">When set, only this user's orders are returned.</param>
    Task<PagedResult<Order>> GetPagedAsync(Guid? userId, OrderStatus? status, int page, int pageSize,
        CancellationToken cancellationToken = default);
}
