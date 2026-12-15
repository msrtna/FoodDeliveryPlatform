
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;
using Xunit;

namespace Ordering.IntegrationTests.Features.Addresses;

public sealed class DeleteAddressTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public DeleteAddressTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task DeleteAddress_ShouldReturnNoContentAndDeleteAddress()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        await SeedAddressesAsync(address);

        // Act
        var response = await _client.DeleteAsync(
            $"/api/addresses/{address.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var deletedAddress = await FindAddressAsync(address.Id);

        Assert.Null(deletedAddress);
    }

    [Fact]
    public async Task DeleteAddress_ShouldReturnNotFound_WhenAddressDoesNotExist()
    {
        // Arrange
        await ResetAddressesAsync();

        var addressId = Guid.NewGuid();

        // Act
        var response = await _client.DeleteAsync(
            $"/api/addresses/{addressId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAddress_ShouldReturnNotFound_WhenAddressBelongsToAnotherCustomer()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            Guid.NewGuid(),
            "Other Home",
            true);

        await SeedAddressesAsync(address);

        // Act
        var response = await _client.DeleteAsync(
            $"/api/addresses/{address.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var unchangedAddress = await FindAddressAsync(address.Id);

        Assert.NotNull(unchangedAddress);
        Assert.Equal("Other Home", unchangedAddress.Title);
    }

    [Fact]
    public async Task DeleteAddress_ShouldNotSetAnotherAddressAsDefault_WhenDefaultAddressIsDeleted()
    {
        // Arrange
        await ResetAddressesAsync();

        var defaultAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        var otherAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Work",
            false);

        await SeedAddressesAsync(defaultAddress, otherAddress);

        // Act
        var response = await _client.DeleteAsync(
            $"/api/addresses/{defaultAddress.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var remainingAddress = await FindAddressAsync(otherAddress.Id);

        Assert.NotNull(remainingAddress);
        Assert.False(remainingAddress.IsDefault);
    }

    private async Task ResetAddressesAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await dbContext.Database.EnsureCreatedAsync();

        var addresses = await dbContext.CustomerAddresses.ToListAsync();

        dbContext.CustomerAddresses.RemoveRange(addresses);

        await dbContext.SaveChangesAsync();
    }

    private async Task SeedAddressesAsync(
        params CustomerAddress[] addresses)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await dbContext.CustomerAddresses.AddRangeAsync(addresses);

        await dbContext.SaveChangesAsync();
    }

    private async Task<CustomerAddress?> FindAddressAsync(Guid addressId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        return await dbContext.CustomerAddresses
            .AsNoTracking()
            .SingleOrDefaultAsync(address => address.Id == addressId);
    }

    private static CustomerAddress CreateAddress(
        Guid customerId,
        string title,
        bool isDefault)
    {
        return CustomerAddress.Create(
            customerId,
            title,
            "Leinster",
            "Dublin",
            $"{title} Street 10",
            "D01AB12",
            isDefault);
    }
}
