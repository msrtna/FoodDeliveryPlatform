
using MediatR;

namespace Ordering.Application.Features.Addresses.Queries.GetAddresses;

public sealed record GetAddressesQuery
    : IRequest<IReadOnlyList<AddressDto>>;

public sealed record AddressDto(
    Guid Id,
    string Title,
    string Province,
    string City,
    string StreetAddress,
    string? PostalCode,
    bool IsDefault,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
