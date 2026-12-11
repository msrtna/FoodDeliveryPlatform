
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Ordering.Api.Middleware;
using Ordering.Domain.Exceptions;
using System.Net;

namespace Ordering.IntegrationTests.Infrastructure;

public sealed class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ShouldReturn400_WhenValidationFails()
    {
        var exception = new ValidationException(
            "Validation failed.");

        using var response = await SendRequestAsync(exception);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn401_WhenUnauthorized()
    {
        var exception = new UnauthorizedAccessException();

        using var response = await SendRequestAsync(exception);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn404_WhenResourceIsNotFound()
    {
        var exception = new NotFoundException("Resource not found.");

        using var response = await SendRequestAsync(exception);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn409_WhenConflictOccurs()
    {
        var exception = new ConflictException("A conflict occurred.");

        using var response = await SendRequestAsync(exception);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn400_WhenDomainExceptionOccurs()
    {
        var exception = new DomainException("Business rule violated.");

        using var response = await SendRequestAsync(exception);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ShouldReturn500_WhenUnexpectedExceptionOccurs()
    {
        var exception = new Exception("Unexpected error.");

        using var response = await SendRequestAsync(exception);

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            response.StatusCode);
    }

    private static async Task<HttpResponseMessage> SendRequestAsync(
        Exception exception)
    {
        using var server = new TestServer(
            new WebHostBuilder()
                .Configure(app =>
                {
                    app.UseMiddleware<GlobalExceptionMiddleware>();

                    app.Run(_ => Task.FromException(exception));
                }));

        return await server.CreateClient().GetAsync("/");
    }
}
