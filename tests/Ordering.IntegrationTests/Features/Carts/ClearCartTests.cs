
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.IntegrationTests.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.IntegrationTests.Features.Carts;

public sealed class ClearCartTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid RestaurantId =
        Guid.Parse("33333333-3333-3333-3333-333333333333");

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ClearCartTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ClearCart_ShouldReturnNoContent_AndRemoveAllItems()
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

        cart.AddItem(Guid.NewGuid(), "Pizza", 15.50m, 2);
        cart.AddItem(Guid.NewGuid(), "Burger", 12m, 1);

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync();

        var response = await _client.DeleteAsync("/api/carts");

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
    public async Task ClearCart_ShouldReturnNotFound_WhenCartDoesNotExist()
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

        var response = await _client.DeleteAsync("/api/carts");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
