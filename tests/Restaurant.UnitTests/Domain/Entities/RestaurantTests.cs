
using Restaurant.Domain.Exceptions;
using Restaurant.Domain.ValueObjects;
using RestaurantEntity = Restaurant.Domain.Entities.Restaurant;

namespace Restaurant.UnitTests.Domain.Entities;

public sealed class RestaurantTests
{
    private const string ValidPhoneNumber = "02112345678";

    [Fact]
    public void Constructor_WithValidData_CreatesActiveRestaurant()
    {
        // Arrange
        const string name = "  Pizza House  ";
        const string description = "  Fresh pizza  ";
        const string phoneNumber = "  02112345678  ";

        // Act
        var restaurant = new RestaurantEntity(
            name,
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            description,
            phoneNumber);

        // Assert
        Assert.NotEqual(Guid.Empty, restaurant.Id);
        Assert.Equal("Pizza House", restaurant.Name);
        Assert.Equal("Fresh pizza", restaurant.Description);
        Assert.Equal("02112345678", restaurant.PhoneNumber);
        Assert.True(restaurant.IsActive);
        Assert.NotEqual(default, restaurant.CreatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Constructor_WithEmptyName_ThrowsDomainException(string name)
    {
        // Act
        var action = () => new RestaurantEntity(
            name,
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            null,
            ValidPhoneNumber);

        // Assert
        Assert.Throws<DomainException>(action);
    }

    [Fact]
    public void Constructor_WithNameLongerThan150Characters_ThrowsDomainException()
    {
        // Arrange
        var name = new string('A', 151);

        // Act
        var action = () => new RestaurantEntity(
            name,
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            null,
            ValidPhoneNumber);

        // Assert
        Assert.Throws<DomainException>(action);
    }

    [Fact]
    public void Constructor_WithDescriptionLongerThan1000Characters_ThrowsDomainException()
    {
        // Arrange
        var description = new string('A', 1001);

        // Act
        var action = () => new RestaurantEntity(
            "Pizza House",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            description,
            ValidPhoneNumber);

        // Assert
        Assert.Throws<DomainException>(action);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Constructor_WithEmptyPhoneNumber_ThrowsDomainException(
        string phoneNumber)
    {
        // Act
        var action = () => new RestaurantEntity(
            "Pizza House",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            null,
            phoneNumber);

        // Assert
        Assert.Throws<DomainException>(action);
    }

    [Fact]
    public void Constructor_WithPhoneNumberLongerThan30Characters_ThrowsDomainException()
    {
        // Arrange
        var phoneNumber = new string('1', 31);

        // Act
        var action = () => new RestaurantEntity(
            "Pizza House",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            null,
            phoneNumber);

        // Assert
        Assert.Throws<DomainException>(action);
    }

    [Fact]
    public void UpdateInfo_WithValidData_UpdatesNameDescriptionAndPhoneNumber()
    {
        // Arrange
        var restaurant = new RestaurantEntity(
            "Old Name",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            "Old Description",
            ValidPhoneNumber);

        // Act
        restaurant.UpdateInfo(
            "  New Name  ",
            "  New Description  ",
            "  09123456789  ");

        // Assert
        Assert.Equal("New Name", restaurant.Name);
        Assert.Equal("New Description", restaurant.Description);
        Assert.Equal("09123456789", restaurant.PhoneNumber);
    }

    [Fact]
    public void UpdateInfo_WithInvalidDescription_DoesNotChangeExistingData()
    {
        // Arrange
        var restaurant = new RestaurantEntity(
            "Old Name",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            "Old Description",
            ValidPhoneNumber);

        var invalidDescription = new string('A', 1001);

        // Act
        var action = () => restaurant.UpdateInfo(
            "New Name",
            invalidDescription,
            "09123456789");

        // Assert
        Assert.Throws<DomainException>(action);
        Assert.Equal("Old Name", restaurant.Name);
        Assert.Equal("Old Description", restaurant.Description);
        Assert.Equal(ValidPhoneNumber, restaurant.PhoneNumber);
    }

    [Fact]
    public void UpdateInfo_WithInvalidPhoneNumber_DoesNotChangeExistingData()
    {
        // Arrange
        var restaurant = new RestaurantEntity(
            "Old Name",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            "Old Description",
            ValidPhoneNumber);

        // Act
        var action = () => restaurant.UpdateInfo(
            "New Name",
            "New Description",
            "");

        // Assert
        Assert.Throws<DomainException>(action);
        Assert.Equal("Old Name", restaurant.Name);
        Assert.Equal("Old Description", restaurant.Description);
        Assert.Equal(ValidPhoneNumber, restaurant.PhoneNumber);
    }

    [Fact]
    public void UpdateInfo_WithNullDescription_ClearsDescription()
    {
        // Arrange
        var restaurant = new RestaurantEntity(
            "Pizza House",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            "Old Description",
            ValidPhoneNumber);

        // Act
        restaurant.UpdateInfo(
            "Pizza House",
            null,
            ValidPhoneNumber);

        // Assert
        Assert.Null(restaurant.Description);
    }

    [Fact]
    public void Deactivate_ChangesIsActiveToFalse()
    {
        // Arrange
        var restaurant = new RestaurantEntity(
            "Pizza House",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            null,
            ValidPhoneNumber);

        // Act
        restaurant.Deactivate();

        // Assert
        Assert.False(restaurant.IsActive);
    }

    [Fact]
    public void Activate_ChangesIsActiveToTrue()
    {
        // Arrange
        var restaurant = new RestaurantEntity(
            "Pizza House",
            new RestaurantAddress(
                "Tehran Province",
                "Tehran",
                "Valiasr Street"),
            null,
            ValidPhoneNumber);

        restaurant.Deactivate();

        // Act
        restaurant.Activate();

        // Assert
        Assert.True(restaurant.IsActive);
    }
}
