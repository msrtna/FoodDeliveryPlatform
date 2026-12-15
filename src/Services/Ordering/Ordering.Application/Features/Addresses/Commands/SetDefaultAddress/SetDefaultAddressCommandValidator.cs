
using FluentValidation;

namespace Ordering.Application.Features.Addresses.Commands.SetDefaultAddress;

public sealed class SetDefaultAddressCommandValidator
    : AbstractValidator<SetDefaultAddressCommand>
{
    public SetDefaultAddressCommandValidator()
    {
        RuleFor(x => x.AddressId)
            .NotEmpty();
    }
}
