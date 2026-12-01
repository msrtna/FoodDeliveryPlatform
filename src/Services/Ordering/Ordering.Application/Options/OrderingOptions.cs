
namespace Ordering.Application.Options;

public sealed class OrderingOptions
{
    public const string SectionName = "Ordering";

    public int PaymentTimeoutMinutes { get; set; } = 60;

    public int RestaurantResponseTimeoutMinutes { get; set; } = 10;
}
