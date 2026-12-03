
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.IntegrationTests.Infrastructure;

namespace Ordering.IntegrationTests.Services.Restaurants;

public sealed class RestaurantServiceClientIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RestaurantServiceClientIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetRestaurantAsync_ShouldReturnRestaurant_WhenRestaurantExists()
    {
        // Arrange
        var restaurantId = Guid.Parse(
            "33333333-3333-3333-3333-333333333333");

        using var scope = _factory.Services.CreateScope();

        var restaurantService = scope.ServiceProvider
            .GetRequiredService<IRestaurantService>();

        // Act
        var result = await restaurantService.GetRestaurantAsync(
            restaurantId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(restaurantId, result.Id);
        Assert.Equal("Test Restaurant", result.Name);
        Assert.Equal("09123456789", result.PhoneNumber);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetMenuItemAsync_ShouldReturnMenuItem_WhenMenuItemExists()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        var categoryId = Guid.Parse(
            "22222222-2222-2222-2222-222222222222");

        var menuItemId = Guid.Parse(
            "11111111-1111-1111-1111-111111111111");

        using var scope = _factory.Services.CreateScope();

        var restaurantService = scope.ServiceProvider
            .GetRequiredService<IRestaurantService>();

        // Act
        var result = await restaurantService.GetMenuItemAsync(
            restaurantId,
            categoryId,
            menuItemId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(menuItemId, result.Id);
        Assert.Equal(categoryId, result.CategoryId);
        Assert.Equal("Test Menu Item", result.Name);
        Assert.Equal(15.50m, result.Price);
        Assert.True(result.IsAvailable);
    }
}
