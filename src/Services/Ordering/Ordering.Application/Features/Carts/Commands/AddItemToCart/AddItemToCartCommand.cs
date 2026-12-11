
using MediatR;

namespace Ordering.Application.Features.Carts.Commands.AddItemToCart;

public sealed record AddItemToCartCommand(
    Guid RestaurantId,
    Guid CategoryId,
    Guid MenuItemId,
    int Quantity = 1,
    bool ConfirmReplaceExistingCart = false) : IRequest<Guid>;
