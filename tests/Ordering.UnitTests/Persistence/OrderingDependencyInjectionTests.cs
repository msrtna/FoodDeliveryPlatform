using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Infrastructure;
using Ordering.Infrastructure.Persistence;

namespace Ordering.UnitTests.Persistence;

public sealed class OrderingDependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_ShouldRegisterOrderingDbContext()
    {
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:OrderingConnection"] =
                    "Server=(localdb)\\MSSQLLocalDB;Database=OrderingTests;Trusted_Connection=True;TrustServerCertificate=True;"
            })
            .Build();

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
}