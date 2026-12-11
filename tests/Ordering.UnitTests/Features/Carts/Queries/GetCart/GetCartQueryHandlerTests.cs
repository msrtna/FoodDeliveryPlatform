
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Carts.Queries.GetCart;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;

namespace Ordering.UnitTests.Features.Carts.Queries.GetCart;

public sealed class GetCartQueryHandlerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly OrderingDbContext _dbContext;
    private readonly FakeCurrentUserService _currentUserService;

    public GetCartQueryHandlerTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<OrderingDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new OrderingDbContext(options);
        _dbContext.Database.EnsureCreated();

        _currentUserService = new FakeCurrentUserService();
    }

    [Fact]
    public async Task Handle_ShouldReturnCartWithItems_WhenCartExists()
    {
        // Arrange
        var cart = Cart.Create(
            _currentUserService.UserId,
            Guid.NewGuid());

        cart.AddItem(
            Guid.NewGuid(),
            "Pizza",
            15.50m,
            2);

        cart.AddItem(
            Guid.NewGuid(),
            "Burger",
            10m,
            1);

        await _dbContext.Carts.AddAsync(cart);
        await _dbContext.SaveChangesAsync();

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(
            new GetCartQuery(),
            CancellationToken.None);

        // Assert
        Assert.Equal(cart.Id, result.Id);
        Assert.Equal(cart.RestaurantId, result.RestaurantId);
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
    public async Task Handle_ShouldThrowNotFoundException_WhenCartDoesNotExist()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        var act = () => handler.Handle(
            new GetCartQuery(),
            CancellationToken.None);

        // Assert
        var exception = await Assert.ThrowsAsync<NotFoundException>(
            act);

        Assert.Equal("Cart was not found.", exception.Message);
    }

    [Fact]
    public async Task Handle_ShouldReturnOnlyCurrentCustomerCart()
    {
        // Arrange
        var anotherCustomerCart = Cart.Create(
            Guid.NewGuid(),
            Guid.NewGuid());

        anotherCustomerCart.AddItem(
            Guid.NewGuid(),
            "Another Customer Pizza",
            20m,
            1);

        await _dbContext.Carts.AddAsync(anotherCustomerCart);

        var currentCustomerCart = Cart.Create(
            _currentUserService.UserId,
            Guid.NewGuid());

        currentCustomerCart.AddItem(
            Guid.NewGuid(),
            "My Pizza",
            12m,
            2);

        await _dbContext.Carts.AddAsync(currentCustomerCart);
        await _dbContext.SaveChangesAsync();

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(
            new GetCartQuery(),
            CancellationToken.None);

        // Assert
        Assert.Equal(currentCustomerCart.Id, result.Id);
        Assert.Single(result.Items);
        Assert.Equal("My Pizza", result.Items.First().MenuItemName);
        Assert.Equal(2, result.TotalItems);
        Assert.Equal(24m, result.Subtotal);
    }

    private GetCartQueryHandler CreateHandler()
    {
        return new GetCartQueryHandler(
            _dbContext,
            _currentUserService);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private sealed class FakeCurrentUserService
        : ICurrentUserService
    {
        public Guid UserId { get; } = Guid.NewGuid();
        public Task<string> GetPhoneNumberAsync(
    CancellationToken cancellationToken)
        {
            return Task.FromResult("+353851234567");
        }
    }
}
