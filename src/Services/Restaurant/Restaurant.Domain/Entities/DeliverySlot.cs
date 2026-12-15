
using Restaurant.Domain.Common;
using Restaurant.Domain.Exceptions;

namespace Restaurant.Domain.Entities;

public sealed class DeliverySlot : BaseEntity
{
    public Guid RestaurantId { get; private set; }

    public DateTime StartTimeUtc { get; private set; }

    public DateTime EndTimeUtc { get; private set; }

    public int Capacity { get; private set; }

    public int ReservedOrders { get; private set; }

    public bool IsActive { get; private set; }

    public int AvailableCapacity => Capacity - ReservedOrders;

    private DeliverySlot()
    {
    }

    private DeliverySlot(
        Guid restaurantId,
        DateTime startTimeUtc,
        DateTime endTimeUtc,
        int capacity)
    {
        RestaurantId = restaurantId;
        StartTimeUtc = startTimeUtc;
        EndTimeUtc = endTimeUtc;
        Capacity = capacity;
        ReservedOrders = 0;
        IsActive = true;
    }

    public static DeliverySlot Create(
        Guid restaurantId,
        DateTime startTimeUtc,
        DateTime endTimeUtc,
        int capacity)
    {
        if (restaurantId == Guid.Empty)
        {
            throw new DomainException("Restaurant ID is required.");
        }

        if (startTimeUtc.Kind != DateTimeKind.Utc ||
            endTimeUtc.Kind != DateTimeKind.Utc)
        {
            throw new DomainException(
                "Delivery slot times must be UTC.");
        }

        if (startTimeUtc <= DateTime.UtcNow)
        {
            throw new DomainException(
                "Delivery slot must start in the future.");
        }

        if (endTimeUtc <= startTimeUtc)
        {
            throw new DomainException(
                "Delivery slot end time must be after start time.");
        }

        if (capacity <= 0)
        {
            throw new DomainException(
                "Delivery slot capacity must be greater than zero.");
        }

        return new DeliverySlot(
            restaurantId,
            startTimeUtc,
            endTimeUtc,
            capacity);
    }

    public void Reserve()
    {
        if (!IsActive)
        {
            throw new DomainException(
                "Delivery slot is not active.");
        }

        if (DateTime.UtcNow >= StartTimeUtc)
        {
            throw new DomainException(
                "Delivery slot has already started.");
        }

        if (ReservedOrders >= Capacity)
        {
            throw new DomainException(
                "Delivery slot has no available capacity.");
        }

        ReservedOrders++;
    }

    public void Release()
    {
        if (ReservedOrders <= 0)
        {
            throw new DomainException(
                "Delivery slot has no reservations to release.");
        }

        ReservedOrders--;
    }

    public void UpdateCapacity(int capacity)
    {
        if (capacity <= 0)
        {
            throw new DomainException(
                "Delivery slot capacity must be greater than zero.");
        }

        if (capacity < ReservedOrders)
        {
            throw new DomainException(
                "Capacity cannot be lower than the number of reserved orders.");
        }

        Capacity = capacity;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
