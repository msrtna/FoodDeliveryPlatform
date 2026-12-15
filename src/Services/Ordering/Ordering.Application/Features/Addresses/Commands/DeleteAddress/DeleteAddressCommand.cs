
using MediatR;

namespace Ordering.Application.Features.Addresses.Commands.DeleteAddress;

public sealed record DeleteAddressCommand(Guid AddressId) : IRequest;
