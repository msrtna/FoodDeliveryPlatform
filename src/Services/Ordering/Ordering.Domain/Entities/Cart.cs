
namespace Ordering.Domain.Entities;

public sealed class Cart
{
    private readonly List<CartItem> _items = [];

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public Guid RestaurantId { get; private set; }

    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public decimal Subtotal => _items.Sum(item => item.TotalPrice);

    public int TotalItems => _items.Sum(item => item.Quantity);

    private Cart()
    {
    }

    private Cart(Guid customerId, Guid restaurantId)
    {
        Id = Guid.CreateVersion7();
        CustomerId = customerId;
        RestaurantId = restaurantId;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public static Cart Create(Guid customerId, Guid restaurantId)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer ID cannot be empty.", nameof(customerId));

        if (restaurantId == Guid.Empty)
            throw new ArgumentException("Restaurant ID cannot be empty.", nameof(restaurantId));

        return new Cart(customerId, restaurantId);
    }

    public void AddItem(
        Guid menuItemId,
        string menuItemName,
        decimal unitPrice,
        int quantity = 1)
    {
        var existingItem = _items.FirstOrDefault(
            item => item.MenuItemId == menuItemId);

        if (existingItem is not null)
        {
            existingItem.IncreaseQuantity(quantity);
        }
        else
        {
            var item = CartItem.Create(
                menuItemId,
                menuItemName,
                unitPrice,
                quantity);

            _items.Add(item);
        }

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateItemQuantity(Guid menuItemId, int quantity)
    {
        var item = _items.FirstOrDefault(
            item => item.MenuItemId == menuItemId);

        if (item is null)
            throw new KeyNotFoundException("Cart item was not found.");

        item.UpdateQuantity(quantity);

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RemoveItem(Guid menuItemId)
    {
        var item = _items.FirstOrDefault(
            item => item.MenuItemId == menuItemId);

        if (item is null)
            throw new KeyNotFoundException("Cart item was not found.");

        _items.Remove(item);

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Clear()
    {
        if (_items.Count == 0)
            return;

        _items.Clear();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ReplaceRestaurant(Guid restaurantId)
    {
        if (restaurantId == Guid.Empty)
            throw new ArgumentException(
                "Restaurant ID cannot be empty.",
                nameof(restaurantId));

        if (RestaurantId == restaurantId)
            return;

        _items.Clear();
        RestaurantId = restaurantId;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
