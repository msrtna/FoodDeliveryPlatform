
using Microsoft.EntityFrameworkCore;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;

namespace Ordering.UnitTests.Persistence;

public sealed class OrderingDbContextTests
{
    private static OrderingDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<OrderingDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\MSSQLLocalDB;Database=OrderingTests;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;

        return new OrderingDbContext(options);
    }

    [Fact]
    public void Model_ShouldContainExpectedEntities()
    {
        using var context = CreateContext();

        var entityTypes = context.Model.GetEntityTypes()
            .Select(entity => entity.ClrType)
            .ToList();

        Assert.Contains(typeof(Order), entityTypes);
        Assert.Contains(typeof(OrderItem), entityTypes);
        Assert.Contains(typeof(OrderStatusHistory), entityTypes);
        Assert.Contains(typeof(CancellationRequest), entityTypes);
    }


    [Fact]
    public void Order_ShouldHaveRequiredChildRelationships()
    {
        using var context = CreateContext();

        var childTypes = new[]
        {
        typeof(OrderItem),
        typeof(OrderStatusHistory),
        typeof(CancellationRequest)
    };

        foreach (var childType in childTypes)
        {
            var entityType = context.Model.FindEntityType(childType);

            Assert.NotNull(entityType);

            Assert.Contains(
                entityType.GetForeignKeys(),
                foreignKey =>
                    foreignKey.PrincipalEntityType.ClrType == typeof(Order)
                    && foreignKey.Properties.Any(
                        property => property.Name == nameof(OrderItem.OrderId)));
        }
    }


    [Fact]
    public void Order_ShouldHaveExpectedIndexes()
    {
        using var context = CreateContext();

        var orderType = context.Model.FindEntityType(typeof(Order));

        Assert.NotNull(orderType);

        Assert.Contains(orderType.GetIndexes(), index =>
            index.Properties.Any(property => property.Name == nameof(Order.CustomerId)));

        Assert.Contains(orderType.GetIndexes(), index =>
            index.Properties.Any(property => property.Name == nameof(Order.RestaurantId)));

        Assert.Contains(orderType.GetIndexes(), index =>
            index.Properties.Any(property => property.Name == nameof(Order.Status)));

        Assert.Contains(orderType.GetIndexes(), index =>
            index.Properties.Any(property => property.Name == nameof(Order.CreatedAtUtc)));

        Assert.Contains(orderType.GetIndexes(), index =>
            index.IsUnique
            && index.Properties.Count == 2
            && index.Properties.Any(property => property.Name == nameof(Order.CustomerId))
            && index.Properties.Any(property => property.Name == nameof(Order.IdempotencyKey)));
    }

    [Fact]
    public void Order_ShouldMapDeliveryAddressAsOwnedType()
    {
        using var context = CreateContext();

        var orderType = context.Model.FindEntityType(typeof(Order));

        Assert.NotNull(orderType);

        var navigation = orderType.FindNavigation(
            nameof(Order.DeliveryAddress));

        Assert.NotNull(navigation);
        Assert.True(navigation.TargetEntityType.IsOwned());
        Assert.True(navigation.ForeignKey.IsRequired);
    }

    [Fact]
    public void Order_ShouldIgnoreCalculatedProperties()
    {
        using var context = CreateContext();

        var orderType = context.Model.FindEntityType(typeof(Order));

        Assert.NotNull(orderType);

        Assert.Null(orderType.FindProperty(nameof(Order.Subtotal)));
        Assert.Null(orderType.FindProperty(nameof(Order.TotalAmount)));
    }

    [Fact]
    public void Order_ShouldConfigureMoneyPropertiesWithCorrectPrecision()
    {
        using var context = CreateContext();

        var orderType = context.Model.FindEntityType(typeof(Order));

        Assert.NotNull(orderType);

        var discountAmount = orderType.FindProperty(nameof(Order.DiscountAmount));
        var deliveryFee = orderType.FindProperty(nameof(Order.DeliveryFee));

        Assert.NotNull(discountAmount);
        Assert.NotNull(deliveryFee);

        Assert.Equal(18, discountAmount.GetPrecision());
        Assert.Equal(2, discountAmount.GetScale());

        Assert.Equal(18, deliveryFee.GetPrecision());
        Assert.Equal(2, deliveryFee.GetScale());
    }

    [Fact]
    public void OrderItem_ShouldConfigureUnitPriceWithCorrectPrecision()
    {
        using var context = CreateContext();

        var itemType = context.Model.FindEntityType(typeof(OrderItem));

        Assert.NotNull(itemType);

        var unitPrice = itemType.FindProperty(nameof(OrderItem.UnitPrice));

        Assert.NotNull(unitPrice);
        Assert.Equal(18, unitPrice.GetPrecision());
        Assert.Equal(2, unitPrice.GetScale());

        Assert.Null(itemType.FindProperty(nameof(OrderItem.TotalPrice)));
    }

    [Fact]
    public void Order_ShouldConfigureStringPropertiesWithExpectedMaxLengths()
    {
        using var context = CreateContext();

        var orderType = context.Model.FindEntityType(typeof(Order));

        Assert.NotNull(orderType);

        Assert.Equal(
            200,
            orderType.FindProperty(nameof(Order.RestaurantName))?.GetMaxLength());

        Assert.Equal(
            30,
            orderType.FindProperty(nameof(Order.RestaurantPhone))?.GetMaxLength());

        Assert.Equal(
            30,
            orderType.FindProperty(nameof(Order.CustomerPhone))?.GetMaxLength());

        Assert.Equal(
            50,
            orderType.FindProperty(nameof(Order.DiscountCode))?.GetMaxLength());

        Assert.Equal(
            200,
            orderType.FindProperty(nameof(Order.IdempotencyKey))?.GetMaxLength());
    }

    [Fact]
    public void OrderItem_ShouldConfigureMenuItemNameMaxLength()
    {
        using var context = CreateContext();

        var itemType = context.Model.FindEntityType(typeof(OrderItem));

        Assert.NotNull(itemType);

        Assert.Equal(
            200,
            itemType.FindProperty(nameof(OrderItem.MenuItemName))?.GetMaxLength());
    }

    [Fact]
    public void OrderStatusHistory_ShouldConfigureReasonMaxLength()
    {
        using var context = CreateContext();

        var historyType = context.Model.FindEntityType(typeof(OrderStatusHistory));

        Assert.NotNull(historyType);

        Assert.Equal(
            1000,
            historyType.FindProperty(nameof(OrderStatusHistory.Reason))?.GetMaxLength());
    }

    [Fact]
    public void CancellationRequest_ShouldConfigureReasonMaxLengths()
    {
        using var context = CreateContext();

        var requestType = context.Model.FindEntityType(typeof(CancellationRequest));

        Assert.NotNull(requestType);

        Assert.Equal(
            1000,
            requestType.FindProperty(nameof(CancellationRequest.Reason))?.GetMaxLength());

        Assert.Equal(
            1000,
            requestType.FindProperty(nameof(CancellationRequest.ReviewReason))?.GetMaxLength());
    }

    [Fact]
    public void DeliveryAddress_ShouldUseExpectedColumnNames()
    {
        using var context = CreateContext();

        var orderType = context.Model.FindEntityType(typeof(Order));

        Assert.NotNull(orderType);

        var navigation = orderType.FindNavigation(
            nameof(Order.DeliveryAddress));

        Assert.NotNull(navigation);

        var addressType = navigation.TargetEntityType;

        Assert.Equal(
            "DeliveryProvince",
            addressType.FindProperty("Province")?.GetColumnName());

        Assert.Equal(
            "DeliveryCity",
            addressType.FindProperty("City")?.GetColumnName());

        Assert.Equal(
            "DeliveryStreetAddress",
            addressType.FindProperty("StreetAddress")?.GetColumnName());

        Assert.Equal(
            "DeliveryPostalCode",
            addressType.FindProperty("PostalCode")?.GetColumnName());

        Assert.Equal(
            "DeliveryRecipientPhoneNumber",
            addressType.FindProperty("RecipientPhoneNumber")?.GetColumnName());

        Assert.Equal(
            "DeliveryInstructions",
            addressType.FindProperty("DeliveryInstructions")?.GetColumnName());
    }

    [Fact]
    public void OrderChildren_ShouldUseCascadeDeleteBehavior()
    {
        using var context = CreateContext();

        var childTypes = new[]
        {
        typeof(OrderItem),
        typeof(OrderStatusHistory),
        typeof(CancellationRequest)
    };

        foreach (var childType in childTypes)
        {
            var entityType = context.Model.FindEntityType(childType);

            Assert.NotNull(entityType);

            var foreignKey = Assert.Single(
                entityType.GetForeignKeys(),
                foreignKey =>
                    foreignKey.PrincipalEntityType.ClrType == typeof(Order));

            Assert.Equal(
                DeleteBehavior.Cascade,
                foreignKey.DeleteBehavior);
        }
    }
}
