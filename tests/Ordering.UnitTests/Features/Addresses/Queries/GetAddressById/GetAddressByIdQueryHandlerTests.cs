
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Addresses.Queries.GetAddressById;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.UnitTests.Features.Addresses.Queries.GetAddressById;

public sealed class GetAddressByIdQueryHandlerTests : IAsyncLifetime
{
    private static readonly Guid CustomerId =
        Guid.NewGuid();

    private static readonly Guid OtherCustomerId =
        Guid.NewGuid();

    private SqliteConnection _connection = null!;
    private OrderingDbContext _context = null!;
    private GetAddressByIdQueryHandler _handler = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OrderingDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new OrderingDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        _handler = new GetAddressByIdQueryHandler(
            _context,
            new FakeCurrentUserService());
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Handle_ShouldReturnAddress_WhenAddressBelongsToCurrentCustomer()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Dublin",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var query = new GetAddressByIdQuery(address.Id);

        // Act
        var result = await _handler.Handle(
            query,
            CancellationToken.None);

        // Assert
        Assert.Equal(address.Id, result.Id);
        Assert.Equal("Home", result.Title);
        Assert.Equal("Dublin", result.Province);
        Assert.Equal("Dublin", result.City);
        Assert.Equal("Main Street 10", result.StreetAddress);
        Assert.Equal("D01AB12", result.PostalCode);
        Assert.True(result.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenAddressDoesNotExist()
    {
        // Arrange
        var query = new GetAddressByIdQuery(Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(
            query,
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenAddressBelongsToAnotherCustomer()
    {
        // Arrange
        var address = CustomerAddress.Create(
            OtherCustomerId,
            "Other Home",
            "Cork",
            "Cork",
            "Other Street 20");

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var query = new GetAddressByIdQuery(address.Id);

        // Act
        var act = () => _handler.Handle(
            query,
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task Handle_ShouldNotTrackAddress_WhenAddressIsRetrieved()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Dublin",
            "Dublin",
            "Main Street 10");

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        _context.ChangeTracker.Clear();

        var query = new GetAddressByIdQuery(address.Id);

        // Act
        await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.Empty(_context.ChangeTracker
            .Entries<CustomerAddress>());
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public Guid UserId => CustomerId;

        public Task<string?> GetPhoneNumberAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<string?>("+353851234567");
        }
    }
}
