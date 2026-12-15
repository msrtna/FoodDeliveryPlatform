
using Restaurant.Domain.Entities;
using Restaurant.Domain.Exceptions;
using Xunit;

namespace Restaurant.UnitTests.Domain;

public sealed class DeliverySlotTests
{
    [Fact]
    public void Create_ShouldCreateSlot_WhenInputIsValid()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();
        var startTime = DateTime.UtcNow.AddDays(2);
        var endTime = startTime.AddHours(1);

        // Act
        var slot = DeliverySlot.Create(
            restaurantId,
            startTime,
            endTime,
            10);

        // Assert
        Assert.NotEqual(Guid.Empty, slot.Id);
        Assert.Equal(restaurantId, slot.RestaurantId);
        Assert.Equal(startTime, slot.StartTimeUtc);
        Assert.Equal(endTime, slot.EndTimeUtc);
        Assert.Equal(10, slot.Capacity);
        Assert.Equal(0, slot.ReservedOrders);
        Assert.Equal(10, slot.AvailableCapacity);
        Assert.True(slot.IsActive);
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenRestaurantIdIsEmpty()
    {
        var startTime = DateTime.UtcNow.AddDays(2);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.Empty,
                startTime,
                startTime.AddHours(1),
                10));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenStartTimeIsNotUtc()
    {
        var startTime = DateTime.Now.AddDays(2);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.NewGuid(),
                startTime,
                startTime.AddHours(1),
                10));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenEndTimeIsNotUtc()
    {
        var startTime = DateTime.UtcNow.AddDays(2);
        var endTime = DateTime.SpecifyKind(
            startTime.AddHours(1),
            DateTimeKind.Local);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.NewGuid(),
                startTime,
                endTime,
                10));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenStartTimeIsInThePast()
    {
        var startTime = DateTime.UtcNow.AddMinutes(-10);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.NewGuid(),
                startTime,
                startTime.AddHours(1),
                10));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenEndTimeIsBeforeStartTime()
    {
        var startTime = DateTime.UtcNow.AddDays(2);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.NewGuid(),
                startTime,
                startTime.AddHours(-1),
                10));
    }

    [Fact]
    public void Create_ShouldThrowDomainException_WhenEndTimeEqualsStartTime()
    {
        var startTime = DateTime.UtcNow.AddDays(2);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.NewGuid(),
                startTime,
                startTime,
                10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_ShouldThrowDomainException_WhenCapacityIsNotPositive(
        int capacity)
    {
        var startTime = DateTime.UtcNow.AddDays(2);

        Assert.Throws<DomainException>(() =>
            DeliverySlot.Create(
                Guid.NewGuid(),
                startTime,
                startTime.AddHours(1),
                capacity));
    }

    [Fact]
    public void Reserve_ShouldIncreaseReservedOrders_WhenCapacityIsAvailable()
    {
        var slot = CreateDeliverySlot();

        slot.Reserve();

        Assert.Equal(1, slot.ReservedOrders);
        Assert.Equal(9, slot.AvailableCapacity);
    }

    [Fact]
    public void Reserve_ShouldThrowDomainException_WhenCapacityIsFull()
    {
        var slot = CreateDeliverySlot(capacity: 1);

        slot.Reserve();

        Assert.Throws<DomainException>(() => slot.Reserve());
    }

    [Fact]
    public void Reserve_ShouldThrowDomainException_WhenSlotIsInactive()
    {
        var slot = CreateDeliverySlot();
        slot.Deactivate();

        Assert.Throws<DomainException>(() => slot.Reserve());
    }

    [Fact]
    public void Release_ShouldDecreaseReservedOrders_WhenReservationExists()
    {
        var slot = CreateDeliverySlot();
        slot.Reserve();

        slot.Release();

        Assert.Equal(0, slot.ReservedOrders);
        Assert.Equal(10, slot.AvailableCapacity);
    }

    [Fact]
    public void Release_ShouldThrowDomainException_WhenNoReservationExists()
    {
        var slot = CreateDeliverySlot();

        Assert.Throws<DomainException>(() => slot.Release());
    }

    [Fact]
    public void UpdateCapacity_ShouldUpdateCapacity_WhenValueIsValid()
    {
        var slot = CreateDeliverySlot();

        slot.Reserve();
        slot.UpdateCapacity(15);

        Assert.Equal(15, slot.Capacity);
        Assert.Equal(1, slot.ReservedOrders);
        Assert.Equal(14, slot.AvailableCapacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void UpdateCapacity_ShouldThrowDomainException_WhenCapacityIsNotPositive(
        int capacity)
    {
        var slot = CreateDeliverySlot();

        Assert.Throws<DomainException>(() =>
            slot.UpdateCapacity(capacity));
    }

    [Fact]
    public void UpdateCapacity_ShouldThrowDomainException_WhenCapacityIsLessThanReservations()
    {
        var slot = CreateDeliverySlot(capacity: 5);

        slot.Reserve();
        slot.Reserve();
        slot.Reserve();

        Assert.Throws<DomainException>(() =>
            slot.UpdateCapacity(2));
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalse()
    {
        var slot = CreateDeliverySlot();

        slot.Deactivate();

        Assert.False(slot.IsActive);
    }

    [Fact]
    public void Activate_ShouldSetIsActiveToTrue()
    {
        var slot = CreateDeliverySlot();
        slot.Deactivate();

        slot.Activate();

        Assert.True(slot.IsActive);
    }

    private static DeliverySlot CreateDeliverySlot(
        int capacity = 10)
    {
        var startTime = DateTime.UtcNow.AddDays(2);

        return DeliverySlot.Create(
            Guid.NewGuid(),
            startTime,
            startTime.AddHours(1),
            capacity);
    }
}
