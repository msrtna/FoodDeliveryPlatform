
using MediatR;
using Microsoft.Extensions.Logging;
using Restaurant.Application.Abstractions.Persistence;
using Restaurant.Domain.Entities;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.CreateDeliveryArea;

public sealed class CreateDeliveryAreaCommandHandler
    : IRequestHandler<CreateDeliveryAreaCommand, Guid?>
{
    private readonly IRestaurantRepository _restaurantRepository;
    private readonly ILogger<CreateDeliveryAreaCommandHandler> _logger;

    public CreateDeliveryAreaCommandHandler(
        IRestaurantRepository restaurantRepository,
        ILogger<CreateDeliveryAreaCommandHandler> logger)
    {
        _restaurantRepository = restaurantRepository;
        _logger = logger;
    }

    public async Task<Guid?> Handle(
        CreateDeliveryAreaCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Getting restaurant {RestaurantId}",
                request.RestaurantId);

            var restaurant = await _restaurantRepository.GetByIdAsync(
                request.RestaurantId,
                cancellationToken);

            if (restaurant is null)
                return null;

            _logger.LogInformation(
                "Creating delivery area for restaurant {RestaurantId}",
                request.RestaurantId);

            var deliveryArea = DeliveryArea.Create(
                request.RestaurantId,
                request.Province,
                request.City,
                request.DeliveryFee);

            restaurant.AddDeliveryArea(deliveryArea);

            _logger.LogInformation(
                "Saving delivery area {DeliveryAreaId}",
                deliveryArea.Id);

            await _restaurantRepository.SaveChangesAsync(
                cancellationToken);

            _logger.LogInformation(
                "Delivery area {DeliveryAreaId} created successfully",
                deliveryArea.Id);

            return deliveryArea.Id;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to create delivery area for restaurant {RestaurantId}",
                request.RestaurantId);

            throw;
        }
    }
}
