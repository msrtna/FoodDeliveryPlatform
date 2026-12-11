
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.IntegrationTests.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.IntegrationTests.Features.Carts;

public sealed class RemoveCartItemTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid RestaurantId =
        Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly Guid MenuItemId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public RemoveCartItemTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task RemoveItem_ShouldReturnNoContent_AndRemoveItem()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await dbContext.Database.EnsureCreatedAsync();

        var existingCart = await dbContext.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.CustomerId == CustomWebApplicationFactory.TestUserId);

        if (existingCart is not null)
        {
            dbContext.Carts.Remove(existingCart);
            await dbContext.SaveChangesAsync();
        }

        var cart = Cart.Create(
            CustomWebApplicationFactory.TestUserId,
            RestaurantId);

        cart.AddItem(MenuItemId, "Test Menu Item", 15.50m, 2);

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync();

        var response = await _client.DeleteAsync(
            $"/api/carts/items/{MenuItemId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        dbContext.ChangeTracker.Clear();

        var updatedCart = await dbContext.Carts
            .Include(x => x.Items)
            .FirstAsync(x => x.CustomerId == CustomWebApplicationFactory.TestUserId);

        Assert.Empty(updatedCart.Items);
        Assert.Equal(0m, updatedCart.Subtotal);
        Assert.Equal(0, updatedCart.TotalItems);
    }

    [Fact]
    public async Task RemoveItem_ShouldReturnNotFound_WhenItemDoesNotExist()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await dbContext.Database.EnsureCreatedAsync();

        var existingCart = await dbContext.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.CustomerId == CustomWebApplicationFactory.TestUserId);

        if (existingCart is not null)
        {
            dbContext.Carts.Remove(existingCart);
            await dbContext.SaveChangesAsync();
        }

        var cart = Cart.Create(
            CustomWebApplicationFactory.TestUserId,
            RestaurantId);

        cart.AddItem(MenuItemId, "Test Menu Item", 15.50m);

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync();

        var response = await _client.DeleteAsync(
            $"/api/carts/items/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var unchangedCart = await dbContext.Carts
            .Include(x => x.Items)
            .FirstAsync(x => x.CustomerId == CustomWebApplicationFactory.TestUserId);

        Assert.Single(unchangedCart.Items);
    }
}
