
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Restaurant.Infrastructure.Persistence.Context;
using Restaurant.IntegrationTests.Infrastructure;

namespace Restaurant.IntegrationTests.Restaurants;

public sealed class RestaurantDeliveryAreasTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RestaurantDeliveryAreasTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<Guid> CreateRestaurantAsync()
    {
        var uniqueId = Guid.NewGuid().ToString("N");

        var request = new
        {
            Name = $"Delivery Area Test Restaurant {uniqueId}",
            Description = "Restaurant for delivery area integration tests.",
            Province = "Tehran",
            City = "Tehran",
            StreetAddress = "Valiasr Street",
            PostalCode = "1234567890",
            PhoneNumber = "02112345678"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/restaurants",
            request);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Status: {(int)response.StatusCode}\nResponse: {responseBody}");

        using var document = JsonDocument.Parse(responseBody);

        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }

    private async Task<Guid> CreateDeliveryAreaAsync(
        Guid restaurantId,
        string province = "Tehran",
        string city = "Tehran",
        decimal deliveryFee = 50000)
    {
        var request = new
        {
            Province = province,
            City = city,
            DeliveryFee = deliveryFee
        };

        var response = await _client.PostAsJsonAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas",
            request);

        if (!response.IsSuccessStatusCode)
        {
            var responseBodyy = await response.Content.ReadAsStringAsync();

            throw new Exception(
                $"Create Delivery Area failed. " +
                $"Status: {(int)response.StatusCode}. " +
                $"Response: {responseBodyy}");
        }


        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Status: {(int)response.StatusCode}\nResponse: {responseBody}");

        using var document = JsonDocument.Parse(responseBody);

        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }

    [Fact]
    public async Task Create_WhenRequestIsValid_ReturnsCreatedAndPersistsDeliveryArea()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        var request = new
        {
            Province = "Tehran",
            City = "Tehran",
            DeliveryFee = 50000m
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas",
            request);

        var responseBody = await response.Content.ReadAsStringAsync();

        // Assert - HTTP response
        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            $"Status: {(int)response.StatusCode}\nResponse: {responseBody}");

        Assert.NotNull(response.Headers.Location);

        using var document = JsonDocument.Parse(responseBody);

        var areaId = document.RootElement
            .GetProperty("id")
            .GetGuid();

        Assert.NotEqual(Guid.Empty, areaId);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RestaurantDbContext>();

        var area = await dbContext.DeliveryAreas
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == areaId);

        Assert.NotNull(area);
        Assert.Equal(restaurantId, area.RestaurantId);
        Assert.Equal(request.Province, area.Province);
        Assert.Equal(request.City, area.City);
        Assert.Equal(request.DeliveryFee, area.DeliveryFee);
        Assert.True(area.IsActive);
    }

    [Fact]
    public async Task Get_WhenDeliveryAreasExist_ReturnsDeliveryAreas()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        await CreateDeliveryAreaAsync(
            restaurantId,
            "Tehran",
            "Tehran",
            50000);

        await CreateDeliveryAreaAsync(
            restaurantId,
            "Alborz",
            "Karaj",
            40000);

        // Act
        var response = await _client.GetAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var areas = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(2, areas.GetArrayLength());

        var returnedAreas = areas.EnumerateArray().ToList();

        Assert.Contains(
            returnedAreas,
            area =>
                area.GetProperty("city").GetString() == "Tehran" &&
                area.GetProperty("deliveryFee").GetDecimal() == 50000);

        Assert.Contains(
            returnedAreas,
            area =>
                area.GetProperty("city").GetString() == "Karaj" &&
                area.GetProperty("deliveryFee").GetDecimal() == 40000);
    }

    [Fact]
    public async Task Get_WhenRestaurantDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateFee_WhenAreaExists_ReturnsNoContentAndUpdatesFee()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        var areaId = await CreateDeliveryAreaAsync(
            restaurantId,
            "Tehran",
            "Tehran",
            50000);

        var request = new
        {
            DeliveryFee = 75000m
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}",
            request);

        // Assert - HTTP response
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RestaurantDbContext>();

        var area = await dbContext.DeliveryAreas
            .AsNoTracking()
            .SingleAsync(x => x.Id == areaId);

        Assert.Equal(75000m, area.DeliveryFee);
    }

    [Fact]
    public async Task UpdateFee_WhenAreaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();
        var areaId = Guid.NewGuid();

        var request = new
        {
            DeliveryFee = 75000m
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateFee_WhenFeeIsNegative_ReturnsBadRequest()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        var areaId = await CreateDeliveryAreaAsync(
            restaurantId);

        var request = new
        {
            DeliveryFee = -1000m
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Deactivate_WhenAreaExists_ReturnsNoContentAndDeactivatesArea()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        var areaId = await CreateDeliveryAreaAsync(
            restaurantId);

        // Act
        var response = await _client.PatchAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}/deactivate",
            null);

        // Assert - HTTP response
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RestaurantDbContext>();

        var area = await dbContext.DeliveryAreas
            .AsNoTracking()
            .SingleAsync(x => x.Id == areaId);

        Assert.False(area.IsActive);
    }

    [Fact]
    public async Task Activate_WhenAreaExists_ReturnsNoContentAndActivatesArea()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        var areaId = await CreateDeliveryAreaAsync(
            restaurantId);

        var deactivateResponse = await _client.PatchAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}/deactivate",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            deactivateResponse.StatusCode);

        // Act
        var response = await _client.PatchAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}/activate",
            null);

        // Assert - HTTP response
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RestaurantDbContext>();

        var area = await dbContext.DeliveryAreas
            .AsNoTracking()
            .SingleAsync(x => x.Id == areaId);

        Assert.True(area.IsActive);
    }

    [Fact]
    public async Task Delete_WhenAreaExists_ReturnsNoContentAndRemovesArea()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();

        var areaId = await CreateDeliveryAreaAsync(
            restaurantId);

        // Act
        var response = await _client.DeleteAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}");

        // Assert - HTTP response
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RestaurantDbContext>();

        var areaExists = await dbContext.DeliveryAreas
            .AsNoTracking()
            .AnyAsync(x => x.Id == areaId);

        Assert.False(areaExists);
    }

    [Fact]
    public async Task Delete_WhenAreaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var restaurantId = await CreateRestaurantAsync();
        var areaId = Guid.NewGuid();

        // Act
        var response = await _client.DeleteAsync(
            $"/api/restaurants/{restaurantId}/delivery-areas/{areaId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
