
using FluentValidation;

namespace Ordering.Application.Options;

public sealed class RestaurantServiceOptionsValidator
    : AbstractValidator<RestaurantServiceOptions>
{
    public RestaurantServiceOptionsValidator()
    {
        RuleFor(options => options.BaseUrl)
            .NotEmpty()
            .Must(BeValidAbsoluteUrl)
            .WithMessage("Restaurant service BaseUrl must be a valid absolute URL.");
    }

    private static bool BeValidAbsoluteUrl(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp
                || uri.Scheme == Uri.UriSchemeHttps);
    }
}
