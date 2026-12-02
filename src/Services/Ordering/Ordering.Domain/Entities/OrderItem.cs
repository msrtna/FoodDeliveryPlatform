
namespace Ordering.Domain.Entities;

public sealed class OrderItem
{
    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid MenuItemId { get; private set; }

    public string MenuItemName { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal TotalPrice => UnitPrice * Quantity;

    private OrderItem()
    {
    }

    internal static OrderItem Create(
        Guid orderId,
        Guid menuItemId,
        string menuItemName,
        decimal unitPrice,
        int quantity)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order ID cannot be empty.", nameof(orderId));

        if (menuItemId == Guid.Empty)
            throw new ArgumentException("Menu item ID cannot be empty.", nameof(menuItemId));

        if (string.IsNullOrWhiteSpace(menuItemName))
            throw new ArgumentException("Menu item name is required.", nameof(menuItemName));

        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");

        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");

        return new OrderItem
        {
            Id = Guid.CreateVersion7(),
            OrderId = orderId,
            MenuItemId = menuItemId,
            MenuItemName = menuItemName.Trim(),
            UnitPrice = unitPrice,
            Quantity = quantity
        };
    }
}
