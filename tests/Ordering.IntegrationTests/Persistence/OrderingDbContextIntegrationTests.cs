
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Domain.Entities;
using Ordering.Domain.Enums;
using Ordering.Domain.ValueObjects;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;

namespace Ordering.IntegrationTests.Persistence;

public sealed class OrderingDbContextIntegrationTests
{
    [Fact]
    public async Task Database_ShouldConnectAndCreateExpectedTables()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var client = factory.CreateClient();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var abstraction = scope.ServiceProvider
            .GetRequiredService<IOrderingDbContext>();

        Assert.Same(context, abstraction);

        Assert.Equal(
            "Microsoft.EntityFrameworkCore.Sqlite",
            context.Database.ProviderName);

        var created = await context.Database.EnsureCreatedAsync();

        Assert.True(created);

        Assert.True(await context.Database.CanConnectAsync());

        var entityTypes = context.Model.GetEntityTypes()
            .Select(entity => entity.ClrType)
            .ToList();

        Assert.Contains(typeof(Cart), entityTypes);
        Assert.Contains(typeof(Order), entityTypes);
        Assert.Contains(typeof(OrderItem), entityTypes);
        Assert.Contains(typeof(OrderStatusHistory), entityTypes);
        Assert.Contains(typeof(CancellationRequest), entityTypes);
    }

    [Fact]
    public async Task Database_ShouldCreateExpectedTables()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var connection = context.Database.GetDbConnection();

        await using var command = connection.CreateCommand();

        command.CommandText = """
        SELECT name
        FROM sqlite_master
        WHERE type = 'table'
        """;

        var tables = new List<string>();

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        Assert.Contains("Orders", tables);
        Assert.Contains("OrderItems", tables);
        Assert.Contains("OrderStatusHistories", tables);
        Assert.Contains("CancellationRequests", tables);
        Assert.Contains("Carts", tables);
    }

    [Fact]
    public async Task OrderChildren_ShouldHaveForeignKeysToOrders()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var childTables = new[]
        {
        "OrderItems",
        "OrderStatusHistories",
        "CancellationRequests"
    };

        foreach (var table in childTables)
        {
            await using var command = context.Database.GetDbConnection()
                .CreateCommand();

            command.CommandText = $"PRAGMA foreign_key_list('{table}')";

            await using var reader = await command.ExecuteReaderAsync();

            var hasOrderForeignKey = false;

            while (await reader.ReadAsync())
            {
                if (reader.GetString(2) == "Orders"
                    && reader.GetString(3) == "OrderId"
                    && reader.GetString(4) == "Id")
                {
                    hasOrderForeignKey = true;
                }
            }

            Assert.True(
                hasOrderForeignKey,
                $"Table {table} must have a foreign key to Orders.");
        }
    }

    [Fact]
    public async Task Cart_ShouldPersistAndRetrieveWithItems()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var customerId = Guid.CreateVersion7();
        var restaurantId = Guid.CreateVersion7();
        var menuItemId = Guid.CreateVersion7();

        var cart = Cart.Create(customerId, restaurantId);

        cart.AddItem(
            menuItemId,
            "Pizza",
            20m,
            2);

        context.Carts.Add(cart);

        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var savedCart = await context.Carts
            .Include(cart => cart.Items)
            .SingleAsync(cart => cart.CustomerId == customerId);

        Assert.Equal(customerId, savedCart.CustomerId);
        Assert.Equal(restaurantId, savedCart.RestaurantId);
        Assert.Single(savedCart.Items);

        var item = savedCart.Items.Single();

        Assert.Equal(menuItemId, item.MenuItemId);
        Assert.Equal("Pizza", item.MenuItemName);
        Assert.Equal(20m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(40m, item.TotalPrice);
        Assert.Equal(40m, savedCart.Subtotal);
    }

    [Fact]
    public async Task Order_ShouldPersistAndRetrieveWithItemsAndDeliveryAddress()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var customerId = Guid.CreateVersion7();
        var restaurantId = Guid.CreateVersion7();
        var menuItemId = Guid.CreateVersion7();

        var deliveryAddress = DeliveryAddressSnapshot.Create(
            "Test Province",
            "Test City",
            "Test Street",
            "12345",
            "987654321",
            "Leave at the door");

        var order = Order.Create(
            customerId,
            restaurantId,
            "Test Restaurant",
            "123456789",
            "987654321",
            deliveryAddress,
            DeliveryScheduleType.ASAP,
            DateTime.UtcNow.AddMinutes(10),
            DateTime.UtcNow.AddMinutes(60),
            [
                (menuItemId, "Pizza", 20m, 2)
            ],
            5m,
            3m,
            "SAVE5",
            TimeSpan.FromHours(1),
            Guid.CreateVersion7().ToString());

        context.Orders.Add(order);

        await context.SaveChangesAsync();

        var orderId = order.Id;

        context.ChangeTracker.Clear();

        var savedOrder = await context.Orders
            .Include(order => order.Items)
            .SingleAsync(order => order.Id == orderId);

        Assert.Equal(customerId, savedOrder.CustomerId);
        Assert.Equal(restaurantId, savedOrder.RestaurantId);

        Assert.Equal("Test Restaurant", savedOrder.RestaurantName);
        Assert.Equal("123456789", savedOrder.RestaurantPhone);
        Assert.Equal("987654321", savedOrder.CustomerPhone);

        Assert.Equal("Test Province", savedOrder.DeliveryAddress.Province);
        Assert.Equal("Test City", savedOrder.DeliveryAddress.City);
        Assert.Equal("Test Street", savedOrder.DeliveryAddress.StreetAddress);
        Assert.Equal("12345", savedOrder.DeliveryAddress.PostalCode);
        Assert.Equal("987654321", savedOrder.DeliveryAddress.RecipientPhoneNumber);
        Assert.Equal("Leave at the door", savedOrder.DeliveryAddress.DeliveryInstructions);

        Assert.Single(savedOrder.Items);

        var item = savedOrder.Items.Single();

        Assert.Equal(menuItemId, item.MenuItemId);
        Assert.Equal("Pizza", item.MenuItemName);
        Assert.Equal(20m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(40m, item.TotalPrice);
    }

    [Fact]
    public async Task Cart_Clear_ShouldPersistEmptyCartAndPreserveCartIdentity()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var cart = Cart.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        cart.AddItem(
            Guid.CreateVersion7(),
            "Pizza",
            20m,
            2);

        context.Carts.Add(cart);

        await context.SaveChangesAsync();

        var cartId = cart.Id;

        cart.Clear();

        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var savedCart = await context.Carts
            .Include(cart => cart.Items)
            .SingleAsync(cart => cart.Id == cartId);

        Assert.Equal(cartId, savedCart.Id);
        Assert.Empty(savedCart.Items);
        Assert.Equal(0m, savedCart.Subtotal);
        Assert.Equal(0, savedCart.TotalItems);
    }

    [Fact]
    public async Task Orders_ShouldAllowSameIdempotencyKeyForDifferentCustomers()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var idempotencyKey = Guid.CreateVersion7().ToString();

        var firstOrder = CreateTestOrder(
            Guid.CreateVersion7(),
            idempotencyKey);

        var secondOrder = CreateTestOrder(
            Guid.CreateVersion7(),
            idempotencyKey);

        context.Orders.AddRange(firstOrder, secondOrder);

        await context.SaveChangesAsync();

        Assert.Equal(2, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task Orders_ShouldRejectDuplicateIdempotencyKeyForSameCustomer()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var customerId = Guid.CreateVersion7();
        var idempotencyKey = Guid.CreateVersion7().ToString();

        var firstOrder = CreateTestOrder(
            customerId,
            idempotencyKey);

        var secondOrder = CreateTestOrder(
            customerId,
            idempotencyKey);

        context.Orders.AddRange(firstOrder, secondOrder);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Carts_ShouldRejectMultipleCartsForSameCustomer()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var customerId = Guid.CreateVersion7();

        var firstCart = Cart.Create(
            customerId,
            Guid.CreateVersion7());

        var secondCart = Cart.Create(
            customerId,
            Guid.CreateVersion7());

        context.Carts.AddRange(firstCart, secondCart);

        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CartItems_ShouldRejectDuplicateMenuItemInSameCart()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var menuItemId = Guid.CreateVersion7();

        var cart = Cart.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        cart.AddItem(menuItemId, "Pizza", 20m, 1);

        context.Carts.Add(cart);

        await context.SaveChangesAsync();

        await using var command = context.Database
            .GetDbConnection()
            .CreateCommand();

        command.CommandText = """
        INSERT INTO CartItems
            (Id, MenuItemId, MenuItemName, UnitPrice, Quantity, CartId)
        VALUES
            (@id, @menuItemId, @name, @price, @quantity, @cartId)
        """;

        var parameters = new[]
        {
            ("@id", (object)Guid.CreateVersion7().ToString()),
            ("@menuItemId", menuItemId.ToString()),
            ("@name", "Pizza Duplicate"),
            ("@price", 20m),
            ("@quantity", 1),
            ("@cartId", cart.Id.ToString())
        };

        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        var exception = await Assert.ThrowsAsync<SqliteException>(
            () => command.ExecuteNonQueryAsync());

        Assert.Equal(19, exception.SqliteErrorCode);
    }

    [Fact]
    public async Task Cart_Delete_ShouldCascadeDeleteItsItems()
    {
        await using var factory = new CustomWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await context.Database.EnsureCreatedAsync();

        var cart = Cart.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        cart.AddItem(
            Guid.CreateVersion7(),
            "Pizza",
            20m,
            2);

        cart.AddItem(
            Guid.CreateVersion7(),
            "Burger",
            15m,
            1);

        context.Carts.Add(cart);

        await context.SaveChangesAsync();

        var cartId = cart.Id;

        Assert.Equal(2, await context.Set<CartItem>().CountAsync());

        context.Carts.Remove(cart);

        await context.SaveChangesAsync();

        Assert.False(await context.Carts.AnyAsync(x => x.Id == cartId));
        Assert.Equal(0, await context.Set<CartItem>().CountAsync());
    }

    private static Order CreateTestOrder(
    Guid customerId,
    string idempotencyKey)
    {
        var deliveryAddress = DeliveryAddressSnapshot.Create(
            "Test Province",
            "Test City",
            "Test Street",
            "12345",
            "987654321");

        return Order.Create(
            customerId,
            Guid.CreateVersion7(),
            "Test Restaurant",
            "123456789",
            "987654321",
            deliveryAddress,
            DeliveryScheduleType.ASAP,
            DateTime.UtcNow.AddMinutes(10),
            DateTime.UtcNow.AddMinutes(60),
            [
                (Guid.CreateVersion7(), "Pizza", 20m, 1)
            ],
            0m,
            3m,
            null,
            TimeSpan.FromHours(1),
            idempotencyKey);
    }
}
