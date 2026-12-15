
using MediatR;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.ActivateDeliveryArea;

public sealed record ActivateDeliveryAreaCommand(
    Guid RestaurantId,
    Guid AreaId) : IRequest<bool>;
