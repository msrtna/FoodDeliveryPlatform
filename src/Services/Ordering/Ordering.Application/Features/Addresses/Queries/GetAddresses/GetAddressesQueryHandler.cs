
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;

namespace Ordering.Application.Features.Addresses.Queries.GetAddresses;

public sealed class GetAddressesQueryHandler
    : IRequestHandler<GetAddressesQuery, IReadOnlyList<AddressDto>>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetAddressesQueryHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<IReadOnlyList<AddressDto>> Handle(
        GetAddressesQuery request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        return await _dbContext.CustomerAddresses
            .AsNoTracking()
            .Where(address => address.CustomerId == customerId)
            .OrderByDescending(address => address.IsDefault)
            .ThenByDescending(address => address.CreatedAtUtc)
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
            .ToListAsync(cancellationToken);
    }
}
