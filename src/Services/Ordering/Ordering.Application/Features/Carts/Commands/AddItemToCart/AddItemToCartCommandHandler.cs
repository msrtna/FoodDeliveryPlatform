
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;

namespace Ordering.Application.Features.Carts.Commands.AddItemToCart;

public sealed class AddItemToCartCommandHandler
    : IRequestHandler<AddItemToCartCommand, Guid>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;
    private readonly IRestaurantService _restaurantService;

    public AddItemToCartCommandHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService,
        IRestaurantService restaurantService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
        _restaurantService = restaurantService;
    }

    public async Task<Guid> Handle(
        AddItemToCartCommand request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var restaurant = await _restaurantService.GetRestaurantAsync(
            request.RestaurantId,
            cancellationToken);

        if (restaurant is null)
        {
            throw new NotFoundException("Restaurant was not found.");
        }

        if (!restaurant.IsActive)
        {
            throw new ConflictException(
                "Restaurant is not currently active.");
        }

        var menuItem = await _restaurantService.GetMenuItemAsync(
            request.RestaurantId,
            request.CategoryId,
            request.MenuItemId,
            cancellationToken);

        if (menuItem is null)
        {
            throw new NotFoundException("Menu item was not found.");
        }

        if (!menuItem.IsAvailable)
        {
            throw new ConflictException(
                "Menu item is not currently available.");
        }

        var cart = await _dbContext.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.CustomerId == customerId,
                cancellationToken);

        if (cart is null)
        {
            cart = Cart.Create(customerId, request.RestaurantId);

            cart.AddItem(
                menuItem.Id,
                menuItem.Name,
                menuItem.Price,
                request.Quantity);

            await _dbContext.Carts.AddAsync(
                cart,
                cancellationToken);
        }
        else
        {
            if (cart.RestaurantId != request.RestaurantId)
            {
                if (!request.ConfirmReplaceExistingCart)
                {
                    throw new ConflictException(
                        "Your cart already contains items from another restaurant. " +
                        "Confirm replacing your cart to continue.");
                }

                cart.ReplaceRestaurant(request.RestaurantId);
            }

            cart.AddItem(
                menuItem.Id,
                menuItem.Name,
                menuItem.Price,
                request.Quantity);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return cart.Id;
    }
}
