
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Application.Abstractions.Restaurants;
using Ordering.Infrastructure.Persistence;
using Ordering.Infrastructure.Services.Restaurants;

namespace Ordering.IntegrationTests.Infrastructure;

public sealed class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    public const string TestAuthenticationScheme = "Test";
    public static readonly Guid TestUserId =
        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private readonly SqliteConnection _connection =
        new("Data Source=:memory:");

    public CustomWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme =
                    TestAuthenticationScheme;

                options.DefaultChallengeScheme =
                    TestAuthenticationScheme;

                options.DefaultScheme =
                    TestAuthenticationScheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationScheme,
                _ => { });

            services.RemoveAll<
                IDbContextOptionsConfiguration<OrderingDbContext>>();

            services.RemoveAll<DbContextOptions<OrderingDbContext>>();
            services.RemoveAll<OrderingDbContext>();
            services.RemoveAll<IOrderingDbContext>();

            services.AddDbContext<OrderingDbContext>(options =>
                options.UseSqlite(_connection));

            services.AddScoped<IOrderingDbContext>(
                provider => provider.GetRequiredService<OrderingDbContext>());

            services.RemoveAll<IRestaurantService>();

            services.AddHttpClient<
                    IRestaurantService,
                    RestaurantServiceClient>()
                .ConfigureHttpClient(client =>
                {
                    client.BaseAddress =
                        new Uri("https://restaurant.test/");
                })
                .ConfigurePrimaryHttpMessageHandler(
                    () => new FakeRestaurantApiHandler());
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed class TestAuthenticationHandler
        : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    TestUserId.ToString()),

                new Claim(
                    "sub",
                    TestUserId.ToString())
            };

            var identity = new ClaimsIdentity(
                claims,
                TestAuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            var ticket = new AuthenticationTicket(
                principal,
                TestAuthenticationScheme);

            return Task.FromResult(
                AuthenticateResult.Success(ticket));
        }
    }

    private sealed class FakeRestaurantApiHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = request.RequestUri!.AbsolutePath;

            if (path.StartsWith(
                "/api/restaurants/",
                StringComparison.OrdinalIgnoreCase)
                && path.Contains("/menu-categories/"))
            {
                return Task.FromResult(CreateResponse(
                    """
                    {
                        "id": "11111111-1111-1111-1111-111111111111",
                        "menuCategoryId": "22222222-2222-2222-2222-222222222222",
                        "name": "Test Menu Item",
                        "price": 15.50,
                        "isAvailable": true
                    }
                    """));
            }

            if (path.StartsWith(
                "/api/restaurants/",
                StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(CreateResponse(
                    """
                    {
                        "id": "33333333-3333-3333-3333-333333333333",
                        "name": "Test Restaurant",
                        "phoneNumber": "09123456789",
                        "isActive": true
                    }
                    """));
            }

            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static HttpResponseMessage CreateResponse(string json)
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json")
            };
        }
    }
}
