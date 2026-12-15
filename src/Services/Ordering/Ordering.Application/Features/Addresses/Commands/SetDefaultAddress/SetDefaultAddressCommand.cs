
using MediatR;

namespace Ordering.Application.Features.Addresses.Commands.SetDefaultAddress;

public sealed record SetDefaultAddressCommand(Guid AddressId) : IRequest;
