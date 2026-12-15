
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Addresses.Commands.DeleteAddress;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.UnitTests.Features.Addresses.Commands.DeleteAddress;

public sealed class DeleteAddressCommandHandlerTests : IAsyncLifetime
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid OtherCustomerId = Guid.NewGuid();

    private SqliteConnection _connection = null!;
    private OrderingDbContext _context = null!;
    private DeleteAddressCommandHandler _handler = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OrderingDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new OrderingDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        _handler = new DeleteAddressCommandHandler(
            _context,
            new FakeCurrentUserService());
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Handle_ShouldDeleteAddress_WhenAddressBelongsToCurrentCustomer()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var command = new DeleteAddressCommand(address.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var deletedAddress = await _context.CustomerAddresses
            .SingleOrDefaultAsync(x => x.Id == address.Id);

        Assert.Null(deletedAddress);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenAddressDoesNotExist()
    {
        // Arrange
        var command = new DeleteAddressCommand(Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(
            command,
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
            "Munster",
            "Cork",
            "Other Street 10",
            "T12AB12",
            true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var command = new DeleteAddressCommand(address.Id);

        // Act
        var act = () => _handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);

        var unchangedAddress = await _context.CustomerAddresses
            .SingleOrDefaultAsync(x => x.Id == address.Id);

        Assert.NotNull(unchangedAddress);
    }

    [Fact]
    public async Task Handle_ShouldNotChangeOtherAddresses_WhenDeletingDefaultAddress()
    {
        // Arrange
        var defaultAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10",
            isDefault: true);

        var otherAddress = CustomerAddress.Create(
            CustomerId,
            "Work",
            "Leinster",
            "Dublin",
            "Work Street 20",
            isDefault: false);

        await _context.CustomerAddresses.AddRangeAsync(
            defaultAddress,
            otherAddress);

        await _context.SaveChangesAsync();

        // Act
        await _handler.Handle(
            new DeleteAddressCommand(defaultAddress.Id),
            CancellationToken.None);

        // Assert
        var remainingAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == otherAddress.Id);

        Assert.False(remainingAddress.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldNotDeleteOtherCustomersAddresses()
    {
        // Arrange
        var ownAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10",
            isDefault: true);

        var otherAddress = CustomerAddress.Create(
            OtherCustomerId,
            "Other Home",
            "Munster",
            "Cork",
            "Other Street 20",
            isDefault: true);

        await _context.CustomerAddresses.AddRangeAsync(
            ownAddress,
            otherAddress);

        await _context.SaveChangesAsync();

        // Act
        await _handler.Handle(
            new DeleteAddressCommand(ownAddress.Id),
            CancellationToken.None);

        // Assert
        var remainingAddress = await _context.CustomerAddresses
            .SingleOrDefaultAsync(x => x.Id == otherAddress.Id);

        Assert.NotNull(remainingAddress);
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
