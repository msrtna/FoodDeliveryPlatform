
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Domain.Exceptions;

namespace Ordering.Application.Features.Carts.Commands.UpdateCartItemQuantity;

public sealed class UpdateCartItemQuantityCommandHandler
    : IRequestHandler<UpdateCartItemQuantityCommand>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public UpdateCartItemQuantityCommandHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task Handle(
        UpdateCartItemQuantityCommand request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var cart = await _dbContext.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.CustomerId == customerId,
                cancellationToken);

        if (cart is null)
            throw new NotFoundException("Cart was not found.");

        try
        {
            cart.UpdateItemQuantity(
                request.MenuItemId,
                request.Quantity);
        }
        catch (KeyNotFoundException)
        {
            throw new NotFoundException("Cart item was not found.");
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
