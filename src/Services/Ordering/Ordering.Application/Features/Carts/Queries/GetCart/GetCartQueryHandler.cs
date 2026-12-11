
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Domain.Exceptions;

namespace Ordering.Application.Features.Carts.Queries.GetCart;

public sealed class GetCartQueryHandler
    : IRequestHandler<GetCartQuery, CartDto>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetCartQueryHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<CartDto> Handle(
        GetCartQuery request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var cart = await _dbContext.Carts
            .AsNoTracking()
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.CustomerId == customerId,
                cancellationToken);

        if (cart is null)
        {
            throw new NotFoundException(
                "Cart was not found.");
        }

        var items = cart.Items
            .Select(item => new CartItemDto(
                item.Id,
                item.MenuItemId,
                item.MenuItemName,
                item.UnitPrice,
                item.Quantity,
                item.TotalPrice))
            .ToArray();

        return new CartDto(
            cart.Id,
            cart.RestaurantId,
            items,
            cart.Subtotal,
            cart.TotalItems,
            cart.CreatedAtUtc,
            cart.UpdatedAtUtc);
    }
}
