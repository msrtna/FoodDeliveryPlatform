
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;
using Xunit;

namespace Ordering.IntegrationTests.Features.Addresses;

public sealed class UpdateAddressTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public UpdateAddressTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UpdateAddress_ShouldReturnNoContentAndUpdateAddress()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        await SeedAddressesAsync(address);

        var request = new UpdateAddressRequest(
            "New Home",
            "Munster",
            "Cork",
            "New Street 20",
            "T12AB12");

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/addresses/{address.Id}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updatedAddress = await FindAddressAsync(address.Id);

        Assert.NotNull(updatedAddress);
        Assert.Equal("New Home", updatedAddress.Title);
        Assert.Equal("Munster", updatedAddress.Province);
        Assert.Equal("Cork", updatedAddress.City);
        Assert.Equal("New Street 20", updatedAddress.StreetAddress);
        Assert.Equal("T12AB12", updatedAddress.PostalCode);
        Assert.True(updatedAddress.IsDefault);
    }

    [Fact]
    public async Task UpdateAddress_ShouldReturnNotFound_WhenAddressDoesNotExist()
    {
        // Arrange
        await ResetAddressesAsync();

        var addressId = Guid.NewGuid();

        var request = new UpdateAddressRequest(
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10");

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/addresses/{addressId}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAddress_ShouldReturnNotFound_WhenAddressBelongsToAnotherCustomer()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            Guid.NewGuid(),
            "Other Home",
            true);

        await SeedAddressesAsync(address);

        var request = new UpdateAddressRequest(
            "Modified Home",
            "Leinster",
            "Dublin",
            "Modified Street 20");

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/addresses/{address.Id}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var unchangedAddress = await FindAddressAsync(address.Id);

        Assert.NotNull(unchangedAddress);
        Assert.Equal("Other Home", unchangedAddress.Title);
        Assert.Equal("Other Home Street 10", unchangedAddress.StreetAddress);
    }

    [Fact]
    public async Task UpdateAddress_ShouldReturnBadRequest_WhenRequestIsInvalid()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        await SeedAddressesAsync(address);

        var request = new UpdateAddressRequest(
            "",
            "Leinster",
            "Dublin",
            "Main Street 10");

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/addresses/{address.Id}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAddress_ShouldAllowClearingPostalCode()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CustomerAddress.Create(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            "D01AB12",
            true);

        await SeedAddressesAsync(address);

        var request = new UpdateAddressRequest(
            "Home",
            "Leinster",
            "Dublin",
            "Main Street 10",
            null);

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/addresses/{address.Id}",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updatedAddress = await FindAddressAsync(address.Id);

        Assert.NotNull(updatedAddress);
        Assert.Null(updatedAddress.PostalCode);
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

    private sealed record UpdateAddressRequest(
        string Title,
        string Province,
        string City,
        string StreetAddress,
        string? PostalCode = null);
}
