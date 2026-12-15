
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ordering.Application.Abstractions.Identity;
using Ordering.Application.Abstractions.Persistence;
using Ordering.Domain.Exceptions;

namespace Ordering.Application.Features.Addresses.Commands.UpdateAddress;

public sealed class UpdateAddressCommandHandler
    : IRequestHandler<UpdateAddressCommand>
{
    private readonly IOrderingDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public UpdateAddressCommandHandler(
        IOrderingDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task Handle(
        UpdateAddressCommand request,
        CancellationToken cancellationToken)
    {
        var customerId = _currentUserService.UserId;

        var address = await _dbContext.CustomerAddresses
            .SingleOrDefaultAsync(
                address =>
                    address.Id == request.AddressId &&
                    address.CustomerId == customerId,
                cancellationToken);

        if (address is null)
            throw new NotFoundException("Address not found.");

        address.UpdateDetails(
            request.Title,
            request.Province,
            request.City,
            request.StreetAddress,
            request.PostalCode);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
