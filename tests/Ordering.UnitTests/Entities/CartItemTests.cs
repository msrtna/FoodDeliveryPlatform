
using Ordering.Domain.Entities;

namespace Ordering.UnitTests.Entities;

public sealed class CartItemTests
{
    [Fact]
    public void Create_WithValidValues_ShouldCreateCartItem()
    {
        var menuItemId = Guid.CreateVersion7();

        var cart = Cart.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7());

        cart.AddItem(menuItemId, "  Pizza  ", 12.50m, 2);

        var item = Assert.Single(cart.Items);

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal(menuItemId, item.MenuItemId);
        Assert.Equal("Pizza", item.MenuItemName);
        Assert.Equal(12.50m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(25m, item.TotalPrice);
    }

    [Fact]
    public void Create_WithZeroMenuItemId_ShouldThrowArgumentException()
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentException>(() =>
            cart.AddItem(Guid.Empty, "Pizza", 12.50m));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WithInvalidName_ShouldThrowArgumentException(
        string? name)
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentException>(() =>
            cart.AddItem(Guid.CreateVersion7(), name!, 12.50m));
    }

    [Fact]
    public void Create_WithNegativePrice_ShouldThrowArgumentOutOfRangeException()
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.AddItem(Guid.CreateVersion7(), "Pizza", -1m));
    }

    [Fact]
    public void Create_WithZeroQuantity_ShouldThrowArgumentOutOfRangeException()
    {
        var cart = CreateCart();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.AddItem(Guid.CreateVersion7(), "Pizza", 12.50m, 0));
    }

    [Fact]
    public void AddItem_WithQuantityOverflow_ShouldThrowOverflowException()
    {
        var cart = CreateCart();
        var menuItemId = Guid.CreateVersion7();

        cart.AddItem(
            menuItemId,
            "Pizza",
            12.50m,
            int.MaxValue);

        Assert.Throws<OverflowException>(() =>
            cart.AddItem(menuItemId, "Pizza", 12.50m));
    }

    private static Cart CreateCart()
    {
        return Cart.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7());
    }
}
