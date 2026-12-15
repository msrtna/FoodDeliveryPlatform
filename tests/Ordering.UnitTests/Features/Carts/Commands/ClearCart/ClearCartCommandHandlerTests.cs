
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Application.Features.Carts.Commands.ClearCart;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Xunit;

namespace Ordering.UnitTests.Features.Carts.Commands.ClearCart;

public sealed class ClearCartCommandHandlerTests
{
    private static readonly Guid CustomerId =
        Guid.NewGuid();

    private static readonly Guid RestaurantId =
        Guid.NewGuid();

    [Fact]
    public async Task Handle_ShouldClearAllItems_WhenCartExists()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<TestOrderingDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new TestOrderingDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var cart = Cart.Create(CustomerId, RestaurantId);

        cart.AddItem(Guid.NewGuid(), "Pizza", 15.50m, 2);
        cart.AddItem(Guid.NewGuid(), "Burger", 12m, 1);

        dbContext.Carts.Add(cart);
        await dbContext.SaveChangesAsync();

        var handler = CreateHandler(dbContext);

        await handler.Handle(
            new ClearCartCommand(),
            CancellationToken.None);

        dbContext.ChangeTracker.Clear();

        var updatedCart = await dbContext.Carts
            .Include(x => x.Items)
            .FirstAsync();

        Assert.Empty(updatedCart.Items);
        Assert.Equal(0m, updatedCart.Subtotal);
        Assert.Equal(0, updatedCart.TotalItems);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenCartDoesNotExist()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<TestOrderingDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new TestOrderingDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var handler = CreateHandler(dbContext);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(
                new ClearCartCommand(),
                CancellationToken.None));

        Assert.Equal("Cart was not found.", exception.Message);
    }

    private static ClearCartCommandHandler CreateHandler(
        IOrderingDbContext dbContext)
    {
        return new ClearCartCommandHandler(
            dbContext,
            new FakeCurrentUserService(CustomerId));
    }

    private sealed class FakeCurrentUserService(Guid userId)
        : ICurrentUserService
    {
        public Guid UserId => userId;
        public Task<string> GetPhoneNumberAsync(
        CancellationToken cancellationToken)
            {
                return Task.FromResult("+353851234567");
            }
    }

    private sealed class TestOrderingDbContext(
        DbContextOptions<TestOrderingDbContext> options)
        : DbContext(options), IOrderingDbContext
    {
        public Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>
    BeginTransactionAsync(
        CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException(
                "Transactions are not supported by this test context.");
        }
        public DbSet<Cart> Carts => Set<Cart>();

        public DbSet<Order> Orders => Set<Order>();

        public DbSet<CustomerAddress> CustomerAddresses =>
            Set<CustomerAddress>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Ignore<Order>();

            base.OnModelCreating(modelBuilder);
        }
    }
}
