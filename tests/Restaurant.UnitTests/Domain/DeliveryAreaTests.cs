
using Restaurant.Domain.Entities;
using Restaurant.Domain.Exceptions;
using Xunit;

namespace Restaurant.UnitTests.Domain;

public sealed class DeliveryAreaTests
{
    [Fact]
    public void Create_ShouldCreateDeliveryArea_WhenInputIsValid()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        // Act
        var area = DeliveryArea.Create(
            restaurantId,
            "Tehran",
            "Tehran",
            50000m);

        // Assert
        Assert.NotEqual(Guid.Empty, area.Id);
        Assert.Equal(restaurantId, area.RestaurantId);
        Assert.Equal("Tehran", area.Province);
        Assert.Equal("Tehran", area.City);
        Assert.Equal(50000m, area.DeliveryFee);
        Assert.True(area.IsActive);
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenRestaurantIdIsEmpty()
    {
        // Act & Assert
        Assert.Throws<DomainException>(() =>
            DeliveryArea.Create(
                Guid.Empty,
                "Tehran",
                "Tehran",
                50000m));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_ShouldThrowDomainException_WhenProvinceIsInvalid(
        string? province)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() =>
            DeliveryArea.Create(
                Guid.NewGuid(),
                province!,
                "Tehran",
                50000m));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_ShouldThrowDomainException_WhenCityIsInvalid(
        string? city)
    {
        // Act & Assert
        Assert.Throws<DomainException>(() =>
            DeliveryArea.Create(
                Guid.NewGuid(),
                "Tehran",
                city!,
                50000m));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenProvinceExceedsMaximumLength()
    {
        // Arrange
        var province = new string('A', 101);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            DeliveryArea.Create(
                Guid.NewGuid(),
                province,
                "Tehran",
                50000m));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenCityExceedsMaximumLength()
    {
        // Arrange
        var city = new string('A', 101);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            DeliveryArea.Create(
                Guid.NewGuid(),
                "Tehran",
                city,
                50000m));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenDeliveryFeeIsNegative()
    {
        // Act & Assert
        Assert.Throws<DomainException>(() =>
            DeliveryArea.Create(
                Guid.NewGuid(),
                "Tehran",
                "Tehran",
                -1m));
    }

    [Fact]
    public void Create_ShouldAllowZeroDeliveryFee()
    {
        // Act
        var area = DeliveryArea.Create(
            Guid.NewGuid(),
            "Tehran",
            "Tehran",
            0m);

        // Assert
        Assert.Equal(0m, area.DeliveryFee);
    }

    [Fact]
    public void UpdateDeliveryFee_ShouldUpdateFee_WhenValueIsValid()
    {
        // Arrange
        var area = CreateDeliveryArea();

        // Act
        area.UpdateDeliveryFee(75000m);

        // Assert
        Assert.Equal(75000m, area.DeliveryFee);
    }

    [Fact]
    public void UpdateDeliveryFee_ShouldThrowDomainException_WhenFeeIsNegative()
    {
        // Arrange
        var area = CreateDeliveryArea();

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            area.UpdateDeliveryFee(-1m));
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var area = CreateDeliveryArea();

        // Act
        area.Deactivate();

        // Assert
        Assert.False(area.IsActive);
    }

    [Fact]
    public void Activate_ShouldSetIsActiveToTrue()
    {
        // Arrange
        var area = CreateDeliveryArea();
        area.Deactivate();

        // Act
        area.Activate();

        // Assert
        Assert.True(area.IsActive);
    }

    private static DeliveryArea CreateDeliveryArea()
    {
        return DeliveryArea.Create(
            Guid.NewGuid(),
            "Tehran",
            "Tehran",
            50000m);
    }
}
