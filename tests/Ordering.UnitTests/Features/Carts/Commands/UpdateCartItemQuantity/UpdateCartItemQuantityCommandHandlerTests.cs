
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Carts.Commands.UpdateCartItemQuantity;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;

namespace Ordering.UnitTests.Features.Carts.Commands.UpdateCartItemQuantity;

public sealed class UpdateCartItemQuantityCommandHandlerTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly OrderingDbContext _dbContext;
    private readonly FakeCurrentUserService _currentUserService;

    public UpdateCartItemQuantityCommandHandlerTests()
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
    public async Task Handle_ShouldUpdateItemQuantity_WhenCartAndItemExist()
    {
        // Arrange
        var menuItemId = Guid.NewGuid();

        var cart = Cart.Create(
            _currentUserService.UserId,
            Guid.NewGuid());

        cart.AddItem(menuItemId, "Pizza", 15m, 2);

        await _dbContext.Carts.AddAsync(cart);
        await _dbContext.SaveChangesAsync();

        var handler = CreateHandler();

        // Act
        await handler.Handle(
            new UpdateCartItemQuantityCommand(menuItemId, 5),
            CancellationToken.None);

        // Assert
        var updatedCart = await _dbContext.Carts
            .Include(x => x.Items)
            .SingleAsync();

        var item = Assert.Single(updatedCart.Items);

        Assert.Equal(5, item.Quantity);
        Assert.Equal(15m, item.UnitPrice);
        Assert.Equal(75m, item.TotalPrice);
        Assert.Equal(75m, updatedCart.Subtotal);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenCartDoesNotExist()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        var act = () => handler.Handle(
            new UpdateCartItemQuantityCommand(Guid.NewGuid(), 2),
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenItemDoesNotExist()
    {
        // Arrange
        var cart = Cart.Create(
            _currentUserService.UserId,
            Guid.NewGuid());

        cart.AddItem(Guid.NewGuid(), "Pizza", 15m, 2);

        await _dbContext.Carts.AddAsync(cart);
        await _dbContext.SaveChangesAsync();

        var handler = CreateHandler();

        // Act
        var act = () => handler.Handle(
            new UpdateCartItemQuantityCommand(Guid.NewGuid(), 3),
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    private UpdateCartItemQuantityCommandHandler CreateHandler()
    {
        return new UpdateCartItemQuantityCommandHandler(
            _dbContext,
            _currentUserService);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public Guid UserId { get; } = Guid.NewGuid();
        public Task<string> GetPhoneNumberAsync(
    CancellationToken cancellationToken)
        {
            return Task.FromResult("+353851234567");
        }
    }
}
