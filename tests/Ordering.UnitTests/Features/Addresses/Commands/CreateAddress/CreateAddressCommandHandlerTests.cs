
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Addresses.Commands.CreateAddress;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.UnitTests.Features.Addresses.Commands.CreateAddress;

public sealed class CreateAddressCommandHandlerTests
{
    private static readonly Guid CustomerId =
        Guid.NewGuid();

    private static readonly Guid AnotherCustomerId =
        Guid.NewGuid();

    [Fact]
    public async Task Handle_ShouldCreateAddress_WhenValidRequestIsProvided()
    {
        await using var database = await TestDatabase.CreateAsync();

        var handler = CreateHandler(database.DbContext);

        var command = CreateCommand();

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        var address = await database.DbContext.CustomerAddresses
            .SingleAsync();

        Assert.Equal(address.Id, result);
        Assert.Equal(CustomerId, address.CustomerId);
        Assert.Equal("Work", address.Title);
        Assert.Equal("Leinster", address.Province);
        Assert.Equal("Dublin", address.City);
        Assert.Equal("Main Street 20", address.StreetAddress);
        Assert.Equal("D02XY34", address.PostalCode);
        Assert.True(address.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldSetFirstAddressAsDefault_WhenCustomerHasNoAddresses()
    {
        await using var database = await TestDatabase.CreateAsync();

        var handler = CreateHandler(database.DbContext);

        await handler.Handle(
            CreateCommand(isDefault: false),
            CancellationToken.None);

        var address = await database.DbContext.CustomerAddresses
            .SingleAsync();

        Assert.True(address.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldNotSetNewAddressAsDefault_WhenCustomerAlreadyHasDefaultAddress()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            true);

        await database.DbContext.CustomerAddresses.AddAsync(
            existingAddress);

        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        await handler.Handle(
            CreateCommand(),
            CancellationToken.None);

        var addresses = await database.DbContext.CustomerAddresses
            .OrderBy(address => address.Title)
            .ToListAsync();

        Assert.Equal(2, addresses.Count);
        Assert.Single(addresses.Where(address => address.IsDefault));
        Assert.True(addresses.Single(address => address.Title == "Home").IsDefault);
        Assert.False(addresses.Single(address => address.Title == "Work").IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldReplaceDefaultAddress_WhenNewAddressIsExplicitlySetAsDefault()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            true);

        await database.DbContext.CustomerAddresses.AddAsync(
            existingAddress);

        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        await handler.Handle(
            CreateCommand(isDefault: true),
            CancellationToken.None);

        var addresses = await database.DbContext.CustomerAddresses
            .ToListAsync();

        Assert.Equal(2, addresses.Count);
        Assert.Single(addresses.Where(address => address.IsDefault));

        Assert.False(
            addresses.Single(address => address.Title == "Home").IsDefault);

        Assert.True(
            addresses.Single(address => address.Title == "Work").IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldNotChangeOtherCustomerDefaultAddress()
    {
        await using var database = await TestDatabase.CreateAsync();

        var otherCustomerAddress = CustomerAddress.Create(
            AnotherCustomerId,
            "Other Home",
            "Munster",
            "Cork",
            "Other Street",
            null,
            true);

        await database.DbContext.CustomerAddresses.AddAsync(
            otherCustomerAddress);

        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        await handler.Handle(
            CreateCommand(),
            CancellationToken.None);

        var savedOtherAddress = await database.DbContext.CustomerAddresses
            .SingleAsync(address => address.CustomerId == AnotherCustomerId);

        Assert.True(savedOtherAddress.IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldAllowMultipleNonDefaultAddresses()
    {
        await using var database = await TestDatabase.CreateAsync();

        var firstAddress = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            null,
            true);

        await database.DbContext.CustomerAddresses.AddAsync(firstAddress);
        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        await handler.Handle(
            CreateCommand(title: "Work"),
            CancellationToken.None);

        await handler.Handle(
            CreateCommand(title: "Office"),
            CancellationToken.None);

        var addresses = await database.DbContext.CustomerAddresses
            .ToListAsync();

        Assert.Equal(3, addresses.Count);
        Assert.Single(addresses.Where(address => address.IsDefault));
    }

    [Fact]
    public async Task Handle_ShouldReturnCreatedAddressId()
    {
        await using var database = await TestDatabase.CreateAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            CreateCommand(),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, result);

        Assert.True(
            await database.DbContext.CustomerAddresses
                .AnyAsync(address => address.Id == result));
    }

    [Fact]
    public async Task Handle_ShouldCreateAddressWithoutPostalCode()
    {
        await using var database = await TestDatabase.CreateAsync();

        var handler = CreateHandler(database.DbContext);

        var command = new CreateAddressCommand(
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10");

        await handler.Handle(command, CancellationToken.None);

        var address = await database.DbContext.CustomerAddresses
            .SingleAsync();

        Assert.Null(address.PostalCode);
        Assert.True(address.IsDefault);
    }

    private static CreateAddressCommand CreateCommand(
        string title = "Work",
        bool isDefault = false)
    {
        return new CreateAddressCommand(
            title,
            "Leinster",
            "Dublin",
            "Main Street 20",
            "D02XY34",
            isDefault);
    }

    private static CreateAddressCommandHandler CreateHandler(
        OrderingDbContext dbContext)
    {
        return new CreateAddressCommandHandler(
            dbContext,
            new FakeCurrentUserService());
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public Guid UserId => CustomerId;

        public Task<string> GetPhoneNumberAsync(
            CancellationToken cancellationToken)
        {
            return Task.FromResult("+353851234567");
        }
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

        public OrderingDbContext DbContext { get; }

        private TestDatabase(
            Microsoft.Data.Sqlite.SqliteConnection connection,
            OrderingDbContext dbContext)
        {
            _connection = connection;
            DbContext = dbContext;
        }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection =
                new Microsoft.Data.Sqlite.SqliteConnection(
                    "Data Source=:memory:");

            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<OrderingDbContext>()
                .UseSqlite(connection)
                .Options;

            var dbContext = new OrderingDbContext(options);

            await dbContext.Database.EnsureCreatedAsync();

            return new TestDatabase(connection, dbContext);
        }

        public async ValueTask DisposeAsync()
        {
            await DbContext.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
