
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Domain.Entities;
using Ordering.IntegrationTests.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Xunit;

namespace Ordering.IntegrationTests.Features.Addresses;

public sealed class CreateAddressTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CreateAddressTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateAddress_ShouldReturnOkAndPersistAddress_WhenRequestIsValid()
    {
        await ResetAddressesAsync();

        var request = CreateRequest();

        var response = await _client.PostAsJsonAsync(
            "/api/addresses",
            request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<CreateAddressResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.AddressId);

        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var address = await dbContext.CustomerAddresses
            .SingleOrDefaultAsync(x => x.Id == result.AddressId);

        Assert.NotNull(address);
        Assert.Equal(CustomWebApplicationFactory.TestUserId, address.CustomerId);
        Assert.Equal(request.Title, address.Title);
        Assert.Equal(request.Province, address.Province);
        Assert.Equal(request.City, address.City);
        Assert.Equal(request.StreetAddress, address.StreetAddress);
        Assert.Equal(request.PostalCode, address.PostalCode);
        Assert.True(address.IsDefault);
    }

    [Fact]
    public async Task CreateAddress_ShouldSetFirstAddressAsDefault()
    {
        await ResetAddressesAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/addresses",
            CreateRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var addresses = await dbContext.CustomerAddresses
            .Where(x => x.CustomerId == CustomWebApplicationFactory.TestUserId)
            .ToListAsync();

        var address = Assert.Single(addresses);

        Assert.True(address.IsDefault);
    }

    [Fact]
    public async Task CreateAddress_ShouldPreserveExistingDefault_WhenNewAddressIsNotDefault()
    {
        await ResetAddressesAsync();

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/addresses",
            CreateRequest());

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var firstResult = await firstResponse.Content
            .ReadFromJsonAsync<CreateAddressResponse>();

        Assert.NotNull(firstResult);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/addresses",
            CreateRequest(
                title: "Work",
                isDefault: false));

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var addresses = await dbContext.CustomerAddresses
            .Where(x => x.CustomerId == CustomWebApplicationFactory.TestUserId)
            .OrderBy(x => x.Title)
            .ToListAsync();

        Assert.Equal(2, addresses.Count);

        var defaultAddress = Assert.Single(
            addresses.Where(x => x.IsDefault));

        Assert.Equal(firstResult.AddressId, defaultAddress.Id);
    }

    [Fact]
    public async Task CreateAddress_ShouldReplaceExistingDefault_WhenNewAddressIsExplicitlyDefault()
    {
        await ResetAddressesAsync();

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/addresses",
            CreateRequest());

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var firstResult = await firstResponse.Content
            .ReadFromJsonAsync<CreateAddressResponse>();

        Assert.NotNull(firstResult);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/addresses",
            CreateRequest(
                title: "Work",
                isDefault: true));

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        var secondResult = await secondResponse.Content
            .ReadFromJsonAsync<CreateAddressResponse>();

        Assert.NotNull(secondResult);

        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var addresses = await dbContext.CustomerAddresses
            .Where(x => x.CustomerId == CustomWebApplicationFactory.TestUserId)
            .ToListAsync();

        Assert.Equal(2, addresses.Count);

        var defaultAddress = Assert.Single(
            addresses.Where(x => x.IsDefault));

        Assert.Equal(secondResult.AddressId, defaultAddress.Id);

        var previousAddress = await dbContext.CustomerAddresses
            .SingleAsync(x => x.Id == firstResult.AddressId);

        Assert.False(previousAddress.IsDefault);
    }

    [Fact]
    public async Task CreateAddress_ShouldNotChangeAnotherCustomersAddresses()
    {
        await ResetAddressesAsync();

        var otherCustomerId = Guid.NewGuid();

        var otherAddress = CustomerAddress.Create(
            otherCustomerId,
            "Other Customer",
            "Dublin",
            "Dublin",
            "Other Street 10",
            "D01AB12",
            true);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderingDbContext>();

            dbContext.CustomerAddresses.Add(otherAddress);
            await dbContext.SaveChangesAsync();
        }

        var response = await _client.PostAsJsonAsync(
            "/api/addresses",
            CreateRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var verificationScope =
            _factory.Services.CreateAsyncScope();

        var verificationDbContext = verificationScope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var otherCustomerAddress = await verificationDbContext.CustomerAddresses
            .SingleAsync(x => x.Id == otherAddress.Id);

        Assert.True(otherCustomerAddress.IsDefault);

        var customerAddresses = await verificationDbContext.CustomerAddresses
            .Where(x => x.CustomerId == CustomWebApplicationFactory.TestUserId)
            .ToListAsync();

        Assert.Single(customerAddresses);
        Assert.True(customerAddresses[0].IsDefault);
    }

    [Fact]
    public async Task CreateAddress_ShouldReturnBadRequest_WhenRequiredFieldsAreMissing()
    {
        await ResetAddressesAsync();

        var request = new CreateAddressRequest(
            Title: "",
            Province: "Leinster",
            City: "Dublin",
            StreetAddress: "Main Street 10");

        var response = await _client.PostAsJsonAsync(
            "/api/addresses",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        Assert.Empty(await dbContext.CustomerAddresses
            .Where(x => x.CustomerId == CustomWebApplicationFactory.TestUserId)
            .ToListAsync());
    }

    private async Task ResetAddressesAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        await dbContext.Database.EnsureCreatedAsync();

        var existingAddresses = await dbContext.CustomerAddresses
            .Where(x => x.CustomerId == CustomWebApplicationFactory.TestUserId)
            .ToListAsync();

        dbContext.CustomerAddresses.RemoveRange(existingAddresses);

        await dbContext.SaveChangesAsync();
    }

    private static CreateAddressRequest CreateRequest(
        string title = "Home",
        bool isDefault = false)
    {
        return new CreateAddressRequest(
            Title: title,
            Province: "Leinster",
            City: "Dublin",
            StreetAddress: "Main Street 10",
            PostalCode: "D01AB12",
            IsDefault: isDefault);
    }

    private sealed record CreateAddressRequest(
        string Title,
        string Province,
        string City,
        string StreetAddress,
        string? PostalCode = null,
        bool IsDefault = false);

    private sealed record CreateAddressResponse(Guid AddressId);
}
