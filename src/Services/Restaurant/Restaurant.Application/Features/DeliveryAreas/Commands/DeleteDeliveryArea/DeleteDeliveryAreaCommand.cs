
using MediatR;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.DeleteDeliveryArea;

public sealed record DeleteDeliveryAreaCommand(
    Guid RestaurantId,
    Guid AreaId) : IRequest<bool>;
