
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.Infrastructure.Persistence;
using Ordering.IntegrationTests.Infrastructure;
using Xunit;

namespace Ordering.IntegrationTests.Features.Addresses;

public sealed class GetAddressesTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public GetAddressesTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAddresses_ShouldReturnOkAndCustomerAddresses()
    {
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

        var response = await _client.GetAsync("/api/addresses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<AddressResponse>>();

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Contains(result, address => address.Id == homeAddress.Id);
        Assert.Contains(result, address => address.Id == workAddress.Id);
    }

    [Fact]
    public async Task GetAddresses_ShouldReturnEmptyList_WhenCustomerHasNoAddresses()
    {
        await ResetAddressesAsync();

        var response = await _client.GetAsync("/api/addresses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<AddressResponse>>();

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAddresses_ShouldReturnOnlyCurrentCustomersAddresses()
    {
        await ResetAddressesAsync();

        var ownAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        var otherAddress = CreateAddress(
            Guid.NewGuid(),
            "Other Home",
            true);

        await SeedAddressesAsync(ownAddress, otherAddress);

        var response = await _client.GetAsync("/api/addresses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<AddressResponse>>();

        Assert.NotNull(result);

        var address = Assert.Single(result);

        Assert.Equal(ownAddress.Id, address.Id);
        Assert.Equal("Home", address.Title);
    }

    [Fact]
    public async Task GetAddresses_ShouldReturnDefaultAddressFirst()
    {
        await ResetAddressesAsync();

        var workAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Work",
            false);

        var homeAddress = CreateAddress(
            CustomWebApplicationFactory.TestUserId,
            "Home",
            true);

        await SeedAddressesAsync(workAddress, homeAddress);

        var response = await _client.GetAsync("/api/addresses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<AddressResponse>>();

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);

        Assert.Equal(homeAddress.Id, result[0].Id);
        Assert.True(result[0].IsDefault);

        Assert.Equal(workAddress.Id, result[1].Id);
        Assert.False(result[1].IsDefault);
    }

    [Fact]
    public async Task GetAddresses_ShouldReturnCorrectAddressDetails()
    {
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

        var response = await _client.GetAsync("/api/addresses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<AddressResponse>>();

        var dto = Assert.Single(result!);

        Assert.Equal(address.Id, dto.Id);
        Assert.Equal("Home", dto.Title);
        Assert.Equal("Leinster", dto.Province);
        Assert.Equal("Dublin", dto.City);
        Assert.Equal("Main Street 10", dto.StreetAddress);
        Assert.Equal("D01AB12", dto.PostalCode);
        Assert.True(dto.IsDefault);
        Assert.Equal(address.CreatedAtUtc, dto.CreatedAtUtc);
        Assert.Equal(address.UpdatedAtUtc, dto.UpdatedAtUtc);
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
