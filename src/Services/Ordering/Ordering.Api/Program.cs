
using Ordering.Application;
using Ordering.Application.Options;
using Ordering.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services
    .AddOptions<OrderingOptions>()
    .Bind(builder.Configuration.GetSection(OrderingOptions.SectionName))
    .ValidateOnStart()
    .Validate(
        options => options.PaymentTimeoutMinutes > 0,
        "Payment timeout must be greater than zero.")
    .Validate(
        options => options.RestaurantResponseTimeoutMinutes > 0,
        "Restaurant response timeout must be greater than zero.");

builder.Services
    .AddOptions<RestaurantServiceOptions>()
    .Bind(builder.Configuration.GetSection(
        RestaurantServiceOptions.SectionName))
    .ValidateOnStart()
    .Validate(
        options => Uri.TryCreate(
            options.BaseUrl,
            UriKind.Absolute,
            out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp
                || uri.Scheme == Uri.UriSchemeHttps),
        "Restaurant service BaseUrl must be a valid absolute URL.");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
