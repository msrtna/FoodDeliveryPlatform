
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.Application.Options;
using Ordering.Infrastructure;
using Ordering.Infrastructure.Persistence;
using Ordering.Infrastructure.Services.Restaurants;

namespace Ordering.UnitTests.Persistence;

public sealed class OrderingDependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_ShouldRegisterOrderingDbContext()
    {
        var services = new ServiceCollection();

        var configuration = CreateConfiguration();

        services
            .AddOptions<RestaurantServiceOptions>()
            .Bind(configuration.GetSection(
                RestaurantServiceOptions.SectionName));

        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<OrderingDbContext>();

        var orderingDbContext = scope.ServiceProvider
            .GetRequiredService<IOrderingDbContext>();

        Assert.NotNull(dbContext);
        Assert.NotNull(orderingDbContext);
        Assert.Same(dbContext, orderingDbContext);
    }

    [Fact]
    public void AddInfrastructure_ShouldRegisterRestaurantServiceClient()
    {
        var services = new ServiceCollection();

        var configuration = CreateConfiguration();

        services
            .AddOptions<RestaurantServiceOptions>()
            .Bind(configuration.GetSection(
                RestaurantServiceOptions.SectionName));

        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var restaurantService = scope.ServiceProvider
            .GetRequiredService<IRestaurantService>();

        Assert.NotNull(restaurantService);
        Assert.IsType<RestaurantServiceClient>(restaurantService);
    }

    private static IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:OrderingConnection"] =
                    "Server=(localdb)\\MSSQLLocalDB;Database=OrderingTests;Trusted_Connection=True;TrustServerCertificate=True;",

                ["RestaurantService:BaseUrl"] =
                    "https://localhost:7206"
            })
            .Build();
    }
}
