
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;
using Xunit;

namespace Ordering.IntegrationTests.Features.Addresses;

public sealed class SetDefaultAddressTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public SetDefaultAddressTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task SetDefaultAddress_ShouldReturnNoContentAndChangeDefaultAddress()
    {
        // Arrange
        await ResetAddressesAsync();

        var homeAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        var workAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Work",
            false);

        await SeedAddressesAsync(homeAddress, workAddress);

        // Act
        var response = await _client.PatchAsync(
            $"/api/addresses/{workAddress.Id}/default",
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updatedHomeAddress = await FindAddressAsync(homeAddress.Id);
        var updatedWorkAddress = await FindAddressAsync(workAddress.Id);

        Assert.NotNull(updatedHomeAddress);
        Assert.NotNull(updatedWorkAddress);

        Assert.False(updatedHomeAddress.IsDefault);
        Assert.True(updatedWorkAddress.IsDefault);
    }

    [Fact]
    public async Task SetDefaultAddress_ShouldReturnNotFound_WhenAddressDoesNotExist()
    {
        // Arrange
        await ResetAddressesAsync();

        var addressId = Guid.NewGuid();

        // Act
        var response = await _client.PatchAsync(
            $"/api/addresses/{addressId}/default",
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetDefaultAddress_ShouldReturnNotFound_WhenAddressBelongsToAnotherCustomer()
    {
        // Arrange
        await ResetAddressesAsync();

        var otherAddress = CreateAddress(
            Guid.NewGuid(),
            "Other Home",
            true);

        await SeedAddressesAsync(otherAddress);

        // Act
        var response = await _client.PatchAsync(
            $"/api/addresses/{otherAddress.Id}/default",
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var unchangedAddress = await FindAddressAsync(otherAddress.Id);

        Assert.NotNull(unchangedAddress);
        Assert.True(unchangedAddress.IsDefault);
    }

    [Fact]
    public async Task SetDefaultAddress_ShouldReturnNoContent_WhenAddressIsAlreadyDefault()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        await SeedAddressesAsync(address);

        // Act
        var response = await _client.PatchAsync(
            $"/api/addresses/{address.Id}/default",
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var unchangedAddress = await FindAddressAsync(address.Id);

        Assert.NotNull(unchangedAddress);
        Assert.True(unchangedAddress.IsDefault);
    }

    [Fact]
    public async Task SetDefaultAddress_ShouldReturnNoContent_WhenCustomerHasNoCurrentDefault()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            false);

        await SeedAddressesAsync(address);

        // Act
        var response = await _client.PatchAsync(
            $"/api/addresses/{address.Id}/default",
            content: null);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updatedAddress = await FindAddressAsync(address.Id);

        Assert.NotNull(updatedAddress);
        Assert.True(updatedAddress.IsDefault);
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
