
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordering.Application.Features.Carts.Commands.AddItemToCart;
using Ordering.Application.Features.Carts.Commands.ClearCart;
using Ordering.Application.Features.Carts.Commands.RemoveCartItem;
using Ordering.Application.Features.Carts.Commands.UpdateCartItemQuantity;
using Ordering.Application.Features.Carts.Queries.GetCart;

namespace Ordering.Api.Controllers;

[ApiController]
[Route("api/carts")]
[Authorize]
public sealed class CartsController : ControllerBase
{
    private readonly ISender _sender;

    public CartsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartDto>> GetCart(
        CancellationToken cancellationToken)
    {
        var cart = await _sender.Send(
            new GetCartQuery(),
            cancellationToken);

        return Ok(cart);
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(AddItemToCartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AddItemToCartResponse>> AddItem(
        [FromBody] AddItemToCartRequest request,
        CancellationToken cancellationToken)
    {
        var cartId = await _sender.Send(
            new AddItemToCartCommand(
                request.RestaurantId,
                request.CategoryId,
                request.MenuItemId,
                request.Quantity,
                request.ConfirmReplaceExistingCart),
            cancellationToken);

        return Ok(new AddItemToCartResponse(cartId));
    }

    [HttpPut("items/{menuItemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateItemQuantity(
        Guid menuItemId,
        [FromBody] UpdateCartItemQuantityRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new UpdateCartItemQuantityCommand(
                menuItemId,
                request.Quantity),
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("items/{menuItemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(
        Guid menuItemId,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new RemoveCartItemCommand(menuItemId),
            cancellationToken);

        return NoContent();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ClearCart(
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new ClearCartCommand(),
            cancellationToken);

        return NoContent();
    }
}

public sealed record AddItemToCartRequest(
    Guid RestaurantId,
    Guid CategoryId,
    Guid MenuItemId,
    int Quantity = 1,
    bool ConfirmReplaceExistingCart = false);

public sealed record AddItemToCartResponse(Guid CartId);

public sealed record UpdateCartItemQuantityRequest(int Quantity);
