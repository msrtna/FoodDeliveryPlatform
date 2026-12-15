
namespace Restaurant.Application.Features.DeliveryAreas.DTOs;

public sealed record DeliveryAreaDto(
    Guid Id,
    Guid RestaurantId,
    string Province,
    string City,
    decimal DeliveryFee,
    bool IsActive);
