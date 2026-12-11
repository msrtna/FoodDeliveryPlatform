
using FluentValidation;

namespace Ordering.Application.Features.Carts.Commands.AddItemToCart;

public sealed class AddItemToCartCommandValidator
    : AbstractValidator<AddItemToCartCommand>
{
    public AddItemToCartCommandValidator()
    {
        RuleFor(command => command.RestaurantId)
            .NotEmpty()
            .WithMessage("Restaurant ID is required.");

        RuleFor(command => command.CategoryId)
            .NotEmpty()
            .WithMessage("Category ID is required.");

        RuleFor(command => command.MenuItemId)
            .NotEmpty()
            .WithMessage("Menu item ID is required.");

        RuleFor(command => command.Quantity)
            .GreaterThan(0)
            .WithMessage("Quantity must be greater than zero.");
    }
}
