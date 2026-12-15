
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Addresses.Commands.UpdateAddress;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.UnitTests.Features.Addresses.Commands.UpdateAddress;

public sealed class UpdateAddressCommandHandlerTests : IAsyncLifetime
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid OtherCustomerId = Guid.NewGuid();

    private SqliteConnection _connection = null!;
    private OrderingDbContext _context = null!;
    private UpdateAddressCommandHandler _handler = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OrderingDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new OrderingDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        _handler = new UpdateAddressCommandHandler(
            _context,
            new FakeCurrentUserService());
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Handle_ShouldUpdateAddressDetails_WhenAddressBelongsToCurrentCustomer()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Old Street 10",
            "D01AB12",
            true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var command = new UpdateAddressCommand(
            address.Id,
            "New Home",
            "Munster",
            "Cork",
            "New Street 20",
            "T12AB12");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == address.Id);

        Assert.Equal("New Home", updatedAddress.Title);
        Assert.Equal("Munster", updatedAddress.Province);
        Assert.Equal("Cork", updatedAddress.City);
        Assert.Equal("New Street 20", updatedAddress.StreetAddress);
        Assert.Equal("T12AB12", updatedAddress.PostalCode);
        Assert.True(updatedAddress.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenAddressDoesNotExist()
    {
        // Arrange
        var command = new UpdateAddressCommand(
            Guid.NewGuid(),
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10");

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
            "Other Street 10");

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var command = new UpdateAddressCommand(
            address.Id,
            "Modified Home",
            "Leinster",
            "Dublin",
            "Modified Street 20");

        // Act
        var act = () => _handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);

        var unchangedAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == address.Id);

        Assert.Equal("Other Home", unchangedAddress.Title);
        Assert.Equal("Other Street 10", unchangedAddress.StreetAddress);
    }

    [Fact]
    public async Task Handle_ShouldPreserveDefaultStatus_WhenAddressIsUpdated()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            isDefault: true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var command = new UpdateAddressCommand(
            address.Id,
            "Updated Home",
            "Leinster",
            "Dublin",
            "Updated Street 20");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == address.Id);

        Assert.True(updatedAddress.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldAllowClearingPostalCode_WhenUpdatedWithNull()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12");

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var command = new UpdateAddressCommand(
            address.Id,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == address.Id);

        Assert.Null(updatedAddress.PostalCode);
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
