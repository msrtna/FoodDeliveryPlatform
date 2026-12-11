
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;

namespace Ordering.IntegrationTests.Features.Carts;

public sealed class AddItemToCartTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private static readonly Guid RestaurantId =
        Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid CategoryId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid MenuItemId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    public AddItemToCartTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AddItem_ShouldCreateCart_WhenCartDoesNotExist()
    {
        // Arrange
        await ResetCartAsync();

        var request = new AddItemToCartRequest(
            RestaurantId,
            CategoryId,
            MenuItemId,
            1);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/carts/items",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AddItemToCartResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.CartId);

        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var savedCart = await dbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(result.CartId, savedCart.Id);
        Assert.Equal(RestaurantId, savedCart.RestaurantId);

        var item = Assert.Single(savedCart.Items);

        Assert.Equal(MenuItemId, item.MenuItemId);
        Assert.Equal("Test Menu Item", item.MenuItemName);
        Assert.Equal(15.50m, item.UnitPrice);
        Assert.Equal(1, item.Quantity);
    }

    [Fact]
    public async Task AddItem_ShouldReturnConflictAndPreserveCart_WhenReplacementIsNotConfirmed()
    {
        // Arrange
        await ResetCartAsync();

        var existingRestaurantId = Guid.NewGuid();
        var originalCart = Cart.Create(
            CustomWebApplicationFactory.TestUserId,
            existingRestaurantId);

        originalCart.AddItem(
            Guid.NewGuid(),
            "Burger",
            10m,
            2);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            await dbContext.Database.EnsureCreatedAsync();

            dbContext.Carts.Add(originalCart);
            await dbContext.SaveChangesAsync();
        }

        var originalCartId = originalCart.Id;

        var request = new AddItemToCartRequest(
            RestaurantId,
            CategoryId,
            MenuItemId,
            1,
            ConfirmReplaceExistingCart: false);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/carts/items",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var verificationScope =
            _factory.Services.CreateScope();

        var verificationDbContext = verificationScope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var savedCart = await verificationDbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(originalCartId, savedCart.Id);
        Assert.Equal(existingRestaurantId, savedCart.RestaurantId);

        var item = Assert.Single(savedCart.Items);

        Assert.Equal("Burger", item.MenuItemName);
        Assert.Equal(10m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
    }

    [Fact]
    public async Task AddItem_ShouldReplaceCart_WhenReplacementIsConfirmed()
    {
        // Arrange
        await ResetCartAsync();

        var existingRestaurantId = Guid.NewGuid();

        var originalCart = Cart.Create(
            CustomWebApplicationFactory.TestUserId,
            existingRestaurantId);

        originalCart.AddItem(
            Guid.NewGuid(),
            "Burger",
            10m,
            2);

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            await dbContext.Database.EnsureCreatedAsync();

            dbContext.Carts.Add(originalCart);
            await dbContext.SaveChangesAsync();
        }

        var originalCartId = originalCart.Id;

        var request = new AddItemToCartRequest(
            RestaurantId,
            CategoryId,
            MenuItemId,
            1,
            ConfirmReplaceExistingCart: true);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/carts/items",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AddItemToCartResponse>();

        Assert.NotNull(result);
        Assert.Equal(originalCartId, result.CartId);

        using var verificationScope =
            _factory.Services.CreateScope();

        var verificationDbContext = verificationScope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var savedCart = await verificationDbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(originalCartId, savedCart.Id);
        Assert.Equal(RestaurantId, savedCart.RestaurantId);

        var item = Assert.Single(savedCart.Items);

        Assert.Equal(MenuItemId, item.MenuItemId);
        Assert.Equal("Test Menu Item", item.MenuItemName);
        Assert.Equal(15.50m, item.UnitPrice);
        Assert.Equal(1, item.Quantity);
    }

    private async Task ResetCartAsync()
    {
        using var scope = _factory.Services.CreateScope();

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

    private sealed record AddItemToCartRequest(
        Guid RestaurantId,
        Guid CategoryId,
        Guid MenuItemId,
        int Quantity = 1,
        bool ConfirmReplaceExistingCart = false);

    private sealed record AddItemToCartResponse(Guid CartId);
}
