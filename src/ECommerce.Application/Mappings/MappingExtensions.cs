using ECommerce.Application.DTOs.Cart;
using ECommerce.Application.DTOs.Categories;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.DTOs.Products;
using ECommerce.Core.Entities;

namespace ECommerce.Application.Mappings;

public static class MappingExtensions
{
    public static CategoryResponse ToResponse(this Category category) =>
        new(category.Id, category.Name, category.Description);

    public static ProductResponse ToResponse(this Product product) =>
        new(product.Id, product.Name, product.Description, product.Sku, product.Price, product.StockQuantity,
            product.ImageUrl, product.IsActive, product.CategoryId, product.Category?.Name ?? string.Empty);

    public static CartResponse ToResponse(this Cart cart)
    {
        var items = cart.Items
            .OrderBy(i => i.Id)
            .Select(i =>
            {
                var price = i.Product?.Price ?? 0m;
                return new CartItemResponse(
                    i.Id,
                    i.ProductId,
                    i.Product?.Name ?? string.Empty,
                    price,
                    i.Quantity,
                    price * i.Quantity,
                    i.Product?.StockQuantity ?? 0,
                    i.Product?.IsActive ?? false);
            })
            .ToList();

        return new CartResponse(cart.Id, items, items.Sum(i => i.Quantity), items.Sum(i => i.LineTotal));
    }

    public static CartResponse EmptyCart() => new(0, Array.Empty<CartItemResponse>(), 0, 0m);

    public static OrderResponse ToResponse(this Order order) =>
        new(order.Id, order.OrderNumber, order.UserId, order.Status, order.TotalAmount, order.ShippingAddress,
            order.CreatedAtUtc,
            order.Items
                .OrderBy(i => i.Id)
                .Select(i => new OrderItemResponse(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
                .ToList());
}
