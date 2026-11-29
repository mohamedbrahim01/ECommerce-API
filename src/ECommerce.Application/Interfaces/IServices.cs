using ECommerce.Application.DTOs.Cart;
using ECommerce.Application.DTOs.Categories;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.DTOs.Products;
using ECommerce.Core.Common;

namespace ECommerce.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default);
    Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IProductService
{
    Task<PagedResult<ProductResponse>> SearchAsync(ProductQueryParameters query, CancellationToken cancellationToken = default);
    Task<ProductResponse> GetByIdAsync(int id, bool includeInactive, CancellationToken cancellationToken = default);
    Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductResponse> UpdateAsync(int id, ProductRequest request, CancellationToken cancellationToken = default);

    /// <summary>Soft delete: the product is deactivated so existing orders keep their history.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface ICartService
{
    Task<CartResponse> GetCartAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<CartResponse> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartResponse> UpdateItemAsync(Guid userId, int itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartResponse> RemoveItemAsync(Guid userId, int itemId, CancellationToken cancellationToken = default);
    Task ClearAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderResponse>> GetUserOrdersAsync(Guid userId, OrderQueryParameters query, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderResponse>> GetAllAsync(OrderQueryParameters query, CancellationToken cancellationToken = default);
    Task<OrderResponse> GetByIdAsync(int id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<OrderResponse> CancelAsync(int id, Guid userId, CancellationToken cancellationToken = default);
    Task<OrderResponse> UpdateStatusAsync(int id, UpdateOrderStatusRequest request, CancellationToken cancellationToken = default);
}
