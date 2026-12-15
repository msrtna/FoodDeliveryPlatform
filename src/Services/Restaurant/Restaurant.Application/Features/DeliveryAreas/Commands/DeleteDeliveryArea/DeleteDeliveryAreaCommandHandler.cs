
using MediatR;
using Restaurant.Application.Abstractions.Persistence;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.DeleteDeliveryArea;

public sealed class DeleteDeliveryAreaCommandHandler
    : IRequestHandler<DeleteDeliveryAreaCommand, bool>
{
    private readonly IRestaurantRepository _restaurantRepository;

    public DeleteDeliveryAreaCommandHandler(
        IRestaurantRepository restaurantRepository)
    {
        _restaurantRepository = restaurantRepository;
    }


    public async Task<bool> Handle(
        DeleteDeliveryAreaCommand request,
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

        restaurant.RemoveDeliveryArea(request.AreaId);

        await _restaurantRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

}
