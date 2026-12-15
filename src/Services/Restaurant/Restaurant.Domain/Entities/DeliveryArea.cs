
using Restaurant.Domain.Common;
using Restaurant.Domain.Exceptions;

namespace Restaurant.Domain.Entities;

public sealed class DeliveryArea : BaseEntity
{
    public Guid RestaurantId { get; private set; }

    public string Province { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    public decimal DeliveryFee { get; private set; }

    public bool IsActive { get; private set; }

    private DeliveryArea()
    {
    }

    private DeliveryArea(
        Guid restaurantId,
        string province,
        string city,
        decimal deliveryFee)
    {
        RestaurantId = restaurantId;
        Province = ValidateRequiredText(province, nameof(Province), 100);
        City = ValidateRequiredText(city, nameof(City), 100);
        DeliveryFee = ValidateDeliveryFee(deliveryFee);
        IsActive = true;
    }

    public static DeliveryArea Create(
        Guid restaurantId,
        string province,
        string city,
        decimal deliveryFee)
    {
        if (restaurantId == Guid.Empty)
        {
            throw new DomainException("Restaurant ID is required.");
        }

        return new DeliveryArea(
            restaurantId,
            province,
            city,
            deliveryFee);
    }

    public void UpdateDeliveryFee(decimal deliveryFee)
    {
        DeliveryFee = ValidateDeliveryFee(deliveryFee);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static decimal ValidateDeliveryFee(decimal deliveryFee)
    {
        if (deliveryFee < 0)
        {
            throw new DomainException(
                "Delivery fee cannot be negative.");
        }

        return deliveryFee;
    }

    private static string ValidateRequiredText(
        string value,
        string fieldName,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} is required.");
        }

        value = value.Trim();

        if (value.Length > maxLength)
        {
            throw new DomainException(
                $"{fieldName} cannot exceed {maxLength} characters.");
        }

        return value;
    }
}
