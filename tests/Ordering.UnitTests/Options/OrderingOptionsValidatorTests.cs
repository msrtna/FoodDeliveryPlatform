using FluentValidation.TestHelper;
using Ordering.Application.Options;

namespace Ordering.UnitTests.Options;

public sealed class OrderingOptionsValidatorTests
{
    private readonly OrderingOptionsValidator _validator = new();

    [Fact]
    public void Validate_WhenAllValuesAreValid_ShouldNotHaveValidationErrors()
    {
        var options = new OrderingOptions
        {
            PaymentTimeoutMinutes = 60,
            RestaurantResponseTimeoutMinutes = 10
        };

        var result = _validator.TestValidate(options);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenPaymentTimeoutIsNotPositive_ShouldHaveValidationError(
        int paymentTimeoutMinutes)
    {
        var options = new OrderingOptions
        {
            PaymentTimeoutMinutes = paymentTimeoutMinutes,
            RestaurantResponseTimeoutMinutes = 10
        };

        var result = _validator.TestValidate(options);

        result.ShouldHaveValidationErrorFor(
            x => x.PaymentTimeoutMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenRestaurantResponseTimeoutIsNotPositive_ShouldHaveValidationError(
        int restaurantResponseTimeoutMinutes)
    {
        var options = new OrderingOptions
        {
            PaymentTimeoutMinutes = 60,
            RestaurantResponseTimeoutMinutes = restaurantResponseTimeoutMinutes
        };

        var result = _validator.TestValidate(options);

        result.ShouldHaveValidationErrorFor(
            x => x.RestaurantResponseTimeoutMinutes);
    }
}