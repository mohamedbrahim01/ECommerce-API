using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs.Orders;
using ECommerce.Application.Interfaces;
using ECommerce.Core.Common;
using ECommerce.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders)
    {
        _orders = orders;
    }

    /// <summary>Creates an order from the current cart (Customer). Stock is reserved and the cart is emptied.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await _orders.CreateAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>Order history of the current customer, newest first (Customer).</summary>
    [HttpGet]
    [Authorize(Roles = Roles.Customer)]
    [ProducesResponseType(typeof(PagedResult<OrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<OrderResponse>>> GetMine([FromQuery] OrderQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _orders.GetUserOrdersAsync(User.GetUserId(), query, cancellationToken));

    /// <summary>All orders of all customers, newest first (Admin).</summary>
    [HttpGet("all")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(PagedResult<OrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<OrderResponse>>> GetAll([FromQuery] OrderQueryParameters query, CancellationToken cancellationToken) =>
        Ok(await _orders.GetAllAsync(query, cancellationToken));

    /// <summary>Gets one order. Customers can only read their own orders; admins can read any.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await _orders.GetByIdAsync(id, User.GetUserId(), User.IsInRole(Roles.Admin), cancellationToken));

    /// <summary>Cancels one of the current customer's pending orders and returns the stock (Customer).</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.Customer)]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> Cancel(int id, CancellationToken cancellationToken) =>
        Ok(await _orders.CancelAsync(id, User.GetUserId(), cancellationToken));

    /// <summary>Changes an order's status following the allowed workflow (Admin).</summary>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await _orders.UpdateStatusAsync(id, request, cancellationToken));
}
