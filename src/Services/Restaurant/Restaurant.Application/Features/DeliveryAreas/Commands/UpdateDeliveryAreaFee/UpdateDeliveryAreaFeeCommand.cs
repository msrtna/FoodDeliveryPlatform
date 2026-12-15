
using MediatR;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.UpdateDeliveryAreaFee;

public sealed record UpdateDeliveryAreaFeeCommand(
    Guid RestaurantId,
    Guid AreaId,
    decimal DeliveryFee) : IRequest<bool>;
