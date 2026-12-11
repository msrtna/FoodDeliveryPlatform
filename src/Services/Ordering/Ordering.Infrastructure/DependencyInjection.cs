
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.Application.Options;
using Ordering.Infrastructure.Persistence;
using Ordering.Infrastructure.Services.Identity;
using Ordering.Infrastructure.Services.Restaurants;

namespace Ordering.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<OrderingDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("OrderingConnection")));

        services.AddScoped<IOrderingDbContext>(
            provider => provider.GetRequiredService<OrderingDbContext>());

        services.AddHttpContextAccessor();

        services.AddHttpClient<ICurrentUserService, CurrentUserService>(
            (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<IdentityServiceOptions>>()
                    .Value;

                client.BaseAddress = new Uri(options.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        services.AddHttpClient<IRestaurantService, RestaurantServiceClient>(
            (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<RestaurantServiceOptions>>()
                    .Value;

                client.BaseAddress = new Uri(options.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        return services;
    }
}
