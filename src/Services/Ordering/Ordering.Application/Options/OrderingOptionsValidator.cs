using FluentValidation;

namespace Ordering.Application.Options;

public sealed class OrderingOptionsValidator
    : AbstractValidator<OrderingOptions>
{
    public OrderingOptionsValidator()
    {
        RuleFor(x => x.PaymentTimeoutMinutes)
            .GreaterThan(0);

        RuleFor(x => x.RestaurantResponseTimeoutMinutes)
            .GreaterThan(0);
    }
}