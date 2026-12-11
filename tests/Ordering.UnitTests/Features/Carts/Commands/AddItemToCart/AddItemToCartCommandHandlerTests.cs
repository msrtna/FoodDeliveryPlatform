
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.Application.Features.Carts.Commands.AddItemToCart;
using Ordering.Domain.Entities;
using Ordering.Domain.Exceptions;
using Ordering.Infrastructure.Persistence;

namespace Ordering.UnitTests.Features.Carts.Commands.AddItemToCart;

public sealed class AddItemToCartCommandHandlerTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid RestaurantId = Guid.NewGuid();
    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid MenuItemId = Guid.NewGuid();

    [Fact]
    public async Task Handle_ShouldCreateCart_WhenCustomerHasNoCart()
    {
        await using var database = await TestDatabase.CreateAsync();

        var restaurantService = new FakeRestaurantService();
        var handler = CreateHandler(database.DbContext, restaurantService);

        var command = new AddItemToCartCommand(
            RestaurantId, CategoryId, MenuItemId, 2);

        var result = await handler.Handle(command, CancellationToken.None);

        var cart = await database.DbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(cart.Id, result);
        Assert.Equal(CustomerId, cart.CustomerId);
        Assert.Equal(RestaurantId, cart.RestaurantId);
        Assert.Single(cart.Items);

        var item = cart.Items.Single();

        Assert.Equal(MenuItemId, item.MenuItemId);
        Assert.Equal("Pizza", item.MenuItemName);
        Assert.Equal(12.50m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);

        Assert.Equal(1, restaurantService.GetRestaurantCallCount);
        Assert.Equal(1, restaurantService.GetMenuItemCallCount);
    }

    [Fact]
    public async Task Handle_ShouldIncreaseQuantity_WhenItemAlreadyExistsInCart()
    {
        await using var database = await TestDatabase.CreateAsync();

        var cart = Cart.Create(CustomerId, RestaurantId);
        cart.AddItem(MenuItemId, "Pizza", 12.50m, 2);

        await database.DbContext.Carts.AddAsync(cart);
        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(
            database.DbContext,
            new FakeRestaurantService());

        var command = new AddItemToCartCommand(
            RestaurantId, CategoryId, MenuItemId, 3);

        await handler.Handle(command, CancellationToken.None);

        var savedCart = await database.DbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Single(savedCart.Items);
        Assert.Equal(5, savedCart.Items.Single().Quantity);
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenRestaurantDoesNotExist()
    {
        await using var database = await TestDatabase.CreateAsync();

        var restaurantService = new FakeRestaurantService
        {
            Restaurant = null
        };

        var handler = CreateHandler(database.DbContext, restaurantService);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(CreateCommand(), CancellationToken.None));

        Assert.Equal(0, restaurantService.GetMenuItemCallCount);
        Assert.Empty(await database.DbContext.Carts.ToListAsync());
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenRestaurantIsInactive()
    {
        await using var database = await TestDatabase.CreateAsync();

        var restaurantService = new FakeRestaurantService
        {
            Restaurant = new RestaurantDto(
                RestaurantId, "Test Restaurant", "123456789", false)
        };

        var handler = CreateHandler(database.DbContext, restaurantService);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(CreateCommand(), CancellationToken.None));

        Assert.Equal(0, restaurantService.GetMenuItemCallCount);
        Assert.Empty(await database.DbContext.Carts.ToListAsync());
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenMenuItemDoesNotExist()
    {
        await using var database = await TestDatabase.CreateAsync();

        var restaurantService = new FakeRestaurantService
        {
            MenuItem = null
        };

        var handler = CreateHandler(database.DbContext, restaurantService);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(CreateCommand(), CancellationToken.None));

        Assert.Empty(await database.DbContext.Carts.ToListAsync());
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenMenuItemIsUnavailable()
    {
        await using var database = await TestDatabase.CreateAsync();

        var restaurantService = new FakeRestaurantService
        {
            MenuItem = new RestaurantMenuItemDto(
                MenuItemId, CategoryId, "Pizza", 12.50m, false)
        };

        var handler = CreateHandler(database.DbContext, restaurantService);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(CreateCommand(), CancellationToken.None));

        Assert.Empty(await database.DbContext.Carts.ToListAsync());
    }

    [Fact]
    public async Task Handle_ShouldThrow_WhenCartBelongsToAnotherRestaurant()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingRestaurantId = Guid.NewGuid();
        var cart = Cart.Create(CustomerId, existingRestaurantId);
        cart.AddItem(Guid.NewGuid(), "Burger", 10m, 1);

        await database.DbContext.Carts.AddAsync(cart);
        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(
            database.DbContext,
            new FakeRestaurantService());

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(CreateCommand(), CancellationToken.None));

        var savedCart = await database.DbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(existingRestaurantId, savedCart.RestaurantId);
        Assert.Single(savedCart.Items);
        Assert.Equal("Burger", savedCart.Items.Single().MenuItemName);
    }

    [Fact]
    public async Task Handle_ShouldReplaceCart_WhenCustomerConfirmsReplacement()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingRestaurantId = Guid.NewGuid();
        var cart = Cart.Create(CustomerId, existingRestaurantId);
        cart.AddItem(Guid.NewGuid(), "Burger", 10m, 2);

        await database.DbContext.Carts.AddAsync(cart);
        await database.DbContext.SaveChangesAsync();

        var originalCartId = cart.Id;

        var handler = CreateHandler(
            database.DbContext,
            new FakeRestaurantService());

        var command = CreateCommand(confirmReplace: true);

        Guid result;

        try
        {
            result = await handler.Handle(
                command,
                CancellationToken.None);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            var details = database.DbContext.ChangeTracker.DebugView.LongView;

            var deletedItem = exception.Entries
                .Single(entry => entry.Entity is CartItem)
                .Entity as CartItem;

            var existsInDatabase = await database.DbContext
                .Set<CartItem>()
                .AsNoTracking()
                .AnyAsync(item => item.Id == deletedItem!.Id);

            var diagnostic = $"Old CartItem exists in database: {existsInDatabase}";

            Assert.Fail(
                $"{exception.Message}{Environment.NewLine}" +
                $"Tracked entities:{Environment.NewLine}{details}");

            return;
        }

        var savedCart = await database.DbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(originalCartId, result);
        Assert.Equal(originalCartId, savedCart.Id);
        Assert.Equal(RestaurantId, savedCart.RestaurantId);

        var item = Assert.Single(savedCart.Items);

        Assert.Equal(MenuItemId, item.MenuItemId);
        Assert.Equal("Pizza", item.MenuItemName);
        Assert.Equal(12.50m, item.UnitPrice);
        Assert.Equal(1, item.Quantity);
    }

    [Fact]
    public async Task Handle_ShouldPreserveExistingCart_WhenReplacementIsNotConfirmed()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingRestaurantId = Guid.NewGuid();
        var cart = Cart.Create(CustomerId, existingRestaurantId);
        cart.AddItem(Guid.NewGuid(), "Burger", 10m, 2);

        await database.DbContext.Carts.AddAsync(cart);
        await database.DbContext.SaveChangesAsync();

        var handler = CreateHandler(
            database.DbContext,
            new FakeRestaurantService());

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(
                CreateCommand(),
                CancellationToken.None));

        var savedCart = await database.DbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(existingRestaurantId, savedCart.RestaurantId);
        Assert.Single(savedCart.Items);
        Assert.Equal("Burger", savedCart.Items.Single().MenuItemName);
        Assert.Equal(2, savedCart.Items.Single().Quantity);
    }

    [Fact]
    public async Task Handle_ShouldPreserveExistingCart_WhenNewMenuItemIsUnavailable()
    {
        await using var database = await TestDatabase.CreateAsync();

        var existingRestaurantId = Guid.NewGuid();
        var cart = Cart.Create(CustomerId, existingRestaurantId);
        cart.AddItem(Guid.NewGuid(), "Burger", 10m, 2);

        await database.DbContext.Carts.AddAsync(cart);
        await database.DbContext.SaveChangesAsync();

        var restaurantService = new FakeRestaurantService
        {
            MenuItem = new RestaurantMenuItemDto(
                MenuItemId, CategoryId, "Pizza", 12.50m, false)
        };

        var handler = CreateHandler(
            database.DbContext,
            restaurantService);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(
                CreateCommand(confirmReplace: true),
                CancellationToken.None));

        var savedCart = await database.DbContext.Carts
            .Include(cart => cart.Items)
            .SingleAsync();

        Assert.Equal(existingRestaurantId, savedCart.RestaurantId);
        Assert.Single(savedCart.Items);
        Assert.Equal("Burger", savedCart.Items.Single().MenuItemName);
        Assert.Equal(2, savedCart.Items.Single().Quantity);
    }

    private static AddItemToCartCommand CreateCommand(
        bool confirmReplace = false)
    {
        return new AddItemToCartCommand(
            RestaurantId,
            CategoryId,
            MenuItemId,
            1,
            confirmReplace);
    }

    private static AddItemToCartCommandHandler CreateHandler(
        OrderingDbContext dbContext,
        FakeRestaurantService restaurantService)
    {
        return new AddItemToCartCommandHandler(
            dbContext,
            new FakeCurrentUserService(),
            restaurantService);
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

    private sealed class FakeRestaurantService : IRestaurantService
    {
        public RestaurantDto? Restaurant { get; set; } =
            new(RestaurantId, "Test Restaurant", "123456789", true);

        public RestaurantMenuItemDto? MenuItem { get; set; } =
            new(MenuItemId, CategoryId, "Pizza", 12.50m, true);

        public int GetRestaurantCallCount { get; private set; }

        public int GetMenuItemCallCount { get; private set; }

        public Task<RestaurantDto?> GetRestaurantAsync(
            Guid restaurantId,
            CancellationToken cancellationToken = default)
        {
            GetRestaurantCallCount++;
            return Task.FromResult(Restaurant);
        }

        public Task<RestaurantMenuItemDto?> GetMenuItemAsync(
            Guid restaurantId,
            Guid categoryId,
            Guid menuItemId,
            CancellationToken cancellationToken = default)
        {
            GetMenuItemCallCount++;
            return Task.FromResult(MenuItem);
        }
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        public OrderingDbContext DbContext { get; }

        private TestDatabase(
            SqliteConnection connection,
            OrderingDbContext dbContext)
        {
            _connection = connection;
            DbContext = dbContext;
        }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<OrderingDbContext>()
                .UseSqlite(connection)
                .EnableSensitiveDataLogging()
                .LogTo(Console.WriteLine)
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
