
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;

namespace Ordering.IntegrationTests.Features.Carts;

public sealed class GetCartTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetCartTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCart_ShouldReturnCart_WhenCartExists()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            await dbContext.Database.EnsureCreatedAsync();

            var cart = Cart.Create(
                CustomWebApplicationFactory.TestUserId,
                restaurantId);

            cart.AddItem(Guid.NewGuid(), "Pizza", 15.50m, 2);
            cart.AddItem(Guid.NewGuid(), "Burger", 10m, 1);

            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync();
        }

        // Act
        var response = await _client.GetAsync("/api/carts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CartResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(restaurantId, result.RestaurantId);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(3, result.TotalItems);
        Assert.Equal(41m, result.Subtotal);

        Assert.Contains(result.Items, item =>
            item.MenuItemName == "Pizza"
            && item.UnitPrice == 15.50m
            && item.Quantity == 2
            && item.TotalPrice == 31m);

        Assert.Contains(result.Items, item =>
            item.MenuItemName == "Burger"
            && item.UnitPrice == 10m
            && item.Quantity == 1
            && item.TotalPrice == 10m);
    }


    [Fact]
    public async Task GetCart_ShouldReturnNotFound_WhenCartDoesNotExist()
    {
        // Arrange
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            await dbContext.Database.EnsureCreatedAsync();

            var existingCart = await dbContext.Carts
                .Include(cart => cart.Items)
                .FirstOrDefaultAsync(
                    cart => cart.CustomerId ==
                        CustomWebApplicationFactory.TestUserId);

            if (existingCart is not null)
            {
                dbContext.Carts.Remove(existingCart);
                await dbContext.SaveChangesAsync();
            }
        }

        // Act
        var response = await _client.GetAsync("/api/carts");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    private sealed record CartResponse(
        Guid Id,
        Guid RestaurantId,
        IReadOnlyCollection<CartItemResponse> Items,
        decimal Subtotal,
        int TotalItems,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc);

    private sealed record CartItemResponse(
        Guid Id,
        Guid MenuItemId,
        string MenuItemName,
        decimal UnitPrice,
        int Quantity,
        decimal TotalPrice);
}
