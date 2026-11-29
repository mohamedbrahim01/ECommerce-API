using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Mappings;
using ECommerce.Core.Common;
using ECommerce.Core.Entities;
using ECommerce.Core.Enums;
using ECommerce.Core.Exceptions;
using ECommerce.Core.Interfaces;

namespace ECommerce.Application.Services;

public class OrderService : IOrderService
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> AllowedTransitions =
        new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending] = new[] { OrderStatus.Paid, OrderStatus.Cancelled },
            [OrderStatus.Paid] = new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
            [OrderStatus.Shipped] = new[] { OrderStatus.Delivered },
            [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
            [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
        };

    private readonly IOrderRepository _orders;
    private readonly ICartRepository _carts;
    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;

    public OrderService(IOrderRepository orders, ICartRepository carts, IProductRepository products, IUnitOfWork unitOfWork)
    {
        _orders = orders;
        _carts = carts;
        _products = products;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Converts the user's cart into an order. Order creation, stock decrement and cart clearing are
    /// persisted in a single SaveChanges call (one transaction). Product.RowVersion protects against
    /// two buyers consuming the same stock concurrently.
    /// </summary>
    public async Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await _carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
            throw new BusinessRuleException("Your cart is empty.");

        var orderItems = new List<OrderItem>();
        foreach (var cartItem in cart.Items.OrderBy(i => i.Id))
        {
            var product = cartItem.Product ?? throw new NotFoundException(nameof(Product), cartItem.ProductId);

            if (!product.IsActive)
                throw new BusinessRuleException($"'{product.Name}' is no longer available. Remove it from your cart.");

            if (cartItem.Quantity > product.StockQuantity)
                throw new BusinessRuleException(
                    $"Only {product.StockQuantity} unit(s) of '{product.Name}' are available, but {cartItem.Quantity} are in your cart.");

            product.StockQuantity -= cartItem.Quantity;

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = cartItem.Quantity
            });
        }

        var order = new Order
        {
            UserId = userId,
            OrderNumber = GenerateOrderNumber(),
            Status = OrderStatus.Pending,
            ShippingAddress = request.ShippingAddress.Trim(),
            Items = orderItems,
            TotalAmount = orderItems.Sum(i => i.LineTotal)
        };

        await _orders.AddAsync(order, cancellationToken);
        _carts.RemoveItems(cart.Items.ToList());
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return order.ToResponse();
    }

    public async Task<PagedResult<OrderResponse>> GetUserOrdersAsync(Guid userId, OrderQueryParameters query, CancellationToken cancellationToken = default)
    {
        var result = await _orders.GetPagedAsync(userId, query.Status, query.Page, query.PageSize, cancellationToken);
        return result.Map(o => o.ToResponse());
    }

    public async Task<PagedResult<OrderResponse>> GetAllAsync(OrderQueryParameters query, CancellationToken cancellationToken = default)
    {
        var result = await _orders.GetPagedAsync(null, query.Status, query.Page, query.PageSize, cancellationToken);
        return result.Map(o => o.ToResponse());
    }

    public async Task<OrderResponse> GetByIdAsync(int id, Guid userId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdWithItemsAsync(id, cancellationToken);

        // Customers asking for someone else's order get 404 so order ids cannot be probed.
        if (order is null || (!isAdmin && order.UserId != userId))
            throw new NotFoundException(nameof(Order), id);

        return order.ToResponse();
    }

    public async Task<OrderResponse> CancelAsync(int id, Guid userId, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdWithItemsAsync(id, cancellationToken);
        if (order is null || order.UserId != userId)
            throw new NotFoundException(nameof(Order), id);

        if (order.Status != OrderStatus.Pending)
            throw new BusinessRuleException("Only pending orders can be cancelled.");

        await ApplyStatusAsync(order, OrderStatus.Cancelled, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> UpdateStatusAsync(int id, UpdateOrderStatusRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _orders.GetByIdWithItemsAsync(id, cancellationToken)
                    ?? throw new NotFoundException(nameof(Order), id);

        await ApplyStatusAsync(order, request.Status!.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToResponse();
    }

    private async Task ApplyStatusAsync(Order order, OrderStatus newStatus, CancellationToken cancellationToken)
    {
        if (order.Status == newStatus)
            throw new BusinessRuleException($"The order is already {newStatus}.");

        if (!AllowedTransitions[order.Status].Contains(newStatus))
            throw new BusinessRuleException($"An order cannot move from {order.Status} to {newStatus}.");

        if (newStatus == OrderStatus.Cancelled)
        {
            // Return the reserved stock to the catalog.
            var products = await _products.GetByIdsAsync(order.Items.Select(i => i.ProductId).Distinct(), cancellationToken);
            var byId = products.ToDictionary(p => p.Id);
            foreach (var item in order.Items)
            {
                if (byId.TryGetValue(item.ProductId, out var product))
                    product.StockQuantity += item.Quantity;
            }
        }

        order.Status = newStatus;
    }

    private static string GenerateOrderNumber() =>
        $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
