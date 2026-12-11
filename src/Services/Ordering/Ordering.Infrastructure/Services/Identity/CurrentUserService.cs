using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Ordering.Application.Abstractions.Identity;

namespace Ordering.Infrastructure.Services.Identity;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly HttpClient _httpClient;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        HttpClient httpClient)
    {
        _httpContextAccessor = httpContextAccessor;
        _httpClient = httpClient;
    }

    public Guid UserId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;

            var userId =
                user?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (!Guid.TryParse(userId, out var parsedUserId))
            {
                throw new UnauthorizedAccessException(
                    "The authenticated user ID is missing or invalid.");
            }

            return parsedUserId;
        }
    }

    public async Task<string> GetPhoneNumberAsync(
        CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;

        var authorizationHeader =
            context?.Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(authorizationHeader)
            || !AuthenticationHeaderValue.TryParse(
                authorizationHeader,
                out var authorization)
            || !string.Equals(
                authorization.Scheme,
                "Bearer",
                StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            throw new UnauthorizedAccessException(
                "The current request does not contain a valid bearer token.");
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/account/me");

        request.Headers.Authorization = authorization;

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var user = await response.Content.ReadFromJsonAsync<IdentityUserResponse>(
            cancellationToken);

        if (user is null || string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            throw new InvalidOperationException(
                "The authenticated user's phone number was not returned by Identity.");
        }

        return user.PhoneNumber;
    }

    private sealed record IdentityUserResponse(
        string? PhoneNumber);
}