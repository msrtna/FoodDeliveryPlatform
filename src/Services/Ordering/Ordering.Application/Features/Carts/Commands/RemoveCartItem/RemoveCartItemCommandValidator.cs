
using FluentValidation;

namespace Ordering.Application.Features.Carts.Commands.RemoveCartItem;

public sealed class RemoveCartItemCommandValidator
    : AbstractValidator<RemoveCartItemCommand>
{
    public RemoveCartItemCommandValidator()
    {
        RuleFor(x => x.MenuItemId)
            .NotEmpty();
    }
}
