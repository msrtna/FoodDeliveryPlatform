
using MediatR;

namespace Ordering.Application.Features.Carts.Commands.UpdateCartItemQuantity;

public sealed record UpdateCartItemQuantityCommand(
    Guid MenuItemId,
    int Quantity) : IRequest;
