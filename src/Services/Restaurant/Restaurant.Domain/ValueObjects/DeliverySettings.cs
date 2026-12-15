
using Restaurant.Domain.Exceptions;

namespace Restaurant.Domain.ValueObjects;

public sealed record DeliverySettings
{
    public decimal MinimumOrderAmount { get; }

    public DeliverySettings(decimal minimumOrderAmount)
    {
        if (minimumOrderAmount < 0)
        {
            throw new DomainException(
                "Minimum order amount cannot be negative.");
        }

        MinimumOrderAmount = minimumOrderAmount;
    }
}
