using MediatR;
using Ordering.Application.Features.Addresses.Queries.GetAddresses;

namespace Ordering.Application.Features.Addresses.Queries.GetAddressById;

public sealed record GetAddressByIdQuery(Guid AddressId)
    : IRequest<AddressDto>;