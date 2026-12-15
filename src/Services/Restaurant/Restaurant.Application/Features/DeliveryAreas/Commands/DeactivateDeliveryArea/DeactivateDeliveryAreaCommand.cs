
using MediatR;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.DeactivateDeliveryArea;

public sealed record DeactivateDeliveryAreaCommand(
    Guid RestaurantId,
    Guid AreaId) : IRequest<bool>;
