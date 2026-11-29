using System.ComponentModel.DataAnnotations;
using ECommerce.Core.Enums;

namespace ECommerce.Application.DTOs.Orders;

public class CreateOrderRequest
{
    [Required, StringLength(500, MinimumLength = 10)]
    public string ShippingAddress { get; set; } = string.Empty;
}

public class UpdateOrderStatusRequest
{
    [Required, EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; set; }
}

public class OrderQueryParameters
{
    public OrderStatus? Status { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}

public record OrderItemResponse(int ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderResponse(
    int Id,
    string OrderNumber,
    Guid UserId,
    OrderStatus Status,
    decimal TotalAmount,
    string ShippingAddress,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemResponse> Items);
