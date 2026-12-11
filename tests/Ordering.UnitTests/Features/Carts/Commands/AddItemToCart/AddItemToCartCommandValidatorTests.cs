
using FluentValidation.TestHelper;
using Ordering.Application.Features.Carts.Commands.AddItemToCart;

namespace Ordering.UnitTests.Features.Carts.Commands.AddItemToCart;

public sealed class AddItemToCartCommandValidatorTests
{
    private readonly AddItemToCartCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldNotHaveError_WhenCommandIsValid()
    {
        var command = new AddItemToCartCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            2);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(nameof(AddItemToCartCommand.RestaurantId))]
    [InlineData(nameof(AddItemToCartCommand.CategoryId))]
    [InlineData(nameof(AddItemToCartCommand.MenuItemId))]
    public void Validate_ShouldHaveError_WhenRequiredIdIsEmpty(string propertyName)
    {
        var command = new AddItemToCartCommand(
            propertyName == nameof(AddItemToCartCommand.RestaurantId)
                ? Guid.Empty : Guid.NewGuid(),
            propertyName == nameof(AddItemToCartCommand.CategoryId)
                ? Guid.Empty : Guid.NewGuid(),
            propertyName == nameof(AddItemToCartCommand.MenuItemId)
                ? Guid.Empty : Guid.NewGuid(),
            1);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(propertyName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ShouldHaveError_WhenQuantityIsNotPositive(int quantity)
    {
        var command = new AddItemToCartCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            quantity);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(command => command.Quantity);
    }
}
