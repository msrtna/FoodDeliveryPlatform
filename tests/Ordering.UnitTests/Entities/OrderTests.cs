
using Ordering.Domain.Entities;
using Ordering.Domain.Enums;
using Ordering.Domain.ValueObjects;

namespace Ordering.UnitTests.Entities;

public sealed class OrderTests
{
    private static Order CreateOrder()
    {
        var deliveryAddress = DeliveryAddressSnapshot.Create(
            "Test Province",
            "Test City",
            "Test Street",
            "12345",
            "987654321",
            null);

        return Order.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Test Restaurant",
            "123456789",
            "987654321",
            deliveryAddress,
            DeliveryScheduleType.ASAP,
            DateTime.UtcNow.AddMinutes(10),
            DateTime.UtcNow.AddMinutes(60),
            [
                (Guid.CreateVersion7(), "Pizza", 20m, 2),
            (Guid.CreateVersion7(), "Burger", 10m, 1)
            ],
            5m,
            3m,
            "SAVE5",
            TimeSpan.FromHours(1),
            Guid.CreateVersion7().ToString());
    }

    [Fact]
    public void Create_WithValidData_ShouldCreatePendingOrder()
    {
        var order = CreateOrder();

        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(2, order.Items.Count);
        Assert.Single(order.StatusHistory);
        Assert.Equal(OrderStatus.Pending, order.StatusHistory.First().Status);
    }

    [Fact]
    public void Create_ShouldCalculateAmountsCorrectly()
    {
        var order = CreateOrder();

        Assert.Equal(50m, order.Subtotal);
        Assert.Equal(5m, order.DiscountAmount);
        Assert.Equal(3m, order.DeliveryFee);
        Assert.Equal(48m, order.TotalAmount);
    }

    [Fact]
    public void ChangeStatus_ToPaid_ShouldUpdatePaidAtUtc()
    {
        var order = CreateOrder();

        order.ChangeStatus(OrderStatus.Paid);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.NotNull(order.PaidAtUtc);
        Assert.Equal(2, order.StatusHistory.Count);
    }

    [Fact]
    public void ChangeStatus_ToConfirmed_ShouldUpdateConfirmedAtUtc()
    {
        var order = CreateOrder();

        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.NotNull(order.ConfirmedAtUtc);
    }

    [Fact]
    public void ChangeStatus_ToDelivered_ShouldUpdateDeliveredAtUtc()
    {
        var order = CreateOrder();

        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);
        order.ChangeStatus(OrderStatus.Preparing);
        order.ChangeStatus(OrderStatus.ReadyForPickup);
        order.ChangeStatus(OrderStatus.PickedUp);
        order.ChangeStatus(OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.NotNull(order.DeliveredAtUtc);
    }

    [Fact]
    public void CancelBeforeRestaurantConfirmation_WithPendingOrder_ShouldCancelOrder()
    {
        var order = CreateOrder();

        order.CancelBeforeRestaurantConfirmation("Customer changed mind");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.NotNull(order.CancelledAtUtc);
        Assert.Equal("Customer changed mind", order.CancellationReason);
    }

    [Fact]
    public void CancelBeforeRestaurantConfirmation_WithConfirmedOrder_ShouldThrow()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);

        Assert.Throws<InvalidOperationException>(
            () => order.CancelBeforeRestaurantConfirmation("Changed mind"));
    }

    [Fact]
    public void RejectByRestaurant_WithPaidOrder_ShouldRejectOrder()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);

        order.RejectByRestaurant("Restaurant cannot fulfill order");

        Assert.Equal(OrderStatus.Rejected, order.Status);
        Assert.Equal(
            "Restaurant cannot fulfill order",
            order.RejectionReason);
    }

    [Fact]
    public void RejectByRestaurant_WithPendingOrder_ShouldThrow()
    {
        var order = CreateOrder();

        Assert.Throws<InvalidOperationException>(
            () => order.RejectByRestaurant("Unavailable"));
    }

    [Fact]
    public void RequestCancellation_WithConfirmedOrder_ShouldCreateRequest()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);

        order.RequestCancellation("Customer requested cancellation");

        Assert.Single(order.CancellationRequests);
        Assert.False(order.CancellationRequests.First().IsApproved.HasValue);
    }

    [Fact]
    public void ReviewCancellationRequest_WhenApproved_ShouldCancelOrder()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);
        order.RequestCancellation("Customer requested cancellation");

        var requestId = order.CancellationRequests.First().Id;

        order.ReviewCancellationRequest(
            requestId,
            true,
            "Cancellation approved");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.True(order.CancellationRequests.First().IsApproved);
        Assert.NotNull(order.CancelledAtUtc);
    }

    [Fact]
    public void ReviewCancellationRequest_WhenRejected_ShouldKeepOrderActive()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);
        order.RequestCancellation("Customer requested cancellation");

        var requestId = order.CancellationRequests.First().Id;

        order.ReviewCancellationRequest(
            requestId,
            false,
            "Order is already being prepared");

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.False(order.CancellationRequests.First().IsApproved);
    }

    [Fact]
    public void ChangeStatus_AfterDelivered_ShouldThrow()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);
        order.ChangeStatus(OrderStatus.Preparing);
        order.ChangeStatus(OrderStatus.ReadyForPickup);
        order.ChangeStatus(OrderStatus.PickedUp);
        order.ChangeStatus(OrderStatus.Delivered);

        Assert.Throws<InvalidOperationException>(
            () => order.ChangeStatus(OrderStatus.Cancelled));
    }

    [Fact]
    public void UpdateEstimatedPreparationTime_WithConfirmedOrder_ShouldUpdateTime()
    {
        var order = CreateOrder();
        order.ChangeStatus(OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.Confirmed);

        var estimatedTime = DateTime.UtcNow.AddHours(1);

        order.UpdateEstimatedPreparationTime(estimatedTime);

        Assert.Equal(estimatedTime, order.EstimatedPreparationTimeUtc);
    }

    [Fact]
    public void UpdateEstimatedPreparationTime_WithPendingOrder_ShouldThrow()
    {
        var order = CreateOrder();

        Assert.Throws<InvalidOperationException>(
            () => order.UpdateEstimatedPreparationTime(
                DateTime.UtcNow.AddHours(1)));
    }


    [Fact]
    public void MarkAsPaid_WithPendingOrderBeforeDeadline_ShouldMarkOrderAsPaid()
    {
        var order = CreateOrder();

        order.MarkAsPaid(
            DateTime.UtcNow,
            TimeSpan.FromMinutes(10));

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.NotNull(order.PaidAtUtc);
        Assert.Equal(2, order.StatusHistory.Count);
    }

    [Fact]
    public void MarkAsPaid_WithAlreadyPaidOrder_ShouldThrow()
    {
        var order = CreateOrder();

        order.MarkAsPaid(
            DateTime.UtcNow,
            TimeSpan.FromMinutes(10));

        Assert.Throws<InvalidOperationException>(
            () => order.MarkAsPaid(
    DateTime.UtcNow,
    TimeSpan.FromMinutes(10)));
    }


    [Fact]
    public void ExpireIfPaymentDeadlinePassed_AfterDeadline_ShouldCancelOrder()
    {
        var order = CreateOrder();

        var expired = order.ExpireIfPaymentDeadlinePassed(
            order.PaymentDeadlineUtc.AddSeconds(1));

        Assert.True(expired);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.NotNull(order.CancelledAtUtc);
        Assert.Equal(2, order.StatusHistory.Count);
    }

    [Fact]
    public void ExpireIfPaymentDeadlinePassed_BeforeDeadline_ShouldKeepOrderPending()
    {
        var order = CreateOrder();

        var expired = order.ExpireIfPaymentDeadlinePassed(
            order.PaymentDeadlineUtc.AddSeconds(-1));

        Assert.False(expired);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }


    [Fact]
    public void ConfirmByRestaurant_WithPaidOrderBeforeDeadline_ShouldConfirmOrder()
    {
        var order = CreateOrder();
        order.MarkAsPaid(
            DateTime.UtcNow,
            TimeSpan.FromMinutes(10));
        var estimatedPreparationTime = DateTime.UtcNow.AddMinutes(40);

        order.ConfirmByRestaurant(estimatedPreparationTime);

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.NotNull(order.ConfirmedAtUtc);
        Assert.Equal(
            estimatedPreparationTime,
            order.EstimatedPreparationTimeUtc);
    }

    [Fact]
    public void ExpireIfRestaurantResponseDeadlinePassed_AfterDeadline_ShouldCancelOrder()
    {
        var order = CreateOrder();
        order.MarkAsPaid(
            DateTime.UtcNow,
            TimeSpan.FromMinutes(10));
        var expired = order.ExpireIfRestaurantResponseDeadlinePassed(
            order.RestaurantResponseDeadlineUtc!.Value.AddSeconds(1));

        Assert.True(expired);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(
            "Restaurant response deadline expired.",
            order.CancellationReason);
    }

    [Fact]
    public void ExpireIfRestaurantResponseDeadlinePassed_BeforeDeadline_ShouldKeepOrderPaid()
    {
        var order = CreateOrder();
        order.MarkAsPaid(
            DateTime.UtcNow,
            TimeSpan.FromMinutes(10));
        var expired = order.ExpireIfRestaurantResponseDeadlinePassed(
            order.RestaurantResponseDeadlineUtc!.Value.AddSeconds(-1));

        Assert.False(expired);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public void Create_ShouldStoreDeliveryAddressSnapshot()
    {
        var order = CreateOrder();

        Assert.Equal("Test Province", order.DeliveryAddress.Province);
        Assert.Equal("Test City", order.DeliveryAddress.City);
        Assert.Equal("Test Street", order.DeliveryAddress.StreetAddress);
        Assert.Equal("12345", order.DeliveryAddress.PostalCode);
        Assert.Equal("987654321", order.DeliveryAddress.RecipientPhoneNumber);
        Assert.Null(order.DeliveryAddress.DeliveryInstructions);
    }

    [Fact]
    public void Create_ShouldPreserveCustomerPhoneSeparatelyFromDeliveryPhone()
    {
        var order = CreateOrder();

        Assert.Equal("987654321", order.CustomerPhone);
        Assert.Equal(
            "987654321",
            order.DeliveryAddress.RecipientPhoneNumber);
    }

    [Fact]
    public void Create_ShouldPreserveDeliveryInstructionsSnapshot()
    {
        var address = DeliveryAddressSnapshot.Create(
            "Test Province",
            "Test City",
            "Test Street",
            "12345",
            "987654321",
            "Ring apartment 5");

        var order = Order.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Test Restaurant",
            "123456789",
            "987654321",
            address,
            DeliveryScheduleType.ASAP,
            DateTime.UtcNow.AddMinutes(10),
            DateTime.UtcNow.AddMinutes(60),
            [
                (Guid.CreateVersion7(), "Pizza", 20m, 1)
            ],
            0m,
            3m,
            null,
            TimeSpan.FromHours(1),
            Guid.CreateVersion7().ToString());

        Assert.Equal(
            "Ring apartment 5",
            order.DeliveryAddress.DeliveryInstructions);
    }
}
