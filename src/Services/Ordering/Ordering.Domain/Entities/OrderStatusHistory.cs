using Ordering.Domain.Enums;

namespace Ordering.Domain.Entities;

public sealed class OrderStatusHistory
{
    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public OrderStatus Status { get; private set; }

    public string? Reason { get; private set; }

    public DateTime ChangedAtUtc { get; private set; }

    private OrderStatusHistory()
    {
    }

    internal static OrderStatusHistory Create(
        Guid orderId,
        OrderStatus status,
        string? reason = null)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException(
                "Order ID cannot be empty.",
                nameof(orderId));

        if (reason is not null && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "Reason cannot be empty when provided.",
                nameof(reason));

        return new OrderStatusHistory
        {
            Id = Guid.CreateVersion7(),
            OrderId = orderId,
            Status = status,
            Reason = reason?.Trim(),
            ChangedAtUtc = DateTime.UtcNow
        };
    }
}