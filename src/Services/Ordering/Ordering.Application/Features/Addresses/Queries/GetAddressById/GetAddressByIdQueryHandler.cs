
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Application.Features.Addresses.Queries.GetAddresses;
using Ordering.Domain.Exceptions;

namespace Ordering.Application.Features.Addresses.Queries.GetAddressById;

public sealed class GetAddressByIdQueryHandler
    : IRequestHandler<GetAddressByIdQuery, AddressDto>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetAddressByIdQueryHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<AddressDto> Handle(
        GetAddressByIdQuery request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var address = await _dbContext.CustomerAddresses
            .AsNoTracking()
            .Where(address =>
                address.Id == request.AddressId &&
                address.CustomerId == customerId)
            .Select(address => new AddressDto(
                address.Id,
                address.Title,
                address.Province,
                address.City,
                address.StreetAddress,
                address.PostalCode,
                address.IsDefault,
                address.CreatedAtUtc,
                address.UpdatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);

        if (address is null)
            throw new NotFoundException("Address not found.");

        return address;
    }
}
