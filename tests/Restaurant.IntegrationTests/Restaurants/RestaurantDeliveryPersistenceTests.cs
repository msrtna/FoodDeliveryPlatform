
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Restaurant.Domain.Entities;
using Restaurant.Domain.ValueObjects;
using Restaurant.IntegrationTests.Infrastructure;
using Restaurant.Infrastructure.Persistence.Context;
using RestaurantEntity = Restaurant.Domain.Entities.Restaurant;

namespace Restaurant.IntegrationTests.Restaurants;

public sealed class RestaurantDeliveryPersistenceTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RestaurantDeliveryPersistenceTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SaveChanges_ShouldPersistDeliveryDataCorrectly()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        var startTime = DateTime.UtcNow.AddDays(3);
        var endTime = startTime.AddHours(1);

        var restaurant = new RestaurantEntity(
            "Delivery Integration Restaurant",
            new RestaurantAddress(
                "Tehran",
                "Tehran",
                "Valiasr Street"),
            "Delivery persistence test",
            "02112345678");

        var deliveryArea = DeliveryArea.Create(
            restaurant.Id,
            "Tehran",
            "Tehran",
            50000m);

        var deliverySlot = DeliverySlot.Create(
            restaurant.Id,
            startTime,
            endTime,
            10);

        restaurant.AddDeliveryArea(deliveryArea);
        restaurant.AddDeliverySlot(deliverySlot);

        restaurant.UpdateDeliverySettings(
            new DeliverySettings(250000m));

        // Act
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<RestaurantDbContext>();

            dbContext.Restaurants.Add(restaurant);

            await dbContext.SaveChangesAsync();
        }

        // Assert
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<RestaurantDbContext>();

            var savedRestaurant = await dbContext.Restaurants
                .AsNoTracking()
                .Include(r => r.DeliveryAreas)
                .Include(r => r.DeliverySlots)
                .SingleAsync(r => r.Id == restaurant.Id);

            Assert.Equal(
                250000m,
                savedRestaurant.DeliverySettings.MinimumOrderAmount);

            var savedArea = Assert.Single(
                savedRestaurant.DeliveryAreas);

            Assert.Equal(restaurant.Id, savedArea.RestaurantId);
            Assert.Equal("Tehran", savedArea.Province);
            Assert.Equal("Tehran", savedArea.City);
            Assert.Equal(50000m, savedArea.DeliveryFee);
            Assert.True(savedArea.IsActive);

            var savedSlot = Assert.Single(
                savedRestaurant.DeliverySlots);

            Assert.Equal(restaurant.Id, savedSlot.RestaurantId);
            Assert.Equal(10, savedSlot.Capacity);
            Assert.Equal(0, savedSlot.ReservedOrders);
            Assert.Equal(10, savedSlot.AvailableCapacity);
            Assert.True(savedSlot.IsActive);
        }
    }
}
