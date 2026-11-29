using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.DTOs.Cart;

public class AddCartItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ProductId must be a positive integer.")]
    public int ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; } = 1;
}

public class UpdateCartItemRequest
{
    [Range(1, 1000)]
    public int Quantity { get; set; }
}

public record CartItemResponse(
    int Id,
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    int AvailableStock,
    bool IsProductActive);

public record CartResponse(int Id, IReadOnlyList<CartItemResponse> Items, int TotalItems, decimal TotalPrice);
