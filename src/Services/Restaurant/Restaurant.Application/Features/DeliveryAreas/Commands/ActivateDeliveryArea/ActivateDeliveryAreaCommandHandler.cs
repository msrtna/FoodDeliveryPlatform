
using MediatR;
using Restaurant.Application.Abstractions.Persistence;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.ActivateDeliveryArea;

public sealed class ActivateDeliveryAreaCommandHandler
    : IRequestHandler<ActivateDeliveryAreaCommand, bool>
{
    private readonly IRestaurantRepository _restaurantRepository;

    public ActivateDeliveryAreaCommandHandler(
        IRestaurantRepository restaurantRepository)
    {
        _restaurantRepository = restaurantRepository;
    }

    public async Task<bool> Handle(
        ActivateDeliveryAreaCommand request,
        CancellationToken cancellationToken)
    {
        var restaurant = await _restaurantRepository.GetByIdAsync(
            request.RestaurantId,
            cancellationToken);

        if (restaurant is null)
            return false;

        var area = restaurant.DeliveryAreas
            .FirstOrDefault(x => x.Id == request.AreaId);

        if (area is null)
            return false;

        area.Activate();

        await _restaurantRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
