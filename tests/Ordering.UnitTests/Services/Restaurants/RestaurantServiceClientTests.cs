
using System.Net;
using System.Text;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.Infrastructure.Services.Restaurants;

namespace Ordering.UnitTests.Services.Restaurants;

public sealed class RestaurantServiceClientTests
{
    [Fact]
    public async Task GetRestaurantAsync_ShouldReturnRestaurant_WhenRestaurantExists()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            Assert.Equal(
                $"/api/restaurants/{restaurantId}",
                request.RequestUri!.AbsolutePath);

            return Task.FromResult(CreateJsonResponse(
                """
                {
                    "id": "11111111-1111-1111-1111-111111111111",
                    "name": "Test Restaurant",
                    "phoneNumber": "09123456789",
                    "isActive": true
                }
                """));
        });

        var client = CreateService(handler);

        // Act
        var result = await client.GetRestaurantAsync(restaurantId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), result.Id);
        Assert.Equal("Test Restaurant", result.Name);
        Assert.Equal("09123456789", result.PhoneNumber);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetRestaurantAsync_ShouldReturnNull_WhenRestaurantDoesNotExist()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));

        var client = CreateService(handler);

        // Act
        var result = await client.GetRestaurantAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetMenuItemAsync_ShouldReturnMenuItem_WhenMenuItemExists()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var menuItemId = Guid.NewGuid();

        var handler = new FakeHttpMessageHandler((request, _) =>
        {
            Assert.Equal(
                $"/api/restaurants/{restaurantId}/menu-categories/{categoryId}/menu-items/{menuItemId}",
                request.RequestUri!.AbsolutePath);

            return Task.FromResult(CreateJsonResponse(
                $$"""
                {
                    "id": "{{menuItemId}}",
                    "menuCategoryId": "{{categoryId}}",
                    "name": "Test Pizza",
                    "price": 15.50,
                    "isAvailable": true
                }
                """));
        });

        var client = CreateService(handler);

        // Act
        var result = await client.GetMenuItemAsync(
            restaurantId,
            categoryId,
            menuItemId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(menuItemId, result.Id);
        Assert.Equal(categoryId, result.CategoryId);
        Assert.Equal("Test Pizza", result.Name);
        Assert.Equal(15.50m, result.Price);
        Assert.True(result.IsAvailable);
    }

    [Fact]
    public async Task GetMenuItemAsync_ShouldReturnNull_WhenMenuItemDoesNotExist()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));

        var client = CreateService(handler);

        // Act
        var result = await client.GetMenuItemAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetRestaurantAsync_ShouldThrowHttpRequestException_WhenRequestFails()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(
                HttpStatusCode.InternalServerError)));

        var client = CreateService(handler);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GetRestaurantAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetRestaurantAsync_ShouldRespectCancellationToken()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        var handler = new FakeHttpMessageHandler((_, _) =>
            throw new InvalidOperationException(
                "The HTTP handler should not be called."));

        var client = CreateService(handler);

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetRestaurantAsync(
                Guid.NewGuid(),
                cancellationTokenSource.Token));
    }

    private static IRestaurantService CreateService(
        HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://restaurant.test/")
        };

        return new RestaurantServiceClient(httpClient);
    }

    private static HttpResponseMessage CreateJsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json")
        };
    }

    private sealed class FakeHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        : HttpMessageHandler
    {

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return handler(request, cancellationToken);
        }

    }
}
