namespace Ordering.Domain.ValueObjects;

public sealed record DeliveryAddressSnapshot
{
    public string Province { get; }

    public string City { get; }

    public string StreetAddress { get; }

    public string? PostalCode { get; }

    public string RecipientPhoneNumber { get; }

    public string? DeliveryInstructions { get; }

    private DeliveryAddressSnapshot()
    {
        Province = null!;
        City = null!;
        StreetAddress = null!;
        RecipientPhoneNumber = null!;
    }

    private DeliveryAddressSnapshot(
        string province,
        string city,
        string streetAddress,
        string? postalCode,
        string recipientPhoneNumber,
        string? deliveryInstructions)
    {
        Province = province;
        City = city;
        StreetAddress = streetAddress;
        PostalCode = postalCode;
        RecipientPhoneNumber = recipientPhoneNumber;
        DeliveryInstructions = deliveryInstructions;
    }

    public static DeliveryAddressSnapshot Create(
        string province,
        string city,
        string streetAddress,
        string? postalCode,
        string recipientPhoneNumber,
        string? deliveryInstructions = null)
    {
        return new DeliveryAddressSnapshot(
            ValidateRequiredText(province, nameof(province), 100),
            ValidateRequiredText(city, nameof(city), 100),
            ValidateRequiredText(streetAddress, nameof(streetAddress), 500),
            ValidateOptionalText(postalCode, nameof(postalCode), 20),
            ValidateRequiredText(recipientPhoneNumber, nameof(recipientPhoneNumber), 30),
            ValidateOptionalText(deliveryInstructions, nameof(deliveryInstructions), 500));
    }

    private static string ValidateRequiredText(
        string value,
        string parameterName,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                $"{parameterName} is required.",
                parameterName);

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > maxLength)
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);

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
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);

        return normalizedValue;
    }
}