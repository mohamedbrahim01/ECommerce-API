using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs.Cart;
using ECommerce.Application.Interfaces;
using ECommerce.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Roles = Roles.Customer)]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class CartController : ControllerBase
{
    private readonly ICartService _cart;

    public CartController(ICartService cart)
    {
        _cart = cart;
    }

    /// <summary>Gets the current customer's cart.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartResponse>> Get(CancellationToken cancellationToken) =>
        Ok(await _cart.GetCartAsync(User.GetUserId(), cancellationToken));

    /// <summary>Adds a product to the cart (quantities for an existing product are summed).</summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartResponse>> AddItem([FromBody] AddCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(await _cart.AddItemAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Sets the quantity of a cart item.</summary>
    [HttpPut("items/{itemId:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartResponse>> UpdateItem(int itemId, [FromBody] UpdateCartItemRequest request, CancellationToken cancellationToken) =>
        Ok(await _cart.UpdateItemAsync(User.GetUserId(), itemId, request, cancellationToken));

    /// <summary>Removes an item from the cart.</summary>
    [HttpDelete("items/{itemId:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartResponse>> RemoveItem(int itemId, CancellationToken cancellationToken) =>
        Ok(await _cart.RemoveItemAsync(User.GetUserId(), itemId, cancellationToken));

    /// <summary>Removes all items from the cart.</summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
    {
        await _cart.ClearAsync(User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
