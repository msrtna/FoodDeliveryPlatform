
using FluentValidation;

namespace Ordering.Application.Features.Addresses.Commands.DeleteAddress;

public sealed class DeleteAddressCommandValidator
    : AbstractValidator<DeleteAddressCommand>
{
    public DeleteAddressCommandValidator()
    {
        RuleFor(x => x.AddressId)
            .NotEmpty();
    }
}
