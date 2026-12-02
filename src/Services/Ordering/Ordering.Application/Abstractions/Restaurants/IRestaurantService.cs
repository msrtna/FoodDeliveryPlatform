
namespace Ordering.Application.Abstractions.Restaurants;

public interface IRestaurantService
{
    Task<RestaurantMenuItemDto?> GetMenuItemAsync(
        Guid restaurantId,
        Guid categoryId,
        Guid menuItemId,
        CancellationToken cancellationToken = default);

    Task<RestaurantDto?> GetRestaurantAsync(
        Guid restaurantId,
        CancellationToken cancellationToken = default);
}

public sealed record RestaurantMenuItemDto(
    Guid Id,
    Guid CategoryId,
    string Name,
    decimal Price,
    bool IsAvailable);

public sealed record RestaurantDto(
    Guid Id,
    string Name,
    string PhoneNumber,
    bool IsActive);
