using Ordering.Domain.ValueObjects;

namespace Ordering.UnitTests.ValueObjects;

public sealed class DeliveryAddressSnapshotTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateSnapshot()
    {
        var snapshot = DeliveryAddressSnapshot.Create(
            "Tehran",
            "Tehran",
            "Valiasr Street, No. 10",
            "1234567890",
            "09123456789",
            "Ring apartment 5");

        Assert.Equal("Tehran", snapshot.Province);
        Assert.Equal("Tehran", snapshot.City);
        Assert.Equal("Valiasr Street, No. 10", snapshot.StreetAddress);
        Assert.Equal("1234567890", snapshot.PostalCode);
        Assert.Equal("09123456789", snapshot.RecipientPhoneNumber);
        Assert.Equal("Ring apartment 5", snapshot.DeliveryInstructions);
    }

    [Fact]
    public void Create_WithoutOptionalValues_ShouldCreateSnapshot()
    {
        var snapshot = DeliveryAddressSnapshot.Create(
            "Tehran",
            "Tehran",
            "Valiasr Street",
            null,
            "09123456789");

        Assert.Null(snapshot.PostalCode);
        Assert.Null(snapshot.DeliveryInstructions);
    }

    [Fact]
    public void Create_ShouldTrimTextValues()
    {
        var snapshot = DeliveryAddressSnapshot.Create(
            " Tehran ",
            " Tehran ",
            " Valiasr Street ",
            " 12345 ",
            " 09123456789 ",
            " Ring the bell ");

        Assert.Equal("Tehran", snapshot.Province);
        Assert.Equal("Tehran", snapshot.City);
        Assert.Equal("Valiasr Street", snapshot.StreetAddress);
        Assert.Equal("12345", snapshot.PostalCode);
        Assert.Equal("09123456789", snapshot.RecipientPhoneNumber);
        Assert.Equal("Ring the bell", snapshot.DeliveryInstructions);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_WithEmptyProvince_ShouldThrowArgumentException(
        string province)
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                province,
                "Tehran",
                "Valiasr Street",
                null,
                "09123456789"));
    }

    [Fact]
    public void Create_WithEmptyCity_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                "Tehran",
                " ",
                "Valiasr Street",
                null,
                "09123456789"));
    }

    [Fact]
    public void Create_WithEmptyStreetAddress_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                "Tehran",
                "Tehran",
                "",
                null,
                "09123456789"));
    }

    [Fact]
    public void Create_WithEmptyRecipientPhoneNumber_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                "Tehran",
                "Tehran",
                "Valiasr Street",
                null,
                " "));
    }

    [Fact]
    public void Create_WithProvinceExceedingMaximumLength_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                new string('A', 101),
                "Tehran",
                "Valiasr Street",
                null,
                "09123456789"));
    }

    [Fact]
    public void Create_WithPostalCodeExceedingMaximumLength_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                "Tehran",
                "Tehran",
                "Valiasr Street",
                new string('1', 21),
                "09123456789"));
    }

    [Fact]
    public void Create_WithDeliveryInstructionsExceedingMaximumLength_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            DeliveryAddressSnapshot.Create(
                "Tehran",
                "Tehran",
                "Valiasr Street",
                null,
                "09123456789",
                new string('A', 501)));
    }
}