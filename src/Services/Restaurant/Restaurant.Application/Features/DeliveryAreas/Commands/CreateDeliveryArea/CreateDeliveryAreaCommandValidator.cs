
using FluentValidation;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.CreateDeliveryArea;

public sealed class CreateDeliveryAreaCommandValidator
    : AbstractValidator<CreateDeliveryAreaCommand>
{
    public CreateDeliveryAreaCommandValidator()
    {
        RuleFor(x => x.RestaurantId)
            .NotEmpty();

        RuleFor(x => x.Province)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.City)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.DeliveryFee)
            .GreaterThanOrEqualTo(0);
    }
}
