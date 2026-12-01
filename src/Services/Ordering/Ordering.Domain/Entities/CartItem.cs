namespace Ordering.Domain.Entities;

public sealed class CartItem
{
    public Guid Id { get; private set; }

    public Guid MenuItemId { get; private set; }

    public string MenuItemName { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal TotalPrice => UnitPrice * Quantity;

    private CartItem()
    {
    }

    internal static CartItem Create(
        Guid menuItemId,
        string menuItemName,
        decimal unitPrice,
        int quantity)
    {
        if (menuItemId == Guid.Empty)
            throw new ArgumentException("Menu item ID cannot be empty.", nameof(menuItemId));

        if (string.IsNullOrWhiteSpace(menuItemName))
            throw new ArgumentException("Menu item name is required.", nameof(menuItemName));

        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");

        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");

        return new CartItem
        {
            Id = Guid.CreateVersion7(),
            MenuItemId = menuItemId,
            MenuItemName = menuItemName.Trim(),
            UnitPrice = unitPrice,
            Quantity = quantity
        };
    }

    internal void IncreaseQuantity(int quantity)
    {
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");

        Quantity = checked(Quantity + quantity);
    }

    internal void UpdateQuantity(int quantity)
    {
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");

        Quantity = quantity;
    }
}
