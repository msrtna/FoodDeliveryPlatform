
using MediatR;

namespace Ordering.Application.Features.Carts.Queries.GetCart;

public sealed record GetCartQuery : IRequest<CartDto>;

public sealed record CartDto(
    Guid Id,
    Guid RestaurantId,
    IReadOnlyCollection<CartItemDto> Items,
    decimal Subtotal,
    int TotalItems,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CartItemDto(
    Guid Id,
    Guid MenuItemId,
    string MenuItemName,
    decimal UnitPrice,
    int Quantity,
    decimal TotalPrice);
