namespace Ordering.Domain.Enums;

public enum OrderStatus
{
    Pending = 1,
    Paid = 2,
    Confirmed = 3,
    Preparing = 4,
    ReadyForPickup = 5,
    PickedUp = 6,
    Delivered = 7,
    Cancelled = 8,
    Rejected = 9
}