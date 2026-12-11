
using MediatR;

namespace Ordering.Application.Features.Carts.Commands.RemoveCartItem;

public sealed record RemoveCartItemCommand(
    Guid MenuItemId) : IRequest;
