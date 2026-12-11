
using FluentValidation.TestHelper;
using Ordering.Application.Features.Carts.Commands.RemoveCartItem;
using Xunit;

namespace Ordering.UnitTests.Features.Carts.Commands.RemoveCartItem;

public sealed class RemoveCartItemCommandValidatorTests
{
    private readonly RemoveCartItemCommandValidator _validator = new();

    [Fact]
    public void Validate_ShouldNotHaveError_WhenMenuItemIdIsValid()
    {
        var command = new RemoveCartItemCommand(Guid.NewGuid());

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ShouldHaveError_WhenMenuItemIdIsEmpty()
    {
        var command = new RemoveCartItemCommand(Guid.Empty);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.MenuItemId);
    }
}
