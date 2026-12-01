
using Ordering.Domain.Enums;

namespace Ordering.Domain.Entities;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];
    private readonly List<CancellationRequest> _cancellationRequests = [];

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public Guid RestaurantId { get; private set; }

    public string RestaurantName { get; private set; } = null!;

    public string RestaurantPhone { get; private set; } = null!;

    public string CustomerPhone { get; private set; } = null!;

    public string DeliveryProvince { get; private set; } = null!;

    public string DeliveryCity { get; private set; } = null!;

    public string DeliveryStreetAddress { get; private set; } = null!;

    public string? DeliveryPostalCode { get; private set; }

    public string? DeliveryInstructions { get; private set; }

    public DateTime PaymentDeadlineUtc { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public IReadOnlyCollection<OrderStatusHistory> StatusHistory =>
        _statusHistory.AsReadOnly();

    public IReadOnlyCollection<CancellationRequest> CancellationRequests =>
        _cancellationRequests.AsReadOnly();

    public OrderStatus Status { get; private set; }

    public DeliveryScheduleType ScheduleType { get; private set; }

    public DateTime ScheduledStartUtc { get; private set; }

    public DateTime ScheduledEndUtc { get; private set; }

    public decimal Subtotal => _items.Sum(item => item.TotalPrice);

    public decimal DiscountAmount { get; private set; }

    public decimal DeliveryFee { get; private set; }

    public decimal TotalAmount =>
        Subtotal - DiscountAmount + DeliveryFee;

    public string? DiscountCode { get; private set; }

    public string? CancellationReason { get; private set; }

    public string? RejectionReason { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? PaidAtUtc { get; private set; }

    public DateTime? ConfirmedAtUtc { get; private set; }

    public DateTime? EstimatedPreparationTimeUtc { get; private set; }

    public DateTime? DeliveredAtUtc { get; private set; }

    public DateTime? CancelledAtUtc { get; private set; }

    public string? IdempotencyKey { get; private set; }

    public DateTime? RestaurantResponseDeadlineUtc { get; private set; }

    private Order()
    {
    }

    public static Order Create(
        Guid customerId,
        Guid restaurantId,
        string restaurantName,
        string restaurantPhone,
        string customerPhone,
        string deliveryProvince,
        string deliveryCity,
        string deliveryStreetAddress,
        string? deliveryPostalCode,
        string? deliveryInstructions,
        DeliveryScheduleType scheduleType,
        DateTime scheduledStartUtc,
        DateTime scheduledEndUtc,
        IReadOnlyCollection<(Guid MenuItemId, string MenuItemName, decimal UnitPrice, int Quantity)> items,
        decimal discountAmount,
        decimal deliveryFee,
        string? discountCode,
        TimeSpan paymentTimeout,
        string idempotencyKey)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer ID cannot be empty.", nameof(customerId));

        if (restaurantId == Guid.Empty)
            throw new ArgumentException("Restaurant ID cannot be empty.", nameof(restaurantId));

        ValidateRequiredText(restaurantName, nameof(restaurantName));
        ValidateRequiredText(restaurantPhone, nameof(restaurantPhone));
        ValidateRequiredText(customerPhone, nameof(customerPhone));
        ValidateRequiredText(deliveryProvince, nameof(deliveryProvince));
        ValidateRequiredText(deliveryCity, nameof(deliveryCity));
        ValidateRequiredText(deliveryStreetAddress, nameof(deliveryStreetAddress));
        ValidateRequiredText(idempotencyKey, nameof(idempotencyKey));

        if (!Enum.IsDefined(scheduleType))
            throw new ArgumentOutOfRangeException(nameof(scheduleType));

        if (scheduledEndUtc <= scheduledStartUtc)
            throw new ArgumentException(
                "Scheduled end must be later than scheduled start.");

        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
            throw new ArgumentException(
                "An order must contain at least one item.",
                nameof(items));

        if (discountAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(discountAmount));

        if (deliveryFee < 0)
            throw new ArgumentOutOfRangeException(nameof(deliveryFee));

        if (discountAmount > items.Sum(item => item.UnitPrice * item.Quantity))
            throw new ArgumentOutOfRangeException(
                nameof(discountAmount),
                "Discount cannot exceed the subtotal.");

        if (discountCode is not null && string.IsNullOrWhiteSpace(discountCode))
            throw new ArgumentException(
                "Discount code cannot be empty when provided.",
                nameof(discountCode));

        if (paymentTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(paymentTimeout),
                "Payment timeout must be greater than zero.");
        }

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            RestaurantId = restaurantId,
            RestaurantName = restaurantName.Trim(),
            RestaurantPhone = restaurantPhone.Trim(),
            CustomerPhone = customerPhone.Trim(),
            DeliveryProvince = deliveryProvince.Trim(),
            DeliveryCity = deliveryCity.Trim(),
            DeliveryStreetAddress = deliveryStreetAddress.Trim(),
            DeliveryPostalCode = deliveryPostalCode?.Trim(),
            DeliveryInstructions = deliveryInstructions?.Trim(),
            ScheduleType = scheduleType,
            ScheduledStartUtc = scheduledStartUtc,
            ScheduledEndUtc = scheduledEndUtc,
            DiscountAmount = discountAmount,
            DeliveryFee = deliveryFee,
            DiscountCode = discountCode?.Trim(),
            IdempotencyKey = idempotencyKey.Trim(),
            Status = OrderStatus.Pending,
            PaymentDeadlineUtc = DateTime.UtcNow.Add(paymentTimeout),
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var item in items)
        {
            order._items.Add(OrderItem.Create(
                item.MenuItemId,
                item.MenuItemName,
                item.UnitPrice,
                item.Quantity));
        }

        order._statusHistory.Add(
            OrderStatusHistory.Create(order.Id, OrderStatus.Pending));

        return order;
    }

    public void ChangeStatus(OrderStatus newStatus, string? reason = null)
    {
        if (!Enum.IsDefined(newStatus))
            throw new ArgumentOutOfRangeException(nameof(newStatus));

        if (Status is OrderStatus.Delivered
            or OrderStatus.Cancelled
            or OrderStatus.Rejected)
        {
            throw new InvalidOperationException(
                "A completed order cannot change its status.");
        }

        if (Status == newStatus)
            throw new InvalidOperationException(
                "Order already has this status.");

        if (reason is not null && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "Reason cannot be empty when provided.",
                nameof(reason));

        Status = newStatus;

        switch (newStatus)
        {
            case OrderStatus.Paid:
                PaidAtUtc = DateTime.UtcNow;
                break;

            case OrderStatus.Confirmed:
                ConfirmedAtUtc = DateTime.UtcNow;
                break;

            case OrderStatus.Delivered:
                DeliveredAtUtc = DateTime.UtcNow;
                break;

            case OrderStatus.Cancelled:
                CancelledAtUtc = DateTime.UtcNow;
                CancellationReason = reason?.Trim();
                break;

            case OrderStatus.Rejected:
                RejectionReason = reason?.Trim();
                break;
        }

        _statusHistory.Add(
            OrderStatusHistory.Create(Id, newStatus, reason));
    }

    public void UpdateEstimatedPreparationTime(DateTime estimatedPreparationTimeUtc)
    {
        if (Status is not (OrderStatus.Confirmed or OrderStatus.Preparing))
        {
            throw new InvalidOperationException(
                "Preparation time can only be updated for confirmed or preparing orders.");
        }

        if (estimatedPreparationTimeUtc <= DateTime.UtcNow)
        {
            throw new ArgumentOutOfRangeException(
                nameof(estimatedPreparationTimeUtc),
                "Estimated preparation time must be in the future.");
        }

        EstimatedPreparationTimeUtc = estimatedPreparationTimeUtc;
    }

    public void CancelBeforeRestaurantConfirmation(string reason)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Paid))
        {
            throw new InvalidOperationException(
                "Order can only be cancelled directly before restaurant confirmation.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "Cancellation reason is required.",
                nameof(reason));
        }

        ChangeStatus(OrderStatus.Cancelled, reason);
    }

    public void RejectByRestaurant(string reason)
    {
        if (Status != OrderStatus.Paid)
        {
            throw new InvalidOperationException(
                "Only paid orders can be rejected by the restaurant.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "Rejection reason is required.",
                nameof(reason));
        }

        ChangeStatus(OrderStatus.Rejected, reason);
    }

    public void RequestCancellation(string reason)
    {
        if (Status is not (
            OrderStatus.Confirmed
            or OrderStatus.Preparing
            or OrderStatus.ReadyForPickup))
        {
            throw new InvalidOperationException(
                "Cancellation requests are only allowed after restaurant confirmation and before pickup.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "Cancellation reason is required.",
                nameof(reason));
        }

        if (_cancellationRequests.Any(request => !request.IsApproved.HasValue))
        {
            throw new InvalidOperationException(
                "There is already a pending cancellation request.");
        }

        _cancellationRequests.Add(
            CancellationRequest.Create(Id, reason));
    }

    public void ReviewCancellationRequest(
        Guid cancellationRequestId,
        bool isApproved,
        string? reviewReason = null)
    {
        var request = _cancellationRequests.FirstOrDefault(
            request => request.Id == cancellationRequestId);

        if (request is null)
            throw new KeyNotFoundException(
                "Cancellation request was not found.");

        if (request.IsApproved.HasValue)
            throw new InvalidOperationException(
                "Cancellation request has already been reviewed.");

        request.Review(isApproved, reviewReason);

        if (isApproved)
        {
            ChangeStatus(
                OrderStatus.Cancelled,
                request.Reason);
        }
    }


    public bool ExpireIfPaymentDeadlinePassed(DateTime utcNow)
    {
        if (Status != OrderStatus.Pending)
            return false;

        if (utcNow < PaymentDeadlineUtc)
            return false;

        ChangeStatus(
            OrderStatus.Cancelled,
            "Payment deadline expired.");

        return true;
    }


    public void MarkAsPaid(
        DateTime utcNow,
        TimeSpan restaurantResponseTimeout)
    {
        if (Status != OrderStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending orders can be paid.");
        }

        if (utcNow >= PaymentDeadlineUtc)
        {
            throw new InvalidOperationException(
                "Payment deadline has expired.");
        }

        if (restaurantResponseTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(restaurantResponseTimeout),
                "Restaurant response timeout must be greater than zero.");
        }

        ChangeStatus(OrderStatus.Paid);

        PaidAtUtc = utcNow;
        RestaurantResponseDeadlineUtc = utcNow.Add(restaurantResponseTimeout);
    }


    public void ConfirmByRestaurant(
        DateTime estimatedPreparationTimeUtc)
    {
        if (Status != OrderStatus.Paid)
        {
            throw new InvalidOperationException(
                "Only paid orders can be confirmed by the restaurant.");
        }

        if (RestaurantResponseDeadlineUtc is null ||
            DateTime.UtcNow >= RestaurantResponseDeadlineUtc.Value)
        {
            throw new InvalidOperationException(
                "Restaurant response deadline has expired.");
        }

        ChangeStatus(OrderStatus.Confirmed);

        UpdateEstimatedPreparationTime(
            estimatedPreparationTimeUtc);
    }


    public bool ExpireIfRestaurantResponseDeadlinePassed(DateTime utcNow)
    {
        if (Status != OrderStatus.Paid)
            return false;

        if (RestaurantResponseDeadlineUtc is null ||
            utcNow < RestaurantResponseDeadlineUtc.Value)
        {
            return false;
        }

        ChangeStatus(
            OrderStatus.Cancelled,
            "Restaurant response deadline expired.");

        return true;
    }


    private static void ValidateRequiredText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "Value is required.",
                parameterName);
    }
}
