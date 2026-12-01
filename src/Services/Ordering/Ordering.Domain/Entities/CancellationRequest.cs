
namespace Ordering.Domain.Entities;

public sealed class CancellationRequest
{
    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public string Reason { get; private set; } = null!;

    public DateTime RequestedAtUtc { get; private set; }

    public bool? IsApproved { get; private set; }

    public string? ReviewReason { get; private set; }

    public DateTime? ReviewedAtUtc { get; private set; }

    private CancellationRequest()
    {
    }

    internal static CancellationRequest Create(
        Guid orderId,
        string reason)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException(
                "Order ID cannot be empty.",
                nameof(orderId));

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "Cancellation reason is required.",
                nameof(reason));

        return new CancellationRequest
        {
            Id = Guid.CreateVersion7(),
            OrderId = orderId,
            Reason = reason.Trim(),
            RequestedAtUtc = DateTime.UtcNow
        };
    }

    internal void Review(bool isApproved, string? reviewReason)
    {
        if (IsApproved.HasValue)
            throw new InvalidOperationException(
                "Cancellation request has already been reviewed.");

        if (reviewReason is not null &&
            string.IsNullOrWhiteSpace(reviewReason))
        {
            throw new ArgumentException(
                "Review reason cannot be empty when provided.",
                nameof(reviewReason));
        }

        IsApproved = isApproved;
        ReviewReason = reviewReason?.Trim();
        ReviewedAtUtc = DateTime.UtcNow;
    }
}
