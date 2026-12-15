
using MediatR;
using Restaurant.Application.Abstractions.Persistence;
using Restaurant.Application.Features.DeliveryAreas.DTOs;

namespace Restaurant.Application.Features.DeliveryAreas.Queries.GetRestaurantDeliveryAreas;

public sealed class GetRestaurantDeliveryAreasQueryHandler
    : IRequestHandler<
        GetRestaurantDeliveryAreasQuery,
        IReadOnlyCollection<DeliveryAreaDto>?>
{
    private readonly IRestaurantRepository _restaurantRepository;

    public GetRestaurantDeliveryAreasQueryHandler(
        IRestaurantRepository restaurantRepository)
    {
        _restaurantRepository = restaurantRepository;
    }

    public async Task<IReadOnlyCollection<DeliveryAreaDto>?> Handle(
        GetRestaurantDeliveryAreasQuery request,
        CancellationToken cancellationToken)
    {
        var restaurant = await _restaurantRepository.GetByIdAsync(
            request.RestaurantId,
            cancellationToken);

        if (restaurant is null)
            return null;

        return restaurant.DeliveryAreas
            .OrderBy(x => x.Province)
            .ThenBy(x => x.City)
            .Select(x => new DeliveryAreaDto(
                x.Id,
                x.RestaurantId,
                x.Province,
                x.City,
                x.DeliveryFee,
                x.IsActive))
            .ToList();
    }
}
