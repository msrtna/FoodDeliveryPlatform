using MediatR;

namespace Ordering.Application.Features.Addresses.Commands.CreateAddress;

public sealed record CreateAddressCommand(
    string Title,
    string Province,
    string City,
    string StreetAddress,
    string? PostalCode = null,
    bool IsDefault = false) : IRequest<Guid>;