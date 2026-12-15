
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;
using Xunit;

namespace Ordering.IntegrationTests.Features.Addresses;

public sealed class GetAddressByIdTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetAddressByIdTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAddressById_ShouldReturnOkAndAddress_WhenAddressBelongsToCurrentCustomer()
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

        // Act
        var response = await _client.GetAsync(
            $"/api/addresses/{address.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AddressResponse>();

        Assert.NotNull(result);
        Assert.Equal(address.Id, result.Id);
        Assert.Equal("Home", result.Title);
        Assert.Equal("Leinster", result.Province);
        Assert.Equal("Dublin", result.City);
        Assert.Equal("Main Street 10", result.StreetAddress);
        Assert.Equal("D01AB12", result.PostalCode);
        Assert.True(result.IsDefault);
        Assert.Equal(address.CreatedAtUtc, result.CreatedAtUtc);
        Assert.Equal(address.UpdatedAtUtc, result.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetAddressById_ShouldReturnNotFound_WhenAddressDoesNotExist()
    {
        // Arrange
        await ResetAddressesAsync();

        var addressId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync(
            $"/api/addresses/{addressId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAddressById_ShouldReturnNotFound_WhenAddressBelongsToAnotherCustomer()
    {
        // Arrange
        await ResetAddressesAsync();

        var address = CustomerAddress.Create(
            Guid.NewGuid(),
            "Other Home",
            "Munster",
            "Cork",
            "Other Street 20",
            "T12AB12",
            true);

        await SeedAddressesAsync(address);

        // Act
        var response = await _client.GetAsync(
            $"/api/addresses/{address.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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

    private sealed record AddressResponse(
        Guid Id,
        string Title,
        string Province,
        string City,
        string StreetAddress,
        string? PostalCode,
        bool IsDefault,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc);
}
