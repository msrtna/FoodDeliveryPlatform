
namespace Ordering.Domain.Entities;

public sealed class CustomerAddress
{
    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public string Title { get; private set; } = null!;

    public string Province { get; private set; } = null!;

    public string City { get; private set; } = null!;

    public string StreetAddress { get; private set; } = null!;

    public string? PostalCode { get; private set; }

    public bool IsDefault { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    private CustomerAddress()
    {
    }

    public static CustomerAddress Create(
        Guid customerId,
        string title,
        string province,
        string city,
        string streetAddress,
        string? postalCode = null,
        bool isDefault = false)
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException(
                "Customer ID cannot be empty.",
                nameof(customerId));
        }

        var now = DateTime.UtcNow;

        return new CustomerAddress
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            Title = ValidateRequiredText(title, nameof(title), 50),
            Province = ValidateRequiredText(province, nameof(province), 100),
            City = ValidateRequiredText(city, nameof(city), 100),
            StreetAddress = ValidateRequiredText(
                streetAddress,
                nameof(streetAddress),
                500),
            PostalCode = ValidateOptionalText(
                postalCode,
                nameof(postalCode),
                20),
            IsDefault = isDefault,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void UpdateDetails(
        string title,
        string province,
        string city,
        string streetAddress,
        string? postalCode)
    {
        Title = ValidateRequiredText(title, nameof(title), 50);
        Province = ValidateRequiredText(province, nameof(province), 100);
        City = ValidateRequiredText(city, nameof(city), 100);
        StreetAddress = ValidateRequiredText(
            streetAddress,
            nameof(streetAddress),
            500);
        PostalCode = ValidateOptionalText(
            postalCode,
            nameof(postalCode),
            20);

        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetAsDefault()
    {
        if (IsDefault)
            return;

        IsDefault = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RemoveDefault()
    {
        if (!IsDefault)
            return;

        IsDefault = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private static string ValidateRequiredText(
        string value,
        string parameterName,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{parameterName} is required.",
                parameterName);
        }

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return normalizedValue;
    }

    private static string? ValidateOptionalText(
        string? value,
        string parameterName,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return normalizedValue;
    }
}
