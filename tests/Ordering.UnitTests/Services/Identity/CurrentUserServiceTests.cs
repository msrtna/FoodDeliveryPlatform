using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Ordering.Infrastructure.Services.Identity;

namespace Ordering.UnitTests.Services.Identity;

public sealed class CurrentUserServiceTests
{
    private const string PhoneNumber = "+353851234567";

    [Fact]
    public void UserId_ShouldReturnAuthenticatedUserId()
    {
        // Arrange
        var userId = Guid.NewGuid();

        var httpContextAccessor = CreateHttpContextAccessor(
            userId,
            includeToken: true);

        using var httpClient = new HttpClient(
            new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)));

        var service = new CurrentUserService(
            httpContextAccessor,
            httpClient);

        // Act
        var result = service.UserId;

        // Assert
        Assert.Equal(userId, result);
    }

    [Fact]
    public void UserId_ShouldThrow_WhenUserIdIsMissing()
    {
        // Arrange
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        };

        using var httpClient = new HttpClient(
            new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)));

        var service = new CurrentUserService(
            httpContextAccessor,
            httpClient);

        // Act & Assert
        Assert.Throws<UnauthorizedAccessException>(
            () => service.UserId);
    }

    [Fact]
    public async Task GetPhoneNumberAsync_ShouldReturnPhoneNumber()
    {
        // Arrange
        HttpRequestMessage? capturedRequest = null;

        var httpContextAccessor = CreateHttpContextAccessor(
            Guid.NewGuid(),
            includeToken: true);

        using var httpClient = new HttpClient(
            new FakeHttpMessageHandler(request =>
            {
                capturedRequest = request;

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"phoneNumber":"+353851234567"}""")
                };
            }))
        {
            BaseAddress = new Uri("https://identity.test/")
        };

        var service = new CurrentUserService(
            httpContextAccessor,
            httpClient);

        // Act
        var result = await service.GetPhoneNumberAsync(
            CancellationToken.None);

        // Assert
        Assert.Equal(PhoneNumber, result);
        Assert.NotNull(capturedRequest);
        Assert.Equal(
            HttpMethod.Get,
            capturedRequest.Method);

        Assert.Equal(
            "/api/account/me",
            capturedRequest.RequestUri!.PathAndQuery);

        Assert.Equal(
            "Bearer",
            capturedRequest.Headers.Authorization!.Scheme);

        Assert.Equal(
            "test-access-token",
            capturedRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task GetPhoneNumberAsync_ShouldThrow_WhenBearerTokenIsMissing()
    {
        // Arrange
        var httpContextAccessor = CreateHttpContextAccessor(
            Guid.NewGuid(),
            includeToken: false);

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://identity.test/")
        };

        var service = new CurrentUserService(
            httpContextAccessor,
            httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.GetPhoneNumberAsync(
                CancellationToken.None));
    }

    [Fact]
    public async Task GetPhoneNumberAsync_ShouldThrow_WhenIdentityReturnsUnauthorized()
    {
        // Arrange
        var httpContextAccessor = CreateHttpContextAccessor(
            Guid.NewGuid(),
            includeToken: true);

        using var httpClient = new HttpClient(
            new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.Unauthorized)))
        {
            BaseAddress = new Uri("https://identity.test/")
        };

        var service = new CurrentUserService(
            httpContextAccessor,
            httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<HttpRequestException>(
            () => service.GetPhoneNumberAsync(
                CancellationToken.None));
    }

    [Fact]
    public async Task GetPhoneNumberAsync_ShouldThrow_WhenPhoneNumberIsMissing()
    {
        // Arrange
        var httpContextAccessor = CreateHttpContextAccessor(
            Guid.NewGuid(),
            includeToken: true);

        using var httpClient = new HttpClient(
            new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"phoneNumber":null}""")
                }))
        {
            BaseAddress = new Uri("https://identity.test/")
        };

        var service = new CurrentUserService(
            httpContextAccessor,
            httpClient);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetPhoneNumberAsync(
                CancellationToken.None));
    }

    private static IHttpContextAccessor CreateHttpContextAccessor(
        Guid userId,
        bool includeToken)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(claims, "Test"))
        };

        if (includeToken)
        {
            context.Request.Headers.Authorization =
                "Bearer test-access-token";
        }

        return new HttpContextAccessor
        {
            HttpContext = context
        };
    }

    private sealed class FakeHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}