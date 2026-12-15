
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Addresses.Commands.SetDefaultAddress;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.UnitTests.Features.Addresses.Commands.SetDefaultAddress;

public sealed class SetDefaultAddressCommandHandlerTests : IAsyncLifetime
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid OtherCustomerId = Guid.NewGuid();

    private SqliteConnection _connection = null!;
    private OrderingDbContext _context = null!;
    private SetDefaultAddressCommandHandler _handler = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<OrderingDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new OrderingDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        _handler = new SetDefaultAddressCommandHandler(
            _context,
            new FakeCurrentUserService());
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Handle_ShouldSetAddressAsDefault_WhenAddressBelongsToCurrentCustomer()
    {
        // Arrange
        var homeAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10",
            isDefault: true);

        var workAddress = CustomerAddress.Create(
            CustomerId,
            "Work",
            "Leinster",
            "Dublin",
            "Work Street 20");

        await _context.CustomerAddresses.AddRangeAsync(
            homeAddress,
            workAddress);

        await _context.SaveChangesAsync();

        // Act
        await _handler.Handle(
            new SetDefaultAddressCommand(workAddress.Id),
            CancellationToken.None);

        // Assert
        var addresses = await _context.CustomerAddresses
            .Where(x => x.CustomerId == CustomerId)
            .ToListAsync();

        var defaultAddress = Assert.Single(
            addresses.Where(x => x.IsDefault));

        Assert.Equal(workAddress.Id, defaultAddress.Id);

        var previousDefault = Assert.Single(
            addresses.Where(x => x.Id == homeAddress.Id));

        Assert.False(previousDefault.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldThrowNotFoundException_WhenAddressDoesNotExist()
    {
        // Arrange
        var command = new SetDefaultAddressCommand(Guid.NewGuid());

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
            isDefault: true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        // Act
        var act = () => _handler.Handle(
            new SetDefaultAddressCommand(address.Id),
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);

        var unchangedAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == address.Id);

        Assert.True(unchangedAddress.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldKeepAddressAsDefault_WhenItIsAlreadyDefault()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10",
            isDefault: true);

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        var originalUpdatedAtUtc = address.UpdatedAtUtc;

        // Act
        await _handler.Handle(
            new SetDefaultAddressCommand(address.Id),
            CancellationToken.None);

        // Assert
        Assert.True(address.IsDefault);
        Assert.Equal(originalUpdatedAtUtc, address.UpdatedAtUtc);
    }

    [Fact]
    public async Task Handle_ShouldNotChangeOtherCustomersDefaultAddress()
    {
        // Arrange
        var ownAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10");

        var otherAddress = CustomerAddress.Create(
            OtherCustomerId,
            "Other Home",
            "Munster",
            "Cork",
            "Other Street 10",
            isDefault: true);

        await _context.CustomerAddresses.AddRangeAsync(
            ownAddress,
            otherAddress);

        await _context.SaveChangesAsync();

        // Act
        await _handler.Handle(
            new SetDefaultAddressCommand(ownAddress.Id),
            CancellationToken.None);

        // Assert
        var unchangedAddress = await _context.CustomerAddresses
            .SingleAsync(x => x.Id == otherAddress.Id);

        Assert.True(unchangedAddress.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldAllowSettingDefault_WhenCustomerHasNoCurrentDefault()
    {
        // Arrange
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10");

        await _context.CustomerAddresses.AddAsync(address);
        await _context.SaveChangesAsync();

        // Act
        await _handler.Handle(
            new SetDefaultAddressCommand(address.Id),
            CancellationToken.None);

        // Assert
        Assert.True(address.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldRollbackChanges_WhenSettingNewDefaultFails()
    {
        // Arrange
        var homeAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Home Street 10",
            isDefault: true);

        var workAddress = CustomerAddress.Create(
            CustomerId,
            "Work",
            "Leinster",
            "Dublin",
            "Work Street 20");

        await _context.CustomerAddresses.AddRangeAsync(
            homeAddress,
            workAddress);

        await _context.SaveChangesAsync();

        await _context.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER FailWhenSettingNewDefault
            BEFORE UPDATE OF IsDefault ON CustomerAddresses
            WHEN NEW.IsDefault = 1 AND OLD.IsDefault = 0
            BEGIN
                SELECT RAISE(ABORT, 'Simulated failure when setting default.');
            END;
            """);

        // Act
        var act = () => _handler.Handle(
            new SetDefaultAddressCommand(workAddress.Id),
            CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(act);

        var persistedHomeAddress = await _context.CustomerAddresses
            .AsNoTracking()
            .SingleAsync(x => x.Id == homeAddress.Id);

        var persistedWorkAddress = await _context.CustomerAddresses
            .AsNoTracking()
            .SingleAsync(x => x.Id == workAddress.Id);

        Assert.True(persistedHomeAddress.IsDefault);
        Assert.False(persistedWorkAddress.IsDefault);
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
