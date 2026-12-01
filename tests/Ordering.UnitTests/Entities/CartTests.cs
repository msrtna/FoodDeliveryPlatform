using Ordering.Domain.Entities;

namespace Ordering.UnitTests.Entities;

public sealed class CartTests
{
    [Fact]
    public void Create_WithValidIds_ShouldCreateEmptyCart()
    {
        var customerId = Guid.CreateVersion7();
        var restaurantId = Guid.CreateVersion7();

        var cart = Cart.Create(customerId, restaurantId);

        Assert.NotEqual(Guid.Empty, cart.Id);
        Assert.Equal(customerId, cart.CustomerId);
        Assert.Equal(restaurantId, cart.RestaurantId);
        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Subtotal);
        Assert.Equal(0, cart.TotalItems);
    }

    [Fact]
    public void Create_WithEmptyCustomerId_ShouldThrowArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Cart.Create(Guid.Empty, Guid.CreateVersion7()));

        Assert.Equal("customerId", exception.ParamName);
    }

    [Fact]
    public void Create_WithEmptyRestaurantId_ShouldThrowArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Cart.Create(Guid.CreateVersion7(), Guid.Empty));

        Assert.Equal("restaurantId", exception.ParamName);
    }

    [Fact]
    public void AddItem_WithNewItem_ShouldAddItemToCart()
    {
        var cart = CreateCart();
        var menuItemId = Guid.CreateVersion7();

        cart.AddItem(menuItemId, "Pizza", 12.50m, 2);

        var item = Assert.Single(cart.Items);

        Assert.Equal(menuItemId, item.MenuItemId);
        Assert.Equal("Pizza", item.MenuItemName);
        Assert.Equal(12.50m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(25m, item.TotalPrice);
    }

    [Fact]
    public void AddItem_WithExistingItem_ShouldIncreaseQuantity()
    {
        var cart = CreateCart();
        var menuItemId = Guid.CreateVersion7();

        cart.AddItem(menuItemId, "Pizza", 12.50m, 2);
        cart.AddItem(menuItemId, "Pizza", 12.50m, 3);

        var item = Assert.Single(cart.Items);

        Assert.Equal(5, item.Quantity);
        Assert.Equal(62.50m, item.TotalPrice);
    }

    [Fact]
    public void AddItem_WithZeroQuantity_ShouldThrowArgumentOutOfRangeException()
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.AddItem(Guid.CreateVersion7(), "Pizza", 12.50m, 0));
    }

    [Fact]
    public void AddItem_WithNegativePrice_ShouldThrowArgumentOutOfRangeException()
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.AddItem(Guid.CreateVersion7(), "Pizza", -1m));
    }

    [Fact]
    public void AddItem_WithEmptyMenuItemName_ShouldThrowArgumentException()
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentException>(() =>
            cart.AddItem(Guid.CreateVersion7(), " ", 12.50m));
    }

    [Fact]
    public void UpdateItemQuantity_WithValidQuantity_ShouldUpdateQuantity()
    {
        var cart = CreateCart();
        var menuItemId = Guid.CreateVersion7();

        cart.AddItem(menuItemId, "Pizza", 12.50m, 2);

        cart.UpdateItemQuantity(menuItemId, 4);

        var item = Assert.Single(cart.Items);

        Assert.Equal(4, item.Quantity);
        Assert.Equal(50m, item.TotalPrice);
    }

    [Fact]
    public void UpdateItemQuantity_WithZeroQuantity_ShouldThrowArgumentOutOfRangeException()
    {
        var cart = CreateCart();
        var menuItemId = Guid.CreateVersion7();

        cart.AddItem(menuItemId, "Pizza", 12.50m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.UpdateItemQuantity(menuItemId, 0));
    }

    [Fact]
    public void UpdateItemQuantity_WithUnknownItem_ShouldThrowKeyNotFoundException()
    {
        var cart = CreateCart();

        Assert.Throws<KeyNotFoundException>(() =>
            cart.UpdateItemQuantity(Guid.CreateVersion7(), 2));
    }

    [Fact]
    public void RemoveItem_WithExistingItem_ShouldRemoveItem()
    {
        var cart = CreateCart();
        var menuItemId = Guid.CreateVersion7();

        cart.AddItem(menuItemId, "Pizza", 12.50m);

        cart.RemoveItem(menuItemId);

        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Subtotal);
        Assert.Equal(0, cart.TotalItems);
    }

    [Fact]
    public void RemoveItem_WithUnknownItem_ShouldThrowKeyNotFoundException()
    {
        var cart = CreateCart();

        Assert.Throws<KeyNotFoundException>(() =>
            cart.RemoveItem(Guid.CreateVersion7()));
    }

    [Fact]
    public void Subtotal_ShouldCalculateTotalPriceOfAllItems()
    {
        var cart = CreateCart();

        cart.AddItem(Guid.CreateVersion7(), "Pizza", 12.50m, 2);
        cart.AddItem(Guid.CreateVersion7(), "Burger", 8m, 3);

        Assert.Equal(49m, cart.Subtotal);
        Assert.Equal(5, cart.TotalItems);
    }

    [Fact]
    public void Clear_ShouldRemoveAllItemsAndKeepCart()
    {
        var cart = CreateCart();
        var cartId = cart.Id;

        cart.AddItem(Guid.CreateVersion7(), "Pizza", 12.50m, 2);
        cart.AddItem(Guid.CreateVersion7(), "Burger", 8m);

        cart.Clear();

        Assert.Equal(cartId, cart.Id);
        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Subtotal);
        Assert.Equal(0, cart.TotalItems);
    }

    private static Cart CreateCart()
    {
        return Cart.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7());
    }
}