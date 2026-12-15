
using MediatR;

namespace Ordering.Application.Features.Addresses.Commands.UpdateAddress;

public sealed record UpdateAddressCommand(
    Guid AddressId,
    string Title,
    string Province,
    string City,
    string StreetAddress,
    string? PostalCode = null) : IRequest;
