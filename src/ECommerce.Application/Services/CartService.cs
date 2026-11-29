using ECommerce.Application.DTOs.Cart;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Mappings;
using ECommerce.Core.Entities;
using ECommerce.Core.Exceptions;
using ECommerce.Core.Interfaces;

namespace ECommerce.Application.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _carts;
    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;

    public CartService(ICartRepository carts, IProductRepository products, IUnitOfWork unitOfWork)
    {
        _carts = carts;
        _products = products;
        _unitOfWork = unitOfWork;
    }

    public async Task<CartResponse> GetCartAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await _carts.GetByUserIdAsync(userId, cancellationToken);
        return cart is null ? MappingExtensions.EmptyCart() : cart.ToResponse();
    }

    public async Task<CartResponse> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _products.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null || !product.IsActive)
            throw new NotFoundException(nameof(Product), request.ProductId);

        var cart = await _carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            await _carts.AddAsync(cart, cancellationToken);
        }

        var existing = cart.Items.FirstOrDefault(i => i.ProductId == product.Id);
        var newQuantity = (existing?.Quantity ?? 0) + request.Quantity;
        EnsureStock(product, newQuantity);

        if (existing is null)
            cart.Items.Add(new CartItem { ProductId = product.Id, Product = product, Quantity = newQuantity });
        else
            existing.Quantity = newQuantity;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetCartAsync(userId, cancellationToken);
    }

    public async Task<CartResponse> UpdateItemAsync(Guid userId, int itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await _carts.GetByUserIdAsync(userId, cancellationToken);
        var item = cart?.Items.FirstOrDefault(i => i.Id == itemId)
                   ?? throw new NotFoundException(nameof(CartItem), itemId);

        var product = item.Product ?? throw new NotFoundException(nameof(Product), item.ProductId);
        if (!product.IsActive)
            throw new BusinessRuleException($"'{product.Name}' is no longer available. Remove it from your cart.");

        EnsureStock(product, request.Quantity);
        item.Quantity = request.Quantity;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetCartAsync(userId, cancellationToken);
    }

    public async Task<CartResponse> RemoveItemAsync(Guid userId, int itemId, CancellationToken cancellationToken = default)
    {
        var cart = await _carts.GetByUserIdAsync(userId, cancellationToken);
        var item = cart?.Items.FirstOrDefault(i => i.Id == itemId)
                   ?? throw new NotFoundException(nameof(CartItem), itemId);

        _carts.RemoveItem(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetCartAsync(userId, cancellationToken);
    }

    public async Task ClearAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await _carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
            return;

        _carts.RemoveItems(cart.Items.ToList());
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureStock(Product product, int requestedQuantity)
    {
        if (requestedQuantity > product.StockQuantity)
            throw new BusinessRuleException(
                $"Only {product.StockQuantity} unit(s) of '{product.Name}' are available, but {requestedQuantity} were requested.");
    }
}
