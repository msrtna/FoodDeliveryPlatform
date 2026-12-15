
using Ordering.Domain.Entities;

namespace Ordering.UnitTests.Domain.Entities;

public sealed class CustomerAddressTests
{
    private static readonly Guid CustomerId =
        Guid.NewGuid();

    [Fact]
    public void Create_ShouldInitializeAllProperties()
    {
        // Arrange & Act
        var address = CreateAddress(isDefault: true);

        // Assert
        Assert.NotEqual(Guid.Empty, address.Id);
        Assert.Equal(CustomerId, address.CustomerId);
        Assert.Equal("Home", address.Title);
        Assert.Equal("Leinster", address.Province);
        Assert.Equal("Dublin", address.City);
        Assert.Equal("Main Street 10", address.StreetAddress);
        Assert.Equal("D01AB12", address.PostalCode);
        Assert.True(address.IsDefault);
        Assert.True(address.CreatedAtUtc > DateTime.MinValue);
        Assert.Equal(address.CreatedAtUtc, address.UpdatedAtUtc);
    }

    [Fact]
    public void Create_ShouldTrimTextProperties()
    {
        // Arrange & Act
        var address = CustomerAddress.Create(
            CustomerId,
            " Home ",
            " Leinster ",
            " Dublin ",
            " Main Street 10 ",
            " D01AB12 ");

        // Assert
        Assert.Equal("Home", address.Title);
        Assert.Equal("Leinster", address.Province);
        Assert.Equal("Dublin", address.City);
        Assert.Equal("Main Street 10", address.StreetAddress);
        Assert.Equal("D01AB12", address.PostalCode);
    }

    [Fact]
    public void Create_ShouldSetPostalCodeToNull_WhenPostalCodeIsEmpty()
    {
        // Arrange & Act
        var address = CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            " ");

        // Assert
        Assert.Null(address.PostalCode);
    }

    [Fact]
    public void Create_ShouldThrow_WhenCustomerIdIsEmpty()
    {
        Assert.Throws<ArgumentException>(() =>
            CustomerAddress.Create(
                Guid.Empty,
                "Home",
                "Leinster",
                "Dublin",
                "Main Street 10"));
    }

    [Theory]
    [InlineData("", "title")]
    [InlineData(" ", "title")]
    [InlineData("", "province")]
    [InlineData(" ", "city")]
    [InlineData("", "streetAddress")]
    public void Create_ShouldThrow_WhenRequiredTextIsEmpty(
        string value,
        string property)
    {
        // Arrange, Act & Assert
        var exception = Assert.Throws<ArgumentException>(() =>
        {
            CustomerAddress.Create(
                CustomerId,
                property == "title" ? value : "Home",
                property == "province" ? value : "Leinster",
                property == "city" ? value : "Dublin",
                property == "streetAddress" ? value : "Main Street 10");
        });

        Assert.Equal(property, exception.ParamName);
    }

    [Fact]
    public void Create_ShouldThrow_WhenTitleExceedsMaximumLength()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CustomerAddress.Create(
                CustomerId,
                new string('a', 51),
                "Leinster",
                "Dublin",
                "Main Street 10"));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateAllProperties()
    {
        // Arrange
        var address = CreateAddress();
        var originalUpdatedAt = address.UpdatedAtUtc;

        // Act
        address.UpdateDetails(
            "Work",
            "Munster",
            "Cork",
            "New Street 20",
            "T12AB34");

        // Assert
        Assert.Equal("Work", address.Title);
        Assert.Equal("Munster", address.Province);
        Assert.Equal("Cork", address.City);
        Assert.Equal("New Street 20", address.StreetAddress);
        Assert.Equal("T12AB34", address.PostalCode);
        Assert.True(address.UpdatedAtUtc >= originalUpdatedAt);
    }

    [Fact]
    public void UpdateDetails_ShouldThrow_WhenRequiredFieldIsInvalid()
    {
        // Arrange
        var address = CreateAddress();

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            address.UpdateDetails(
                " ",
                "Munster",
                "Cork",
                "New Street 20",
                null));
    }

    [Fact]
    public void SetAsDefault_ShouldSetIsDefaultToTrue()
    {
        // Arrange
        var address = CreateAddress();

        // Act
        address.SetAsDefault();

        // Assert
        Assert.True(address.IsDefault);
    }

    [Fact]
    public void RemoveDefault_ShouldSetIsDefaultToFalse()
    {
        // Arrange
        var address = CreateAddress(isDefault: true);

        // Act
        address.RemoveDefault();

        // Assert
        Assert.False(address.IsDefault);
    }

    [Fact]
    public void SetAsDefault_ShouldNotChangeUpdatedAt_WhenAlreadyDefault()
    {
        // Arrange
        var address = CreateAddress(isDefault: true);
        var originalUpdatedAt = address.UpdatedAtUtc;

        // Act
        address.SetAsDefault();

        // Assert
        Assert.Equal(originalUpdatedAt, address.UpdatedAtUtc);
    }

    [Fact]
    public void RemoveDefault_ShouldNotChangeUpdatedAt_WhenNotDefault()
    {
        // Arrange
        var address = CreateAddress();
        var originalUpdatedAt = address.UpdatedAtUtc;

        // Act
        address.RemoveDefault();

        // Assert
        Assert.Equal(originalUpdatedAt, address.UpdatedAtUtc);
    }

    private static CustomerAddress CreateAddress(
        bool isDefault = false)
    {
        return CustomerAddress.Create(
            CustomerId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            isDefault);
    }
}
