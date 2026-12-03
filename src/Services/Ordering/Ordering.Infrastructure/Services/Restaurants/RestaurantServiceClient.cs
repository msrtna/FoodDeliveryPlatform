
using System.Net;
using System.Net.Http.Json;
using Ordering.Application.Abstractions.Restaurants;

namespace Ordering.Infrastructure.Services.Restaurants;

public sealed class RestaurantServiceClient : IRestaurantService
{
    private readonly HttpClient _httpClient;

    public RestaurantServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<RestaurantDto?> GetRestaurantAsync(
        Guid restaurantId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/restaurants/{restaurantId}",
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<RestaurantDto>(
            cancellationToken);
    }

    public async Task<RestaurantMenuItemDto?> GetMenuItemAsync(
        Guid restaurantId,
        Guid categoryId,
        Guid menuItemId,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            $"api/restaurants/{restaurantId}/menu-categories/{categoryId}/menu-items/{menuItemId}",
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        var menuItem = await response.Content
            .ReadFromJsonAsync<RestaurantMenuItemResponse>(
                cancellationToken);

        if (menuItem is null)
            return null;

        return new RestaurantMenuItemDto(
            menuItem.Id,
            menuItem.MenuCategoryId,
            menuItem.Name,
            menuItem.Price,
            menuItem.IsAvailable);
    }

    private sealed record RestaurantMenuItemResponse(
        Guid Id,
        Guid MenuCategoryId,
        string Name,
        decimal Price,
        bool IsAvailable);
}
