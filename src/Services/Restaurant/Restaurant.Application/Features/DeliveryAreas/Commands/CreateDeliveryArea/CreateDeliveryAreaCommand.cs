
using MediatR;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.CreateDeliveryArea;

public sealed record CreateDeliveryAreaCommand(
    Guid RestaurantId,
    string Province,
    string City,
    decimal DeliveryFee) : IRequest<Guid?>;
