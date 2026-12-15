
using MediatR;
using Restaurant.Application.Abstractions.Persistence;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.UpdateDeliveryAreaFee;

public sealed class UpdateDeliveryAreaFeeCommandHandler
    : IRequestHandler<UpdateDeliveryAreaFeeCommand, bool>
{
    private readonly IRestaurantRepository _restaurantRepository;

    public UpdateDeliveryAreaFeeCommandHandler(
        IRestaurantRepository restaurantRepository)
    {
        _restaurantRepository = restaurantRepository;
    }

    public async Task<bool> Handle(
        UpdateDeliveryAreaFeeCommand request,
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

        area.UpdateDeliveryFee(request.DeliveryFee);

        await _restaurantRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
