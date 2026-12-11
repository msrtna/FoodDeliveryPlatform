
using FluentValidation.TestHelper;
using Ordering.Application.Features.Carts.Commands.UpdateCartItemQuantity;

namespace Ordering.UnitTests.Features.Carts.Commands.UpdateCartItemQuantity;

public sealed class UpdateCartItemQuantityCommandValidatorTests
{
    private readonly UpdateCartItemQuantityCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldNotHaveError_WhenCommandIsValid()
    {
        var command = new UpdateCartItemQuantityCommand(
            Guid.NewGuid(),
            3);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ShouldHaveError_WhenMenuItemIdIsEmpty()
    {
        var command = new UpdateCartItemQuantityCommand(
            Guid.Empty,
            3);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.MenuItemId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ShouldHaveError_WhenQuantityIsInvalid(int quantity)
    {
        var command = new UpdateCartItemQuantityCommand(
            Guid.NewGuid(),
            quantity);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Quantity);
    }
}
