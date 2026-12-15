
using MediatR;
using Restaurant.Application.Features.DeliveryAreas.DTOs;

namespace Restaurant.Application.Features.DeliveryAreas.Queries.GetRestaurantDeliveryAreas;

public sealed record GetRestaurantDeliveryAreasQuery(
    Guid RestaurantId) : IRequest<IReadOnlyCollection<DeliveryAreaDto>?>;
