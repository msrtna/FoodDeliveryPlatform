
using Moq;
using Restaurant.Application.Abstractions.Persistence;
using Restaurant.Application.Features.DeliveryAreas.Commands.ActivateDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.CreateDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.DeactivateDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.DeleteDeliveryArea;
using Restaurant.Application.Features.DeliveryAreas.Commands.UpdateDeliveryAreaFee;
using Restaurant.Application.Features.DeliveryAreas.Queries.GetRestaurantDeliveryAreas;
using Restaurant.Domain.Entities;
using Restaurant.Domain.ValueObjects;
using RestaurantEntity = Restaurant.Domain.Entities.Restaurant;

namespace Restaurant.UnitTests.Application.DeliveryAreas;

public sealed class DeliveryAreaCommandHandlerTests
{
    private readonly Mock<IRestaurantRepository> _repositoryMock;

    public DeliveryAreaCommandHandlerTests()
    {
        _repositoryMock = new Mock<IRestaurantRepository>();
    }

    private static RestaurantEntity CreateRestaurant()
    {
        var address = new RestaurantAddress(
            "Tehran",
            "Tehran",
            "Valiasr Street",
            "1234567890");

        return new RestaurantEntity(
            "Test Restaurant",
            address,
            "Test Description",
            "09123456789");
    }

    private static DeliveryArea AddDeliveryArea(
        RestaurantEntity restaurant,
        string province = "Tehran",
        string city = "Tehran",
        decimal deliveryFee = 50000)
    {
        var area = DeliveryArea.Create(
            restaurant.Id,
            province,
            city,
            deliveryFee);

        restaurant.AddDeliveryArea(area);

        return area;
    }

    [Fact]
    public async Task Create_WhenRestaurantExists_ShouldCreateDeliveryArea()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var command = new CreateDeliveryAreaCommand(
            restaurant.Id,
            "Tehran",
            "Tehran",
            50000);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new CreateDeliveryAreaCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Value);

        var createdArea = Assert.Single(restaurant.DeliveryAreas);

        Assert.Equal(result.Value, createdArea.Id);
        Assert.Equal(restaurant.Id, createdArea.RestaurantId);
        Assert.Equal("Tehran", createdArea.Province);
        Assert.Equal("Tehran", createdArea.City);
        Assert.Equal(50000, createdArea.DeliveryFee);
        Assert.True(createdArea.IsActive);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_WhenRestaurantDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        var command = new CreateDeliveryAreaCommand(
            restaurantId,
            "Tehran",
            "Tehran",
            50000);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurantId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RestaurantEntity?)null);

        var handler = new CreateDeliveryAreaCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.Null(result);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateFee_WhenAreaExists_ShouldUpdateDeliveryFee()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var area = AddDeliveryArea(restaurant);

        var command = new UpdateDeliveryAreaFeeCommand(
            restaurant.Id,
            area.Id,
            75000);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new UpdateDeliveryAreaFeeCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Equal(75000, area.DeliveryFee);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateFee_WhenRestaurantDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var command = new UpdateDeliveryAreaFeeCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            75000);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                command.RestaurantId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RestaurantEntity?)null);

        var handler = new UpdateDeliveryAreaFeeCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.False(result);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateFee_WhenAreaDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var command = new UpdateDeliveryAreaFeeCommand(
            restaurant.Id,
            Guid.NewGuid(),
            75000);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new UpdateDeliveryAreaFeeCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.False(result);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Activate_WhenAreaExists_ShouldActivateArea()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var area = AddDeliveryArea(restaurant);
        area.Deactivate();

        var command = new ActivateDeliveryAreaCommand(
            restaurant.Id,
            area.Id);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new ActivateDeliveryAreaCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.True(area.IsActive);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deactivate_WhenAreaExists_ShouldDeactivateArea()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var area = AddDeliveryArea(restaurant);

        var command = new DeactivateDeliveryAreaCommand(
            restaurant.Id,
            area.Id);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new DeactivateDeliveryAreaCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.False(area.IsActive);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Delete_WhenAreaExists_ShouldRemoveArea()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var area = AddDeliveryArea(restaurant);

        var command = new DeleteDeliveryAreaCommand(
            restaurant.Id,
            area.Id);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new DeleteDeliveryAreaCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Empty(restaurant.DeliveryAreas);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Delete_WhenAreaDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        var command = new DeleteDeliveryAreaCommand(
            restaurant.Id,
            Guid.NewGuid());

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new DeleteDeliveryAreaCommandHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            command,
            CancellationToken.None);

        // Assert
        Assert.False(result);
        Assert.Empty(restaurant.DeliveryAreas);

        _repositoryMock.Verify(
            repository => repository.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetDeliveryAreas_WhenRestaurantExists_ShouldReturnAreas()
    {
        // Arrange
        var restaurant = CreateRestaurant();

        AddDeliveryArea(
            restaurant,
            "Tehran",
            "Tehran",
            50000);

        AddDeliveryArea(
            restaurant,
            "Alborz",
            "Karaj",
            40000);

        var query = new GetRestaurantDeliveryAreasQuery(
            restaurant.Id);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurant.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(restaurant);

        var handler = new GetRestaurantDeliveryAreasQueryHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            query,
            CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);

        Assert.Equal(
            "Alborz",
            result.First().Province);

        Assert.Equal(
            "Karaj",
            result.First().City);

        Assert.Equal(
            40000,
            result.First().DeliveryFee);

        Assert.Equal(
            "Tehran",
            result.Last().Province);

        Assert.Equal(
            50000,
            result.Last().DeliveryFee);
    }

    [Fact]
    public async Task GetDeliveryAreas_WhenRestaurantDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        var restaurantId = Guid.NewGuid();

        var query = new GetRestaurantDeliveryAreasQuery(
            restaurantId);

        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(
                restaurantId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RestaurantEntity?)null);

        var handler = new GetRestaurantDeliveryAreasQueryHandler(
            _repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            query,
            CancellationToken.None);

        // Assert
        Assert.Null(result);
    }
}
