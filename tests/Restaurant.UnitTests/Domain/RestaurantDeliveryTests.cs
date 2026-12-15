
using Restaurant.Domain.Entities;
using Restaurant.Domain.Exceptions;
using Restaurant.Domain.ValueObjects;
using RestaurantEntity = Restaurant.Domain.Entities.Restaurant;
using Xunit;

namespace Restaurant.UnitTests.Domain;

public sealed class RestaurantDeliveryTests
{
    [Fact]
    public void AddDeliveryArea_ShouldAddArea_WhenAreaBelongsToRestaurant()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var area = CreateDeliveryArea(restaurant.Id);

        // Act
        restaurant.AddDeliveryArea(area);

        // Assert
        Assert.Single(restaurant.DeliveryAreas);
        Assert.Contains(area, restaurant.DeliveryAreas);
    }

    [Fact]
    public void AddDeliveryArea_ShouldThrowDomainException_WhenAreaBelongsToAnotherRestaurant()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var area = CreateDeliveryArea(Guid.NewGuid());

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.AddDeliveryArea(area));

        Assert.Empty(restaurant.DeliveryAreas);
    }

    [Fact]
    public void AddDeliveryArea_ShouldThrowDomainException_WhenCityAlreadyExists()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var firstArea = DeliveryArea.Create(
            restaurant.Id,
            "Tehran",
            "Tehran",
            50000m);

        var duplicateArea = DeliveryArea.Create(
            restaurant.Id,
            "TEHRAN",
            "TEHRAN",
            70000m);

        restaurant.AddDeliveryArea(firstArea);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.AddDeliveryArea(duplicateArea));

        Assert.Single(restaurant.DeliveryAreas);
    }

    [Fact]
    public void RemoveDeliveryArea_ShouldRemoveArea_WhenAreaExists()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var area = CreateDeliveryArea(restaurant.Id);

        restaurant.AddDeliveryArea(area);

        // Act
        restaurant.RemoveDeliveryArea(area.Id);

        // Assert
        Assert.Empty(restaurant.DeliveryAreas);
    }

    [Fact]
    public void RemoveDeliveryArea_ShouldThrowDomainException_WhenAreaDoesNotExist()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.RemoveDeliveryArea(Guid.NewGuid()));
    }

    [Fact]
    public void AddDeliverySlot_ShouldAddSlot_WhenSlotBelongsToRestaurant()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var slot = CreateDeliverySlot(restaurant.Id);

        // Act
        restaurant.AddDeliverySlot(slot);

        // Assert
        Assert.Single(restaurant.DeliverySlots);
        Assert.Contains(slot, restaurant.DeliverySlots);
    }

    [Fact]
    public void AddDeliverySlot_ShouldThrowDomainException_WhenSlotBelongsToAnotherRestaurant()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var slot = CreateDeliverySlot(Guid.NewGuid());

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.AddDeliverySlot(slot));

        Assert.Empty(restaurant.DeliverySlots);
    }

    [Fact]
    public void AddDeliverySlot_ShouldThrowDomainException_WhenSlotsOverlap()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var startTime = DateTime.UtcNow.AddDays(2);

        var firstSlot = DeliverySlot.Create(
            restaurant.Id,
            startTime,
            startTime.AddHours(2),
            10);

        var overlappingSlot = DeliverySlot.Create(
            restaurant.Id,
            startTime.AddHours(1),
            startTime.AddHours(3),
            10);

        restaurant.AddDeliverySlot(firstSlot);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.AddDeliverySlot(overlappingSlot));

        Assert.Single(restaurant.DeliverySlots);
    }

    [Fact]
    public void AddDeliverySlot_ShouldAllowAdjacentSlots()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var startTime = DateTime.UtcNow.AddDays(2);

        var firstSlot = DeliverySlot.Create(
            restaurant.Id,
            startTime,
            startTime.AddHours(1),
            10);

        var secondSlot = DeliverySlot.Create(
            restaurant.Id,
            startTime.AddHours(1),
            startTime.AddHours(2),
            10);

        // Act
        restaurant.AddDeliverySlot(firstSlot);
        restaurant.AddDeliverySlot(secondSlot);

        // Assert
        Assert.Equal(2, restaurant.DeliverySlots.Count);
    }

    [Fact]
    public void RemoveDeliverySlot_ShouldRemoveSlot_WhenSlotExistsAndHasNoReservations()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var slot = CreateDeliverySlot(restaurant.Id);

        restaurant.AddDeliverySlot(slot);

        // Act
        restaurant.RemoveDeliverySlot(slot.Id);

        // Assert
        Assert.Empty(restaurant.DeliverySlots);
    }

    [Fact]
    public void RemoveDeliverySlot_ShouldThrowDomainException_WhenSlotHasReservations()
    {
        // Arrange
        var restaurant = CreateRestaurant();
        var slot = CreateDeliverySlot(restaurant.Id);

        restaurant.AddDeliverySlot(slot);
        slot.Reserve();

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.RemoveDeliverySlot(slot.Id));

        Assert.Single(restaurant.DeliverySlots);
    }

    [Fact]
    public void RemoveDeliverySlot_ShouldThrowDomainException_WhenSlotDoesNotExist()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            restaurant.RemoveDeliverySlot(Guid.NewGuid()));
    }

    private static RestaurantEntity CreateRestaurant()
    {
        return new RestaurantEntity(
            "Test Restaurant",
            new RestaurantAddress(
                "Tehran",
                "Tehran",
                "Valiasr Street"),
            null,
            "02112345678");
    }

    private static DeliveryArea CreateDeliveryArea(Guid restaurantId)
    {
        return DeliveryArea.Create(
            restaurantId,
            "Tehran",
            "Tehran",
            50000m);
    }

    private static DeliverySlot CreateDeliverySlot(Guid restaurantId)
    {
        var startTime = DateTime.UtcNow.AddDays(2);

        return DeliverySlot.Create(
            restaurantId,
            startTime,
            startTime.AddHours(1),
            10);
    }
}
