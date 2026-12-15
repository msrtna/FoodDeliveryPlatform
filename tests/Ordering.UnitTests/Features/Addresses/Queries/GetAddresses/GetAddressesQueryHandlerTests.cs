
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Features.Addresses.Queries.GetAddresses;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.UnitTests.Features.Addresses.Queries.GetAddresses;

public sealed class GetAddressesQueryHandlerTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid AnotherCustomerId = Guid.NewGuid();

    [Fact]
    public async Task Handle_ShouldReturnAllCustomerAddresses()
    {
        await using var database = await TestDatabase.CreateAsync();

        await SeedAddressesAsync(database.DbContext);

        var expectedIds = await database.DbContext.CustomerAddresses
            .Where(address => address.CustomerId == CustomerId)
            .Select(address => address.Id)
            .ToListAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        Assert.Equal(3, result.Count);

        Assert.Equal(
            expectedIds.OrderBy(id => id),
            result.Select(address => address.Id).OrderBy(id => id));
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyList_WhenCustomerHasNoAddresses()
    {
        await using var database = await TestDatabase.CreateAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_ShouldNotReturnOtherCustomersAddresses()
    {
        await using var database = await TestDatabase.CreateAsync();

        var ownAddress = CreateAddress(
            CustomerId,
            "Home",
            true);

        var otherAddress = CreateAddress(
            AnotherCustomerId,
            "Other Home",
            true);

        database.DbContext.CustomerAddresses.AddRange(
            ownAddress,
            otherAddress);

        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        var address = Assert.Single(result);

        Assert.Equal(ownAddress.Id, address.Id);
        Assert.Equal("Home", address.Title);
    }

    [Fact]
    public async Task Handle_ShouldReturnDefaultAddressFirst()
    {
        await using var database = await TestDatabase.CreateAsync();

        var nonDefaultAddress = CreateAddress(
            CustomerId,
            "Work",
            false);

        var defaultAddress = CreateAddress(
            CustomerId,
            "Home",
            true);

        database.DbContext.CustomerAddresses.AddRange(
            nonDefaultAddress,
            defaultAddress);

        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal(defaultAddress.Id, result[0].Id);
        Assert.True(result[0].IsDefault);
    }

    [Fact]
    public async Task Handle_ShouldOrderNonDefaultAddressesByCreatedAtDescending()
    {
        await using var database = await TestDatabase.CreateAsync();

        var olderAddress = CreateAddress(
            CustomerId,
            "Older",
            false);

        var newerAddress = CreateAddress(
            CustomerId,
            "Newer",
            false);

        database.DbContext.CustomerAddresses.AddRange(
            olderAddress,
            newerAddress);

        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal(newerAddress.Id, result[0].Id);
        Assert.Equal(olderAddress.Id, result[1].Id);
    }

    [Fact]
    public async Task Handle_ShouldReturnAddressDetailsCorrectly()
    {
        await using var database = await TestDatabase.CreateAsync();

        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            true);

        database.DbContext.CustomerAddresses.Add(address);
        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        var dto = Assert.Single(result);

        Assert.Equal(address.Id, dto.Id);
        Assert.Equal("Home", dto.Title);
        Assert.Equal("Leinster", dto.Province);
        Assert.Equal("Dublin", dto.City);
        Assert.Equal("Main Street 10", dto.StreetAddress);
        Assert.Equal("D01AB12", dto.PostalCode);
        Assert.True(dto.IsDefault);
        Assert.Equal(address.CreatedAtUtc, dto.CreatedAtUtc);
        Assert.Equal(address.UpdatedAtUtc, dto.UpdatedAtUtc);
    }

    [Fact]
    public async Task Handle_ShouldReturnNullPostalCode_WhenAddressHasNoPostalCode()
    {
        await using var database = await TestDatabase.CreateAsync();

        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            null,
            true);

        database.DbContext.CustomerAddresses.Add(address);
        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(database.DbContext);

        var result = await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        var dto = Assert.Single(result);

        Assert.Null(dto.PostalCode);
    }

    [Fact]
    public async Task Handle_ShouldReturnAddressesWithoutModifyingTrackedEntities()
    {
        await using var database = await TestDatabase.CreateAsync();

        var address = CreateAddress(
            CustomerId,
            "Home",
            true);

        database.DbContext.CustomerAddresses.Add(address);
        await database.DbContext.SaveChangesAsync();

        database.DbContext.ChangeTracker.Clear();

        var handler = CreateHandler(database.DbContext);

        await handler.Handle(
            new GetAddressesQuery(),
            CancellationToken.None);

        Assert.Empty(
            database.DbContext.ChangeTracker
                .Entries<CustomerAddress>());
    }

    private static async Task SeedAddressesAsync(
        OrderingDbContext dbContext)
    {
        var addresses = new[]
        {
            CreateAddress(CustomerId, "Home", true),
            CreateAddress(CustomerId, "Work", false),
            CreateAddress(CustomerId, "Office", false),
            CreateAddress(AnotherCustomerId, "Other Home", true)
        };

        dbContext.CustomerAddresses.AddRange(addresses);

        await dbContext.SaveChangesAsync();
    }

    private static CustomerAddress CreateAddress(
        Guid customerId,
        string title,
        bool isDefault)
    {
        return CustomerAddress.Create(
            customerId,
            title,
            "Leinster",
            "Dublin",
            $"{title} Street 10",
            "D01AB12",
            isDefault);
    }

    private static GetAddressesQueryHandler CreateHandler(
        OrderingDbContext dbContext)
    {
        return new GetAddressesQueryHandler(
            dbContext,
            new FakeCurrentUserService());
    }

    private static async Task<Guid> GetCustomerIdAsync(
        OrderingDbContext dbContext,
        Guid addressId)
    {
        return await dbContext.CustomerAddresses
            .Where(address => address.Id == addressId)
            .Select(address => address.CustomerId)
            .SingleAsync();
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
