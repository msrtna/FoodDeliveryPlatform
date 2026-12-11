
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;

namespace Ordering.IntegrationTests.Features.Carts;

public sealed class UpdateCartItemQuantityTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public UpdateCartItemQuantityTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UpdateQuantity_ShouldReturnNoContent_AndUpdateCart()
    {
        // Arrange
        var menuItemId = Guid.NewGuid();

        await RemoveExistingCartAsync();

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            await dbContext.Database.EnsureCreatedAsync();

            var cart = Cart.Create(
                CustomWebApplicationFactory.TestUserId,
                Guid.NewGuid());

            cart.AddItem(menuItemId, "Pizza", 15m, 2);

            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync();
        }

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/carts/items/{menuItemId}",
            new UpdateQuantityRequest(5));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();

        var verifyDbContext = verifyScope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var updatedCart = await verifyDbContext.Carts
            .AsNoTracking()
            .Include(cart => cart.Items)
            .SingleAsync(
                cart => cart.CustomerId ==
                    CustomWebApplicationFactory.TestUserId);

        var item = Assert.Single(updatedCart.Items);

        Assert.Equal(menuItemId, item.MenuItemId);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(15m, item.UnitPrice);
        Assert.Equal(75m, updatedCart.Subtotal);
    }

    [Fact]
    public async Task UpdateQuantity_ShouldReturnNotFound_WhenItemDoesNotExist()
    {
        // Arrange
        await RemoveExistingCartAsync();

        var menuItemId = Guid.NewGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            await dbContext.Database.EnsureCreatedAsync();

            var cart = Cart.Create(
                CustomWebApplicationFactory.TestUserId,
                Guid.NewGuid());

            cart.AddItem(Guid.NewGuid(), "Pizza", 15m, 2);

            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync();
        }

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/carts/items/{menuItemId}",
            new UpdateQuantityRequest(3));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task RemoveExistingCartAsync()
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

    private sealed record UpdateQuantityRequest(int Quantity);
}
