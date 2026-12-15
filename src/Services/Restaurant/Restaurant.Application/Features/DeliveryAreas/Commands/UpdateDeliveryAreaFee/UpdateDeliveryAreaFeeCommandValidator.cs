
using FluentValidation;

namespace Restaurant.Application.Features.DeliveryAreas.Commands.UpdateDeliveryAreaFee;

public sealed class UpdateDeliveryAreaFeeCommandValidator
    : AbstractValidator<UpdateDeliveryAreaFeeCommand>
{
    public UpdateDeliveryAreaFeeCommandValidator()
    {
        RuleFor(x => x.RestaurantId)
            .NotEmpty();

        RuleFor(x => x.AreaId)
            .NotEmpty();

        RuleFor(x => x.DeliveryFee)
            .GreaterThanOrEqualTo(0);
    }
}
